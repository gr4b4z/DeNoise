import { useQuery } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { aboutQuery, applyBranding, useBranding } from './branding';

/** Mounted once at the root: fetches the brand and keeps the document in step with it. */
export function BrandingEffect() {
  const brand = useBranding();
  useEffect(() => applyBranding(brand), [brand]);
  return null;
}

/**
 * The logo, or the product name when there is none or it fails to load. The image carries the name as its
 * accessible name, so a heading that contains it still reads as the product.
 */
export function BrandMark({ size = 'rail' }: { size?: 'rail' | 'login' }) {
  const brand = useBranding();
  const [failed, setFailed] = useState<string | null>(null);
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
