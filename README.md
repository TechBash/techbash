# TechBash.com Static Site

Static web application for [TechBash.com](https://techbash.com) built with a custom `.NET 9` Razor + Markdown compiler (`TechBash.StaticGen`) and a `Node 24` / `esbuild` asset pipeline, deployed to Azure Static Web Apps.

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Node.js 24+](https://nodejs.org/)

## Project Structure

- `src/TechBash.StaticGen/` — `.NET 9` static site compiler (`Markdig`, `RazorLight`, `YamlDotNet`) and local preview server
- `tests/TechBash.StaticGen.Tests/` — xUnit test suite for the compiler
- `tools/asset-pipeline.mjs` — `esbuild` bundler for CSS and TypeScript
- `site/content/` — Markdown, Razor, and HTML pages (conference pages, 2019–2026 blog, 2016–2026 archive)
- `site/data/` — Structured JSON/YAML data (`site.json`, `navigation.json`, `sponsors.json`, archive data)
- `site/templates/` — Shared Razor layout templates (`default`, `home`, `blog-post`, `archive`)
- `site/partials/` — Reusable chrome and section partials (header, footer, newsletter, social strip, sponsors, etc.)
- `site/styles/` — Modular custom responsive CSS partials and entry stylesheet
- `site/scripts/` — TypeScript browser scripts
- `site/static/` — Static passthrough files (images, icons, PDFs, `staticwebapp.config.json`)
- `dist/` — Gitignored generated static output

## Local Build & Preview

```powershell
# Build static HTML/XML and bundle CSS/JS into dist/
./build.ps1 -Mode Build

# Build and start local preview server on http://localhost:4281
./build.ps1 -Mode All -Port 4281

# Serve existing dist/ without rebuilding
./build.ps1 -Mode Run -Port 4281
```

## Running Tests

```powershell
dotnet test TechBash.sln
```
