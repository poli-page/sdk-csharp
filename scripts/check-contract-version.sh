#!/usr/bin/env bash
# scripts/check-contract-version.sh — the release's major.minor must be the
# pinned API contract's, and only a breaking bump may break the public API.
#
# Usage: scripts/check-contract-version.sh [X.Y.Z]   (or vX.Y.Z, or a prerelease)
# Without a version, the <Version> of Directory.Build.props is checked.
#
# The SDK shares its major.minor with the Poli Page API, so a release X.Y.z
# must pass the API contract X.Y. This reads the contract commit pinned in
# api-contract.pin (never its `vX.Y.Z` label), lists the contract
# repository's tags, and fails unless that commit carries a stable tag vX.Y.Z
# with the release's major.minor. Patch numbers are free.
#
# Then, unless the bump may break the API (a new major, or a new minor while on
# 0.x), it packs the last release (the highest stable vX.Y.Z tag below this
# version) and has .NET package validation compare the working tree with it: a
# removed public symbol or a renamed parameter, among other breaks, fails. It
# needs the release tags, and fails when there is none below this version. The
# two packs are left in a new directory under $TMPDIR.
#
# Run by the Release workflow before anything is packed. API_CONTRACT_REMOTE
# overrides the contract repository (to test the script against a local one).

set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
REMOTE="${API_CONTRACT_REMOTE:-https://github.com/poli-page/api-contract.git}"

fail() { echo "check-contract-version: $1" >&2; exit 1; }

[ "$#" -le 1 ] || fail "usage: $(basename "$0") [X.Y.Z]"
version="${1:-$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$REPO_ROOT/Directory.Build.props")}"
version="${version#v}"
if ! [[ "$version" =~ ^([0-9]+)\.([0-9]+)\.[0-9]+(-[A-Za-z0-9.-]+)?$ ]]; then
    fail "release version '$version' is not X.Y.Z"
fi
release_major="${BASH_REMATCH[1]}"
release_minor="${BASH_REMATCH[1]}.${BASH_REMATCH[2]}"

# The first line of api-contract.pin: "<40-hex commit> vX.Y.Z", read by every workflow that runs the contract.
contract_sha="$(sed -n '1s/^\([0-9a-f]\{40\}\) v[0-9][0-9A-Za-z.-]*$/\1/p' "$REPO_ROOT/api-contract.pin" 2>/dev/null || true)"
[ -n "$contract_sha" ] || fail "api-contract.pin: the first line must be '<40-hex commit> vX.Y.Z'"

tags="$(git ls-remote --tags "$REMOTE")" || fail "cannot list the tags of $REMOTE"

# An annotated tag is listed twice: its own object, then `^{}` with the commit
# it points at. A lightweight tag is listed once, with its commit.
stable_tags="$(
    awk -v sha="$contract_sha" '$1 == sha { ref = $2; sub(/^refs\/tags\//, "", ref); sub(/\^\{\}$/, "", ref); print ref }' <<<"$tags" \
        | grep -E '^v[0-9]+\.[0-9]+\.[0-9]+$' | sort -u -V || true
)"
short_sha="${contract_sha:0:8}"
if [ -z "$stable_tags" ]; then
    fail "release v$version needs the API contract v$release_minor.x, but the pinned contract commit $short_sha has no stable vX.Y.Z tag: pin a released contract"
fi

matched=""
while IFS= read -r tag; do
    if [[ "$tag" =~ ^v([0-9]+)\.([0-9]+)\. ]] && [ "${BASH_REMATCH[1]}.${BASH_REMATCH[2]}" = "$release_minor" ]; then
        matched="$tag"
        break
    fi
done <<<"$stable_tags"

if [ -z "$matched" ]; then
    pinned="$(tr '\n' ' ' <<<"$stable_tags" | sed 's/ $//')"
    # The newest of the commit's tags, which may carry two (an unchanged contract).
    [[ "$(tail -n 1 <<<"$stable_tags")" =~ ^v([0-9]+)\.([0-9]+)\. ]]
    fail "release v$version and the pinned API contract $pinned ($short_sha) differ in major.minor: pin the contract v$release_minor.x, or release v${BASH_REMATCH[1]}.${BASH_REMATCH[2]}.x"
fi
echo "API contract $matched ($short_sha) matches release v$version"

# The last release: the stable tag sorted just before this version's X.Y.Z.
core="v${version%%-*}"
last="$(
    { git -C "$REPO_ROOT" tag --list 'v*'; echo "$core"; } \
        | grep -E '^v[0-9]+\.[0-9]+\.[0-9]+$' | sort -u -V \
        | awk -v core="$core" '$0 == core { print last; exit } { last = $0 }'
)"
if [ -z "$last" ]; then
    fail "no release tag below v$version: fetch the tags (git fetch --tags), the public API is compared with the last release"
fi
[[ "$last" =~ ^v([0-9]+)\.([0-9]+)\. ]]
if [ "$release_major" != "${BASH_REMATCH[1]}" ] \
    || { [ "$release_major" = 0 ] && [ "$release_minor" != "0.${BASH_REMATCH[2]}" ]; }; then
    echo "v$version is a breaking bump from $last: the public API may break"
    exit 0
fi

work="$(mktemp -d "${TMPDIR:-/tmp}/check-api.XXXXXX")"
mkdir "$work/last"
git -C "$REPO_ROOT" archive "$last" | tar -x -C "$work/last"
pack() { dotnet pack "$1/src/PoliPage/PoliPage.csproj" --configuration Release --disable-build-servers "${@:2}"; }
pack "$work/last" --output "$work/baseline" || fail "cannot pack $last, the last release"
pack "$REPO_ROOT" --output "$work/release" -p:EnablePackageValidation=true \
    -p:ApiCompatEnableRuleCannotChangeParameterName=true \
    -p:PackageValidationBaselinePath="$(echo "$work"/baseline/*.nupkg)" \
    || fail "release v$version breaks the public API of $last, or does not pack (see above): a break needs a new major, or a new minor while on 0.x"
echo "v$version keeps the public API of $last"
