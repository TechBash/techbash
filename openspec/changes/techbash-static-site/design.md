# Design

## Context

TechBash.com currently runs on an ASP.NET Core 6 / Cloudscribe CMS (`techbash-modern`) backed by SQL Server with Bootstrap 4, jQuery, and Knockout.js. A prior prototype (`_archive/TechBash.Static`) proved out a custom .NET static compiler (`Markdig` + `RazorLight` + `YamlDotNet`) paired with `esbuild` and already contains migrated 2019–2026 blog posts and 2016–2026 archive data, but mixed compiled assets into version-controlled folders, inlined shared chrome in `default.cshtml`, lacked structured data loading for Razor, and omitted RSS/sitemap/contact/redirect parity. See `proposal.md` for motivation and capability boundaries.

## Goals / Non-Goals

**Goals:**
- Enforce strict separation of content (`site/content/`), structured data (`site/data/`), layouts/partials (`site/templates/`, `site/partials/`), styles/scripts (`site/styles/`, `site/scripts/`), static assets (`site/static/`), and gitignored build output (`dist/`).
- Standardize the toolchain on `.NET 9` and `Node 24` across local scripts and GitHub Actions.
- Reproduce `techbash-modern`'s visual identity (7-segment color bands, typography, section themes) using custom mobile-first responsive CSS with zero Bootstrap/jQuery/Knockout runtime dependencies.
- Support build-time data-driven rendering (sponsors, navigation, blog index, archive, RSS, `sitemap.xml`) alongside client-side Sessionize embeds and static Zoho integrations (Campaigns newsletter + Forms contact).

**Non-Goals:**
- Redesigning the TechBash visual identity (deferred to a future refresh after static parity is achieved).
- Building a runtime CMS, database, authentication system, or custom backend API.
- Importing historical Cloudscribe admin views (`SponsorsController`, `CustomMetaTagsController`, user management).

## Decisions

### 1. Custom .NET 9 Static Compiler (`Markdig` + `RazorLight` + `YamlDotNet`)
- **Decision**: Retain and refine the custom C# static site generator architecture proven in `_archive/TechBash.Static`, targeting `net9.0`, and extend it with structured data loading (`site/data/`), blog collection indexing, RSS 2.0 generation, and `sitemap.xml` generation.
- **Alternatives considered**:
  - *Statiq / Wyam*: Powerful, but heavier dependency surface and steeper learning curve than a ~600-line tailored compiler.
  - *Eleventy / Hugo / Astro*: Strong ecosystems, but the team explicitly wants Razor + Markdown on .NET.
- **Rationale**: Keeps the compiler small, transparent, and directly aligned with the team's .NET skillset while giving full control over Razor + Markdown composition, data models, and feed/sitemap output.

### 2. Directory Layout & Single Gitignored Output (`dist/`)
- **Decision**: Organize the repository as:
  - `src/TechBash.StaticGen/` — `.NET 9` compiler & local preview server
  - `tools/asset-pipeline.mjs` — `esbuild` CSS/TS bundler
  - `site/content/` — `.md`, `.cshtml`, `.html` pages (`index.*`, `aboutus.md`, `schedule.md`, `contact.md`, `privacy.md`, `code-of-conduct.md`, `404.md`, `blog/YYYY/MM/DD/*.md`, `archive/`, `2016/`–`2026/`)
  - `site/data/` — `site.json`, `navigation.json`, `sponsors.json`, `archive-materials.json`, `archive-schedules.json`
  - `site/templates/` — `default.cshtml`, `home.cshtml`, `blog-post.cshtml`, `archive.cshtml`
  - `site/partials/` — `head/meta.cshtml`, `head/icons.cshtml`, `chrome/color-band.cshtml`, `chrome/header.cshtml`, `chrome/newsletter.cshtml`, `chrome/social-strip.cshtml`, `chrome/footer.cshtml`, `home/*.cshtml`
  - `site/styles/` — `site.css` entry point importing `_tokens.css`, `_base.css`, `_layout.css`, `_header.css`, `_footer.css`, `_sections.css`, `_hero.css`, `_buttons.css`, `_blog.css`, `_archive.css`
  - `site/scripts/` — `site.ts` (mobile menu toggle, accessible focus/escape handling, countdown timer, speaker wall scroll controls, current year)
  - `site/static/` — images, icons, PDFs, `staticwebapp.config.json`
  - `dist/` — gitignored build output (`dist/assets/` written by `esbuild`, HTML/XML/static files written by `StaticGen`)
- **Alternatives considered**: Writing compiled CSS/JS into `site/assets/` and copying again during `.NET` build (as `TechBash.Static` did).
- **Rationale**: Eliminates git merge conflicts on generated assets (seen on `web/assets/site.css` in `TechBash.Static`) and guarantees clean separation of source vs. artifact.

### 3. Custom Responsive CSS Replacing Bootstrap 4 + jQuery + Knockout
- **Decision**: Author custom mobile-first CSS using CSS custom properties (`_tokens.css`), CSS Grid, and Flexbox to match `techbash-modern`'s visual design (colors, `Cabin`/`Oswald`/`Source Sans Pro`/`Montserrat` typography, 7-segment color bands, light/white/blue/dark section themes).
- **Alternatives considered**: Porting `techbash-modern`'s Bootstrap 4 stylesheet and jQuery plugins.
- **Rationale**: Avoids carrying legacy framework bloat, removes jQuery/Knockout entirely, gives clean mobile navigation and responsive layout control, and makes future redesigns straightforward.

