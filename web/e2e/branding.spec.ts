import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { loginAsAdmin } from './helpers';

/**
 * White-label (ADR-19). The stack under test runs with the built-in brand, so `/auth/branding` is answered here with a
 * configured one; the logo is served by the test too. The version in the rail comes from the real API.
 */
const LOGO = 'https://cdn.acme.example/logo.svg';
const ACME = { productName: 'Acme Ops', logoUrl: LOGO, accentColor: '#0B5CAD', accentColorDark: '#7DB4FF' };
const SVG = '<svg xmlns="http://www.w3.org/2000/svg" width="120" height="24"><rect width="120" height="24" fill="#0B5CAD"/></svg>';

async function brand(page: Page, body: typeof ACME) {
  await page.route('**/auth/branding', (route) => route.fulfill({ json: body }));
  await page.route(LOGO, (route) => route.fulfill({ contentType: 'image/svg+xml', body: SVG }));
}

async function expectNoSeriousViolations(page: Page) {
  const results = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa']).analyze();
  const serious = results.violations.filter((v) => v.impact === 'serious' || v.impact === 'critical');
  expect(serious, JSON.stringify(serious.map((v) => ({ id: v.id, nodes: v.nodes.map((n) => n.target) })), null, 2)).toEqual([]);
}

test('the login page shows the configured logo, name and accent instead of DeNoise', async ({ page }) => {
  await brand(page, ACME);
  await page.goto('/login');

  await expect(page.getByRole('heading', { name: 'Acme Ops' })).toBeVisible();
  await expect(page.getByRole('img', { name: 'Acme Ops' })).toHaveAttribute('src', LOGO);
  await expect(page).toHaveTitle('Acme Ops');
  await expect(page.getByText('DeNoise')).toHaveCount(0);
  const accent = await page.evaluate(() => getComputedStyle(document.documentElement).getPropertyValue('--accent').trim().toUpperCase());
  expect(accent).toBe('#0B5CAD');
  await expectNoSeriousViolations(page);
});

test('without a logo the product name is the heading', async ({ page }) => {
  await brand(page, { ...ACME, logoUrl: null as unknown as string });
  await page.goto('/login');

  await expect(page.getByRole('heading', { name: 'Acme Ops' })).toHaveText('Acme Ops');
  await expect(page.getByRole('img')).toHaveCount(0);
});

test('the rail shows the brand at the top and the running version at the bottom', async ({ page }) => {
  await brand(page, ACME);
  await loginAsAdmin(page);

  const rail = page.getByRole('navigation', { name: 'Primary' });
  await expect(rail.getByTestId('rail-brand').getByRole('img', { name: 'Acme Ops' })).toBeVisible();
  await expect(rail.getByTestId('app-version')).toHaveText(/^(dev|v\d+\.\d+\.\d+)$/);
  await expect(page).toHaveTitle('Acme Ops');
  await expectNoSeriousViolations(page);
});
