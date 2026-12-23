import { defineConfig } from 'astro/config';
import { fileURLToPath } from 'node:url';
import mdx from '@astrojs/mdx';
import starlight from '@astrojs/starlight';
import { unified } from '@astrojs/markdown-remark';

import {
  polipagePreset,
  enforcePageShape,
  canonicalSlugs,
  PROFILES,
} from './src/preset/index.js';
import { withTheme } from './src/preset/theme/with-theme.js';
import { rehypeInlineCodeBreaks } from './src/preset/theme/inline-code-breaks.js';

// The preset lives at docs/src/preset/. It's vendored from the
// sdk-docs-preset reference repo; see docs/src/preset/README.md.
// The `@preset` alias is what every MDX file uses to import shared
// components (e.g. `@preset/components/ApiKeyCallout.astro`) and the
// shared CSS path (`@preset/styles/poli-page.css`).
const presetRoot = fileURLToPath(new URL('./src/preset', import.meta.url));

// The repository's examples/: a page embeds one with `@examples/<file>?raw`.
// DocsExamplesTests runs them, so a snippet cannot drift from the SDK.
const examplesRoot = fileURLToPath(new URL('../examples', import.meta.url));

// The page-set lint, with the SDK profile (the default). It goes in both places:
// `markdown.processor` lints `.md` pages, `mdx()` lints `.mdx` pages.
const lint = [enforcePageShape, canonicalSlugs];

// The theme's plugin that keeps inline code chips whole and lets a wide table
// scroll. It goes in `markdown.processor` only, and `mdx()` inherits it from
// there with the plugins Starlight adds to that list. A `rehypePlugins` option
// on `mdx()` would replace the whole list, not extend it.
const rehypePlugins = [rehypeInlineCodeBreaks];

// This site has no home page: `/` redirects to the Install page. The vendored
// preset still lists `index.mdx` as a required page of the SDK profile, so drop
// it here instead of editing the vendored copy.
PROFILES.sdk.requiredPages = PROFILES.sdk.requiredPages.filter((page) => page !== 'index.mdx');

// The site's base path; the `/` redirect below has to carry it too.
const base = '/sdk-csharp';

// Run `astro build` from this folder (`npm run build` in docs/): the preset
// and the lint read the pages from the working directory.
export default defineConfig({
  site: 'https://poli-page.github.io',
  base,
  // The site has no home page: `/` goes to the Install page.
  redirects: { '/': `${base}/getting-started/install/` },
  vite: {
    resolve: {
      alias: { '@preset': presetRoot, '@examples': examplesRoot },
    },
  },
  markdown: {
    processor: unified({ remarkPlugins: lint, rehypePlugins }),
  },
  integrations: [
    starlight(
      withTheme(
        polipagePreset({
          language: 'csharp',
          repo: 'poli-page/sdk-csharp',
          package: { kind: 'nuget', name: 'PoliPage' },
          minRuntime: 'net8.0',
        }),
      ),
    ),
    // After starlight(), so Starlight uses this mdx() instead of its own.
    mdx({ optimize: true, gfm: true, remarkPlugins: lint }),
  ],
});
