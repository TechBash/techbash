# Spec Delta

## Purpose

Defines Markdown blog authoring, automated blog index generation, build-time RSS syndication, and XML sitemap generation for TechBash.com.

## ADDED Requirements

### Requirement: Markdown blog post authoring and URL structure
The site SHALL compile Markdown blog posts organized under `blog/YYYY/MM/DD/<slug>.md` with YAML front matter (`title`, `date`, `summary`, optional `author` and `tags`) into clean URLs at `/blog/YYYY/MM/DD/<slug>/`.

#### Scenario: Migrated blog post compiles to dated clean URL
- **WHEN** a Markdown blog post exists at `blog/2026/09/29/techbash-2026-kicks-off-in-exactly-two-weeks.md`
- **THEN** the compiler renders it with the blog post layout to `blog/2026/09/29/techbash-2026-kicks-off-in-exactly-two-weeks/index.html`

### Requirement: Automated blog index page
The site SHALL automatically generate the `/blog/` index listing all published blog posts sorted in reverse chronological order with publication date, title, summary, and link to each post.

#### Scenario: Blog index lists posts newest first
- **WHEN** the site builds with multiple blog posts across 2019–2026
- **THEN** `/blog/index.html` lists the posts ordered from newest to oldest without requiring manual edits to the index page

### Requirement: Build-time RSS feed generation
The compiler SHALL generate a valid RSS 2.0 XML feed from published blog posts at build time and expose it at `/feed.xml` (and support `/api/rss` compatibility for legacy subscribers).

#### Scenario: RSS feed contains recent blog posts
- **WHEN** the site builds with published blog posts
- **THEN** the generated RSS XML contains channel metadata and `<item>` entries with title, absolute link, publication date (`pubDate`), and description/summary sorted newest first

### Requirement: Build-time XML sitemap generation
The compiler SHALL generate a valid `sitemap.xml` at the output root listing all indexable public HTML routes (conference pages, blog posts, and archive pages) using absolute canonical URLs while excluding non-indexable pages such as `404.html`.

#### Scenario: Sitemap includes public routes and excludes 404
- **WHEN** the site build completes
- **THEN** `sitemap.xml` exists at the output root, includes canonical `<loc>` URLs for all public pages, and omits `404.html`
