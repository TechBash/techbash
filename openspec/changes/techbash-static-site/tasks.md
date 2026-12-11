# Tasks

## 1. Repository Scaffolding & Toolchain Setup

- [x] 1.1 Create the repository folder layout (`src/TechBash.StaticGen/`, `tests/TechBash.StaticGen.Tests/`, `tools/`, `site/content/`, `site/data/`, `site/templates/`, `site/partials/`, `site/styles/`, `site/scripts/`, `site/static/`), `.gitignore` (ignoring `dist/`, `node_modules/`, `bin/`, `obj/`), and solution file; verify `dotnet --version` (.NET 9) and `node --version` (Node 24) match project configuration.
- [x] 1.2 Create `package.json` with `esbuild` and `tools/asset-pipeline.mjs` to bundle and minify `site/styles/` (skipping `_*.css` partials) and `site/scripts/` (TypeScript to IIFE JS) into `dist/assets/`; verify `npm install` and `npm run assets` complete with exit code 0 and emit no files into `site/`.
- [x] 1.3 Create `build.ps1` supporting `-Mode Build | Run | All` and `-Port` that orchestrates `TechBash.StaticGen` followed by `npm run assets`; verify `./build.ps1 -Mode Build` runs end-to-end cleanly.

## 2. Static Site Compiler (`TechBash.StaticGen`)

- [x] 2.1 Implement the `.NET 9` compiler core (`Markdig`, `RazorLight`, `YamlDotNet`) supporting `.md`/`.markdown`, `.cshtml`/`.razor`, and `.html`/`.htm` compilation, YAML front matter parsing, clean URL routing (`<slug>/index.html` and `index.html`), reserved folder exclusion, and static file passthrough from `site/static/` to `dist/`; verify with unit tests in `tests/TechBash.StaticGen.Tests/`.
- [x] 2.2 Implement build-time include resolution (`{{> path}}` and Razor `IncludeAsync`) with metadata inheritance, circular-include detection, and path-traversal rejection; verify with unit tests covering nested includes, circular failure, and out-of-root path rejection.
- [x] 2.3 Implement structured JSON/YAML data loading from `site/data/` exposed to Razor templates and partials, plus automated blog collection scanning (`site/content/blog/YYYY/MM/DD/*.md`) sorted reverse-chronologically; verify with unit tests reading sample JSON/YAML data and blog collections.
- [x] 2.4 Implement build-time RSS 2.0 (`dist/feed.xml`) and XML sitemap (`dist/sitemap.xml`, excluding `404.html`) generation; verify generated XML validates as well-formed RSS 2.0 and Sitemap 0.9 via automated tests.
- [x] 2.5 Implement the local preview server (`serve --port`) with clean URL directory resolution, standard MIME types, and HTTP 404 responses, and document local build/serve usage in `README.md`; verify `dotnet test` passes and local server returns 200 for clean URLs and 404 for unknown paths.

## 3. Shared Layout Chrome & Responsive Theme

- [x] 3.1 Create `site/data/site.json` and `site/data/navigation.json` holding site metadata, brand links, social URLs, Zoho Campaigns/Forms config, Sessionize embed config, and primary/footer navigation items; verify data loads cleanly during a build.
- [x] 3.2 Author shared Razor partials under `site/partials/` (`head/meta.cshtml`, `head/icons.cshtml`, `chrome/color-band.cshtml`, `chrome/header.cshtml`, `chrome/newsletter.cshtml`, `chrome/social-strip.cshtml`, `chrome/footer.cshtml`) and layout templates (`site/templates/default.cshtml`, `home.cshtml`, `blog-post.cshtml`, `archive.cshtml`); verify building a sample page renders all shared regions without inline duplication.
- [x] 3.3 Port brand images, logos, and favicon/app icons from `techbash-modern` and `_archive/TechBash.Static` into `site/static/` and author modular custom responsive CSS under `site/styles/` (`_tokens.css`, `_base.css`, `_layout.css`, `_header.css`, `_footer.css`, `_sections.css`, `_hero.css`, `_buttons.css`, `_blog.css`, `_archive.css`, `site.css`) matching `techbash-modern`'s visual design without Bootstrap 4; verify `npm run assets` produces `dist/assets/site.css`.
- [x] 3.4 Author `site/scripts/site.ts` implementing accessible mobile navigation toggle (`aria-expanded`, Escape key close), countdown timer, speaker wall horizontal scroll controls, and dynamic copyright year without jQuery or Knockout; verify compiled `dist/assets/scripts/site.js` works at 375px mobile and desktop viewports with no console errors or horizontal overflow.

