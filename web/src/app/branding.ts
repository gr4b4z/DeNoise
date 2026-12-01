import { queryOptions, useQuery } from '@tanstack/react-query';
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
      const { data } = await api.GET('/auth/branding');
      return data ?? DEFAULT_BRANDING;
    },
    // Deploy-time configuration: it only changes with a rollout, which reloads the page.
    staleTime: Infinity,
  });

/** The release tag of the running images (`v1.4.0`), or `dev`; signed-in users only. */
export const aboutQuery = () =>
  queryOptions({
    queryKey: ['about'],
    queryFn: async (): Promise<string | null> => {
      const { data } = await api.GET('/api/v1/about');
      return data?.version ?? null;
    },
    staleTime: Infinity,
    retry: false,
  });

/** The brand to render; the built-in one until the server answers (the Api already put the name in the title). */
export function useBranding(): Branding {
  return useQuery(brandingQuery()).data ?? DEFAULT_BRANDING;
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
