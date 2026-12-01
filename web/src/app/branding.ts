import { queryOptions, useQuery, type QueryClient } from '@tanstack/react-query';
import { api } from '@/api/client';
import type { BrandingResponse } from '@/api/types';
import i18n from '@/i18n';

/** White-label settings (ADR-19): deploy-time `Branding__*` variables, read from `GET /auth/branding`. */
export type Branding = BrandingResponse;

export const DEFAULT_BRANDING: Branding = { productName: 'DeNoise', logoUrl: null, accentColor: null, accentColorDark: null };

export const brandingQuery = () =>
  queryOptions({
    queryKey: ['auth', 'branding'],
    queryFn: async (): Promise<Branding> => {
      const { data, response } = await api.GET('/auth/branding');
      // Throw rather than cache the built-in brand, so a transient failure is refetched instead of sticking.
      if (!response.ok || !data) throw new Error(`branding failed: ${response.status}`);
      return data;
    },
    // Deploy-time configuration: it only changes with a rollout, which reloads the page.
    staleTime: Infinity,
  });

/** The release tag of the running images (`v1.4.0`), or `dev`; signed-in users only. */
export const aboutQuery = () =>
  queryOptions({
    queryKey: ['about'],
    queryFn: async (): Promise<string> => {
      const { data, response } = await api.GET('/api/v1/about');
      if (!response.ok || !data) throw new Error(`about failed: ${response.status}`);
      return data.version;
    },
    staleTime: Infinity,
    retry: false,
  });

/** The brand for copy (dialogs, snippets); the built-in one if the server cannot be reached. */
export function useBranding(): Branding {
  return useQuery(brandingQuery()).data ?? DEFAULT_BRANDING;
}

/** Id of the JSON the Api embeds in index.html (SpaIndexDocument); absent under the Vite dev server. */
export const BOOTSTRAP_ELEMENT_ID = 'denoise-branding';

/** The brand the Api embedded in index.html, or undefined (dev server, or anything unexpected in it). */
export function readBootstrapBranding(doc: Document = document): Branding | undefined {
  const text = doc.getElementById(BOOTSTRAP_ELEMENT_ID)?.textContent;
  if (!text) return undefined;
  try {
    const value: unknown = JSON.parse(text);
    if (typeof value !== 'object' || value === null) return undefined;
    const b = value as Record<string, unknown>;
    const optional = (v: unknown) => v === null || v === undefined || typeof v === 'string';
    if (typeof b.productName !== 'string' || !b.productName || !optional(b.logoUrl) || !optional(b.accentColor) || !optional(b.accentColorDark)) return undefined;
    return { productName: b.productName, logoUrl: (b.logoUrl as string | null) ?? null, accentColor: (b.accentColor as string | null) ?? null, accentColorDark: (b.accentColorDark as string | null) ?? null };
  } catch {
    return undefined;
  }
}

/** Seeds the query cache and the document from the embedded brand before the first render; no request is needed then. */
export function bootstrapBranding(qc: QueryClient, doc: Document = document): void {
  const brand = readBootstrapBranding(doc);
  if (!brand) return;
  qc.setQueryData(brandingQuery().queryKey, brand);
  applyBranding(brand, doc.documentElement);
}

/**
 * Applies the brand to the document: the browser title, the accent tokens (`--brand-accent`, `--brand-accent-dark`,
 * read by tokens.css; severity colours are never touched) and `{{product}}` in UI copy.
 */
export function applyBranding(brand: Branding, root: HTMLElement = document.documentElement) {
  document.title = brand.productName;
  setToken(root, '--brand-accent', brand.accentColor);
  setToken(root, '--brand-accent-dark', brand.accentColorDark);
  const interpolation = i18n.options.interpolation ?? (i18n.options.interpolation = {});
  if (interpolation.defaultVariables?.product !== brand.productName) {
    interpolation.defaultVariables = { ...interpolation.defaultVariables, product: brand.productName };
    // Re-renders every useTranslation() consumer so copy already on screen picks up the name.
    void i18n.changeLanguage(i18n.language);
  }
}

function setToken(root: HTMLElement, name: string, value: string | null | undefined) {
  if (value) root.style.setProperty(name, value);
  else root.style.removeProperty(name);
}