## 4. Conference Pages & Integrations

- [x] 4.1 Create `site/data/sponsors.json` (grouped by Headline, Platinum, Gold, Silver, Bronze, Media tiers) and `site/partials/home/sponsors.cshtml` to render sponsors statically at build time; verify populated tiers render in priority order and empty tiers are omitted.
- [x] 4.2 Author the home page (`site/content/index.cshtml` or `index.html`) and modular home section partials (`hero`, `keynotes`, `why-attend`, `speaker-wall` with Sessionize embed, `schedule`, `workshops`, `sponsors`, `event-links`); verify `/` renders all sections with visual parity to `techbash-modern`.
- [x] 4.3 Author core informational and legal pages (`site/content/aboutus.md`, `schedule.md` with Sessionize embed, `privacy.md`, `code-of-conduct.md`, `contact.md` with Zoho Form integration and fallback contact details, and `404.md`); verify each route builds to its clean URL (`/aboutus/`, `/schedule/`, `/privacy/`, `/code-of-conduct/`, `/contact/`, `/404.html`) and renders cleanly on mobile and desktop.

## 5. Blog Archive & Historical Event Archive

- [x] 5.1 Migrate all 2019–2026 blog posts from `_archive/TechBash.Static` into `site/content/blog/YYYY/MM/DD/*.md`, normalizing front matter (`title`, `date`, `summary`) and auditing any non-ASCII slugs; verify `site/content/blog/index.cshtml` auto-generates `/blog/index.html` sorted newest first and `dist/feed.xml` includes the migrated posts.
- [x] 5.2 Migrate historical archive data (`archive-materials.json`, `archive-schedules.json`) and historical event assets (speaker/sponsor images) into `site/data/` and `site/static/`, and create `site/content/archive/index.cshtml` plus per-year archive pages (`site/content/2016/` through `site/content/2026/`); verify `/archive/` and every `/<year>/` route render cleanly on mobile and desktop and appear in `dist/sitemap.xml`.

## 6. Hosting, Redirects & End-to-End Verification

- [x] 6.1 Create `site/static/staticwebapp.config.json` configuring the `/404.html` response override (status 404), `/api/rss` -> `/feed.xml` and `/api/sitemap` -> `/sitemap.xml`, and HTTP 301 redirects for legacy Cloudscribe URLs (including any normalized blog slugs); verify the config JSON is valid and copied to `dist/staticwebapp.config.json`.
- [x] 6.2 Create `.github/workflows/azure-static-web-apps.yml` using `.NET 9` and `Node 24` to run tests, build assets and static output, and upload `dist/` to Azure Static Web Apps on `main` pushes and PR open/sync/close events; verify workflow YAML syntax and step ordering (`StaticGen` -> `npm run assets` -> deploy `dist`).
- [x] 6.3 Run a full end-to-end verification (`dotnet test`, `./build.ps1 -Mode Build`, and browser inspection of `/`, `/aboutus/`, `/schedule/`, `/contact/`, `/blog/`, `/archive/`, `/2017/`, `/404.html`, `/feed.xml`, `/sitemap.xml` at desktop and 375px mobile viewports); verify zero broken internal links, zero console errors, and visual parity with `techbash-modern`.
