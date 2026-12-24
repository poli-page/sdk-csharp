// The types the reference describes. Methods, params and error codes are not listed by
// hand: contract.ts reads them from the API contract and the source. The XML docs supply
// the prose.

export interface PublicType {
  readonly name: string;
  readonly memberId: string;
  readonly kind: 'class' | 'record' | 'interface' | 'enum';
}

export const CLIENT_TYPE: PublicType = {
  name: 'PoliPageClient',
  memberId: 'T:PoliPage.PoliPageClient',
  kind: 'class',
};

export const PUBLIC_TYPES: readonly PublicType[] = [
  { name: 'PoliPageClient',         memberId: 'T:PoliPage.PoliPageClient',         kind: 'class' },
  { name: 'PoliPageClientOptions',  memberId: 'T:PoliPage.PoliPageClientOptions',  kind: 'record' },
  { name: 'Render',                 memberId: 'T:PoliPage.Render',                 kind: 'class' },
  { name: 'RequestOptions',         memberId: 'T:PoliPage.RequestOptions',         kind: 'record' },
  { name: 'RetryEvent',             memberId: 'T:PoliPage.RetryEvent',             kind: 'record' },
  { name: 'RenderInput',            memberId: 'T:PoliPage.RenderInput',            kind: 'record' },
  { name: 'RenderMetadata',         memberId: 'T:PoliPage.RenderMetadata',         kind: 'class' },
  { name: 'PoliPageErrorCode',      memberId: 'T:PoliPage.PoliPageErrorCode',      kind: 'class' },
];
