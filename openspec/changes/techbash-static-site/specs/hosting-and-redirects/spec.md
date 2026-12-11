# Spec Delta

## Purpose

Defines Azure Static Web Apps deployment, CI/CD automation via GitHub Actions, custom 404 routing, and permanent redirects for legacy Cloudscribe URLs.

## ADDED Requirements

### Requirement: Azure Static Web Apps GitHub Actions CI/CD
The repository SHALL include a GitHub Actions workflow that builds frontend assets and compiles the static site using matching .NET 9 and Node 24 toolchains, then deploys the generated output directory to Azure Static Web Apps on pushes to `main` and manages pull request preview environments.

#### Scenario: Push to main triggers build and deploy
- **WHEN** commits are pushed to the `main` branch
- **THEN** the workflow installs .NET 9 and Node 24, runs the asset pipeline and static compiler, and uploads the generated static output to Azure Static Web Apps

#### Scenario: Pull request lifecycle manages preview environments
- **WHEN** a pull request targeting `main` is opened, updated, or closed
- **THEN** the workflow builds and uploads a preview environment on open/sync and closes the preview environment when the pull request is closed

### Requirement: Legacy Cloudscribe URL redirects
The site SHALL include an Azure Static Web Apps configuration (`staticwebapp.config.json`) in the published output that maps legacy Cloudscribe routes to their new static equivalents using HTTP 301 redirects.

#### Scenario: Legacy Cloudscribe feed and sitemap routes redirect cleanly
- **WHEN** a client requests legacy Cloudscribe endpoints such as `/api/rss`, `/api/sitemap`, `/home`, or `/privacy/index`
- **THEN** Azure Static Web Apps responds with a 301 redirect (or rewrite for `/api/rss` if serving XML directly) to the corresponding static asset or route

### Requirement: Custom 404 response override
The Azure Static Web Apps configuration SHALL serve the generated `404.html` page with an HTTP 404 status code for unmatched routes.

#### Scenario: Unknown path serves branded 404 with 404 status
- **WHEN** a visitor requests a non-existent path on the hosted site
- **THEN** Azure Static Web Apps serves `/404.html` while preserving the HTTP 404 status code
