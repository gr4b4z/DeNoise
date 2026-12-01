import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import i18n from '@/i18n';
import { applyBranding, bootstrapBranding, BOOTSTRAP_ELEMENT_ID, brandingQuery, DEFAULT_BRANDING, readBootstrapBranding, type Branding } from './branding';
import { BrandMark } from './BrandMark';
import { pingSnippets } from '@/heartbeats/queries';

const acme: Branding = { productName: 'Acme Ops', logoUrl: 'https://cdn.acme.example/logo.svg', accentColor: '#0B5CAD', accentColorDark: '#7DB4FF' };

function withBrand(brand: Branding, ui: React.ReactNode) {
  const qc = new QueryClient();
  qc.setQueryData(brandingQuery().queryKey, brand);
  return render(<QueryClientProvider client={qc}>{ui}</QueryClientProvider>);
}

describe('white-label (ADR-19)', () => {
  afterEach(() => applyBranding(DEFAULT_BRANDING));

  it('sets the title, the accent tokens and {{product}} in copy', () => {
    applyBranding(acme);

    expect(document.title).toBe('Acme Ops');
    const style = document.documentElement.style;
    expect(style.getPropertyValue('--brand-accent')).toBe('#0B5CAD');
    expect(style.getPropertyValue('--brand-accent-dark')).toBe('#7DB4FF');
    expect(i18n.t('login.ssoFailed')).toContain('access to Acme Ops.');
    expect(i18n.t('heartbeats.emptyDetail')).toContain('to have Acme Ops notice');
  });

  it('falls back to the built-in brand and removes the accent overrides', () => {
    applyBranding(acme);
    applyBranding(DEFAULT_BRANDING);

    expect(document.title).toBe('DeNoise');
    expect(document.documentElement.style.getPropertyValue('--brand-accent')).toBe('');
    expect(document.documentElement.style.getPropertyValue('--brand-accent-dark')).toBe('');
    expect(i18n.t('login.ssoFailed')).toContain('access to DeNoise.');
  });

  it('shows the logo with the product name as its accessible name, and the name when the logo fails', () => {
    withBrand(acme, <h1>{<BrandMark />}</h1>);
    const logo = screen.getByRole('img', { name: 'Acme Ops' });
    expect(logo).toHaveAttribute('src', 'https://cdn.acme.example/logo.svg');
    expect(screen.getByRole('heading', { name: 'Acme Ops' })).toBeInTheDocument();

    fireEvent.error(logo);
    expect(screen.queryByRole('img')).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Acme Ops' })).toHaveTextContent('Acme Ops');
  });

  it('shows the product name when no logo is configured', () => {
    withBrand({ ...acme, logoUrl: null }, <BrandMark />);
    expect(screen.queryByRole('img')).not.toBeInTheDocument();
    expect(screen.getByText('Acme Ops')).toBeInTheDocument();
  });

  it('names the GitHub Actions step after the product, quoted so any name stays valid YAML', () => {
    const step = (name: string) => pingSnippets('https://hub.example/ping/abc.def', name).find((s) => s.label === 'GitHub Actions step')?.code;
    expect(step('Acme Ops')).toContain('- name: "Acme Ops heartbeat"\n');
    expect(step('Acme: Ops "#1"')).toContain('- name: "Acme: Ops \\"#1\\" heartbeat"\n');
  });

  it('shows nothing while the brand is unknown, and the built-in name if it cannot be loaded', async () => {
    const pending = new QueryClient();
    const { container, unmount } = render(<QueryClientProvider client={pending}><BrandMark /></QueryClientProvider>);
    expect(container).toBeEmptyDOMElement();
    unmount();

    const failed = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    await failed.query({ ...brandingQuery(), queryFn: () => Promise.reject(new Error('503')) }).catch(() => undefined);
    render(<QueryClientProvider client={failed}><BrandMark /></QueryClientProvider>);
    expect(await screen.findByText('DeNoise')).toBeInTheDocument();
  });

  it('reads the brand the Api embedded in index.html and seeds the cache before the first render', () => {
    const doc = document.implementation.createHTMLDocument('DeNoise');
    const script = doc.createElement('script');
    script.id = BOOTSTRAP_ELEMENT_ID;
    script.type = 'application/json';
    script.textContent = JSON.stringify(acme);
    doc.head.append(script);
    const qc = new QueryClient();

    bootstrapBranding(qc, doc);

    expect(qc.getQueryData(brandingQuery().queryKey)).toEqual(acme);
    expect(doc.documentElement.style.getPropertyValue('--brand-accent')).toBe('#0B5CAD');
  });

  it('ignores a missing or malformed embedded brand', () => {
    const doc = document.implementation.createHTMLDocument('x');
    expect(readBootstrapBranding(doc)).toBeUndefined();
    for (const text of ['not json', '[]', '{"productName":""}', '{"productName":"A","logoUrl":3}']) {
      const script = doc.createElement('script');
      script.id = BOOTSTRAP_ELEMENT_ID;
      script.textContent = text;
      doc.head.replaceChildren(script);
      expect(readBootstrapBranding(doc), text).toBeUndefined();
    }
  });
});