### 4. Structured Data & Collection Model in Razor
- **Decision**: Expose a `Data` helper on `RazorTemplateModel` and `RazorPageModel` (e.g., `Model.LoadData<T>("sponsors.json")` or dynamic JSON/YAML lookup) plus a `Site` / `BlogPosts` collection discovered during the compiler's scan pass.
- **Alternatives considered**: Hand-maintaining HTML partials for sponsors, blog index, and archive links.
- **Rationale**: Makes updating sponsors, navigation, or adding a blog post or archive year a pure data/Markdown change with zero HTML duplication.

### 5. Third-Party Integrations & Static Hosting Parity
- **Decision**:
  - **Sponsors**: `site/data/sponsors.json` rendered at build time by `site/partials/home/sponsors.cshtml` (ordered tiers: Headline, Platinum, Gold, Silver, Bronze, Media).
  - **Speakers & Schedule**: Sessionize embed URLs/IDs configured in `site/data/site.json`, loaded client-side on the home speaker wall and `/schedule/`.
  - **Newsletter**: Shared `site/partials/chrome/newsletter.cshtml` posting directly to Zoho Campaigns (`https://vlqh-zgph.maillist-manage.net/weboptin.zc`).
  - **Contact**: `/contact/` renders a Zoho Form embed/iframe configured in `site/data/site.json` (with fallback contact info).
  - **Feeds & Sitemap**: Compiler generates `dist/feed.xml` (RSS 2.0) and `dist/sitemap.xml` directly from discovered pages and blog posts; `staticwebapp.config.json` maps `/api/rss` to `/feed.xml` and `/api/sitemap` to `/sitemap.xml` alongside other legacy Cloudscribe redirects and `404.html` response override.
  - **CI/CD**: `.github/workflows/azure-static-web-apps.yml` runs `Node 24` (`npm ci && npm run assets`) and `.NET 9` (`dotnet run ... -- build`) and deploys `dist/` to Azure Static Web Apps.

## Risks / Trade-offs

- **RazorLight + .NET 9 runtime compatibility** → Pin tested package versions (`RazorLight`, `Markdig`, `YamlDotNet`), preserve `<PreserveCompilationContext>true</PreserveCompilationContext>`, and verify clean builds on both Windows (local) and `ubuntu-latest` (GitHub Actions).
- **Build-order dependency between `esbuild` and `StaticGen`** → `StaticGen` cleans `dist/` before emitting HTML, so the build orchestration (`build.ps1` and GitHub Actions) MUST run `StaticGen` first and `esbuild` second (or `StaticGen` preserves/invokes asset output) so neither step wipes the other's files. Design: `StaticGen` cleans `dist/` and emits HTML/XML/static files, then `npm run assets` writes `dist/assets/`.
- **Legacy Cloudscribe URL coverage** → Some historical blog slugs in `_archive/TechBash.Static` contain non-ASCII characters or extra spaces/hyphens (e.g., `2024/05/12/the-techbash-2024-sessions-are...`). Audit slugs during migration and add explicit 301 entries in `staticwebapp.config.json` for any normalized or legacy Cloudscribe paths.
- **Sessionize & Zoho external availability** → Both are third-party embeds/endpoints; provide graceful fallback text/links (e.g., direct Sessionize schedule link, email/social fallback on `/contact/`) so pages remain useful if scripts are blocked.

## Migration Plan

1. Scaffold `src/TechBash.StaticGen/`, `tools/asset-pipeline.mjs`, `package.json`, and `build.ps1` targeting `.NET 9` and `Node 24`.
2. Build shared templates, chrome partials, and the custom responsive CSS/TS theme; verify visual parity against `techbash-modern` on desktop and mobile viewports.
3. Implement current conference pages (Home, About, Schedule, Sponsors data, Sessionize embeds, Contact Zoho Form, Privacy, Code of Conduct, 404).
4. Migrate 2019–2026 blog posts and 2016–2026 archive data/pages from `_archive/TechBash.Static` into `site/content/` and `site/data/`, verifying auto-generated blog index, RSS feed, and `sitemap.xml`.
5. Add `staticwebapp.config.json` (404 + Cloudscribe redirects) and `.github/workflows/azure-static-web-apps.yml`; verify preview deployment in Azure Static Web Apps before DNS cutover.
6. Rollback: Because the legacy Cloudscribe app remains untouched until DNS cutover, rollback is reverting DNS / Azure Static Web Apps custom domain binding.

## Open Questions

- Exact Zoho Form embed URL/ID for `/contact/` (will be stored in `site/data/site.json` so a placeholder can be swapped without structural changes).
- Any additional site-specific legacy Cloudscribe URLs beyond standard routes (`/api/rss`, `/api/sitemap`, `/sitemap`, `/home`, `/privacy/index`, `/contact/index`) to include in `staticwebapp.config.json`.
