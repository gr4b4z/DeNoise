# ADR-19: White-label branding is deploy-time configuration

**Status:** Accepted, 2026-12-01.

## Context

An installation has to be able to present itself under the operating company's name and logo instead of "DeNoise":
the rail, the login page, the browser title, product mentions in UI copy and e-mail notifications. Operators also want
to see which release is running. Spec §5.2 excludes customer-facing multi-tenant SaaS operation, so this is one brand
per installation, not per tenant. 08 §0 makes severity the only saturated colour and gives `--accent` to interactive
elements; a brand colour must not compete with severity.

Options considered:

1. **Environment variables** (`Branding__*`), read at start-up by the Api (UI) and the Workers (e-mail), like every
   other setting in 03 §4. Changing the brand is a release-repository change and a rollout.
2. **An admin screen** storing the brand in the database, with a logo upload. Changeable without a rollout, but it
   needs a table, a migration, an upload path with content-type and size checks, audit, and cache invalidation across
   Api replicas and the dispatcher, for something that changes about once in a product's life.

## Decision

Option 1. `Branding:ProductName`, `Branding:LogoUrl`, `Branding:AccentColor` and `Branding:AccentColorDark`
(`BrandingOptions`), validated at start-up on every host (`BrandingOptionsValidator`):

- **ProductName** (default `DeNoise`): 1–40 characters, no control characters (it goes into the e-mail `Subject`).
- **LogoUrl** (optional): an absolute `https` URL or a root-relative path. Shown instead of the name in the rail and
  above the login form, with the product name as its accessible name; if it fails to load the name is shown.
- **AccentColor / AccentColorDark** (optional, `#RRGGBB`): replace `--accent` in the light and dark theme. Each must
  reach 4.5:1 against the backgrounds the built-in accent is designed for (light: white, which is also the primary
  button text; dark: `--surface` and `--bg`), so a brand colour cannot make links or buttons unreadable. Primary
  buttons use `--on-accent` for their text: white in the light theme, `--bg` (`#12151A`) in the dark theme, so the
  dark check also covers the button label (white text on a light dark-theme accent would not be readable). Severity
  tokens are not configurable.

What uses it:

- `GET /auth/branding` (anonymous, like `/auth/providers`: the login page needs it) returns the four values. The SPA
  sets `document.title`, the `--brand-accent` / `--brand-accent-dark` tokens and the i18n default variable
  `{{product}}`, which every product mention in copy uses. Technical identifiers keep the original name: header names
  (`X-DeNoise-Signature`), configuration keys (`DeNoise:ExternalDeadmanUrl`), the `DENOISE_PING_URL` secret name and
  the Entra app-role values (`DeNoise.Operator`, …), because changing them would break integrations.
- The Api serves `index.html` with `<title>` set to the product name, the accent tokens inlined and the brand embedded
  as JSON (`<script id="denoise-branding" type="application/json">`), which the SPA puts into its query cache before
  the first render. The first paint never shows the built-in brand, and no request is needed. Under the Vite dev server
  (no embedded brand) the logo slot stays empty until `/auth/branding` answers; a failed request is retried rather
  than cached, and the built-in name is shown meanwhile.
- E-mail: subject `[{product}][{severity}] …`, body `{product} notification: …` and `Open in {product}`; the product
  name is the sender's display name unless `Smtp:From` already carries one (`Alerts <alerts@…>`).

**Version.** The release workflow passes the tag (`v1.4.0`) as the Docker build argument `APP_VERSION`, which becomes the
assemblies' informational version (`-p:InformationalVersion`). `GET /api/v1/about` (signed-in users only, so the
version is not disclosed before sign-in) returns it, and the rail shows it at the bottom. Builds without the argument
report `dev`. The commit hash is not appended: the release tag identifies the build.

## Consequences

- Rebranding needs a rollout; nothing about the brand is in the database or in backups.
- Audit rows keep the actor names they were written with (for example the system actor `DeNoise`); a later rebrand
  does not rewrite history.
- A logo on another host is fetched by every browser that opens the UI. Prefer a host the organisation controls.
- OpenAPI title, log categories, metric names and the YAML export header keep the name DeNoise: they are read by
  engineers and tools, not by operators.
