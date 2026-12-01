import { useQuery } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { aboutQuery, applyBranding, brandingQuery, DEFAULT_BRANDING } from './branding';

/** Mounted once at the root: fetches the brand and keeps the document in step with it. */
export function BrandingEffect() {
  const brand = useQuery(brandingQuery()).data;
  // Only a brand the server confirmed (or embedded) is applied: never the built-in one over the server-rendered title.
  useEffect(() => {
    if (brand) applyBranding(brand);
  }, [brand]);
  return null;
}

/**
 * The logo, or the product name when there is none or it fails to load; nothing until the brand is known. The image carries the name as its
 * accessible name, so a heading that contains it still reads as the product.
 */
export function BrandMark({ size = 'rail' }: { size?: 'rail' | 'login' }) {
  const query = useQuery(brandingQuery());
  const [failed, setFailed] = useState<string | null>(null);
  // While the brand is unknown (dev server, first request) show nothing rather than the built-in name; on failure, fall back to it.
  const brand = query.data ?? (query.isError ? DEFAULT_BRANDING : undefined);
  if (!brand) return null;
  if (brand.logoUrl && failed !== brand.logoUrl) {
    return (
      <img
        src={brand.logoUrl}
        alt={brand.productName}
        className={size === 'rail' ? 'block max-h-6 max-w-full object-contain' : 'block max-h-10 max-w-full object-contain'}
        onError={() => setFailed(brand.logoUrl)}
        data-testid="brand-logo"
      />
    );
  }
  return <>{brand.productName}</>;
}

/** The running version at the bottom of the rail; nothing until it is known. */
export function AppVersion() {
  const version = useQuery(aboutQuery()).data;
  if (!version) return null;
  return (
    <div className="mt-2 truncate px-1 text-ink-2" data-testid="app-version" title={version}>
      {version}
    </div>
  );
}
