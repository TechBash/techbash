# Proposal

## Why

TechBash.com currently runs on an ASP.NET Core 6 / Cloudscribe CMS backed by SQL Server, carrying heavy runtime, database, and legacy frontend (Bootstrap 4, jQuery, Knockout.js) overhead for what is primarily an event and content website. Reworking it into a static web application eliminates database and CMS hosting complexity while enabling fast, maintainable content authoring in Razor and Markdown with clean separation of content and style.

## What Changes

- Build a custom `.NET 9` static site compiler (`Markdig` + `RazorLight` + `YamlDotNet`) that compiles Markdown, Razor, and HTML pages with YAML front matter, structured JSON/YAML data, and token/partial includes into static HTML with clean URLs.
- Establish a Node 24 / `esbuild` asset pipeline and custom responsive CSS theme that reproduces the current `techbash-modern` visual design (color bands, typography, layout rhythm, and mobile responsiveness) without Bootstrap 4, jQuery, or Knockout.js.
- Extract shared site chrome (header, mobile navigation, 7-segment color bands, Zoho Campaigns newsletter opt-in, social strip, footer, meta/icon tags) into reusable templates and partials, with strict separation between `site/content/`, `site/data/`, `site/templates/`, `site/partials/`, `site/styles/`, `site/scripts/`, and `site/static/`.
- Implement current conference pages (Home, About, Schedule, Sponsors rendered at build time from structured JSON/YAML data, Speakers/Schedule via Sessionize client-side embeds, Contact via Zoho Forms, Privacy Policy, Code of Conduct, and custom 404).
- Migrate the 2019–2026 blog archive into Markdown posts with an auto-generated blog index, build-time RSS feed (`/api/rss` compatible), and `sitemap.xml`.
- Support the 2016–2026 historical event archive (`/archive/` and `/2016/`–`/2026/`) backed by structured archive data files.
- Configure Azure Static Web Apps deployment via GitHub Actions and legacy Cloudscribe URL redirects in `staticwebapp.config.json`.

## Capabilities

### New Capabilities
- `static-site-compiler`: Compiles Markdown, Razor, and HTML sources with YAML front matter, structured JSON/YAML data, reusable includes, and clean URL routing into static output.
- `asset-pipeline-and-theme`: Bundles and minifies modular CSS and TypeScript via `esbuild`, providing a custom responsive theme with visual parity to `techbash-modern` and full mobile support.
- `shared-layout-chrome`: Defines reusable Razor layout templates and shared partials for header, mobile navigation, color bands, newsletter signup, social strip, footer, and head metadata.
- `conference-pages`: Covers current conference site pages and integrations including build-time data-driven sponsors, Sessionize speaker/schedule embeds, Zoho Forms contact page, Zoho Campaigns newsletter, legal pages, and custom 404.
- `blog-and-feeds`: Manages Markdown blog posts (2019–2026), automated blog listing, build-time RSS feed generation, and `sitemap.xml` generation.
- `historical-archive`: Provides the `/archive/` hub and per-year historical event pages (2016–2026) driven by structured archive metadata and schedule data.
- `hosting-and-redirects`: Configures Azure Static Web Apps deployment via GitHub Actions, static routing, custom 404 handling, and redirects for legacy Cloudscribe URLs.

### Modified Capabilities
<!-- None; this is a greenfield static site project with no existing specs. -->

## Impact

- **New codebase**: Introduces `src/TechBash.StaticGen/` (.NET 9), `tools/` (Node 24 / `esbuild` asset pipeline), `site/` (content, data, templates, partials, styles, scripts, static assets), and `.github/workflows/azure-static-web-apps.yml`.
- **Replaced system**: Supersedes the Cloudscribe / SQL Server web application in `techbash-modern` (no database or runtime CMS required).
- **External integrations**: Retains Zoho Campaigns (newsletter), Zoho Forms (contact), and Sessionize (current-year speakers and schedule); removes Cloudscribe SimpleContactForm, Knockout.js, jQuery, and Bootstrap 4.
- **Migration sources**: Draws visual reference from `techbash-modern` and migrated blog/archive content from `_archive/TechBash.Static`.
