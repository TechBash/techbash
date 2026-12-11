# Spec Delta

## Purpose

Defines the reusable layout templates and shared page chrome partials—including header, mobile navigation, color bands, newsletter signup, social strip, footer, and head metadata—so shared elements are maintained in one place across all pages.

## ADDED Requirements

### Requirement: Reusable layout templates
The site SHALL provide shared layout templates (such as a default inner-page layout, a full-bleed home layout, a blog post layout, and an archive layout) selectable via page front matter with an automatic fallback to the default layout.

#### Scenario: Page omits template key in front matter
- **WHEN** a content page does not specify a `template` key in its front matter
- **THEN** the compiler wraps its rendered body in the default layout template

#### Scenario: Page selects a specialized layout template
- **WHEN** a content page specifies `template: home.cshtml` in its front matter
- **THEN** the compiler wraps its rendered body in the home layout template

### Requirement: Modular shared chrome partials
Shared page regions—including `<head>` metadata and icons, top 7-segment color band, header and navigation, newsletter signup band, social media strip, footer color band, and footer—SHALL be authored as separate reusable partials included by layout templates rather than duplicated inline.

#### Scenario: Updating a shared partial updates all pages
- **WHEN** a navigation link or footer copyright detail is updated in its shared partial or data file and the site is rebuilt
- **THEN** every generated page reflects the change consistently

### Requirement: Accessible responsive navigation with mobile menu
The shared header SHALL render primary site navigation driven by structured navigation data, include a skip-to-content link, and provide an accessible mobile toggle button that opens and closes the menu on small viewports.

#### Scenario: Mobile visitor toggles navigation menu
- **WHEN** a visitor on a mobile viewport activates the navigation toggle button
- **THEN** the primary navigation menu expands, `aria-expanded` updates to `"true"`, and activating it again collapses the menu

### Requirement: Shared head metadata and social sharing tags
The shared head partial SHALL render `<title>`, meta description, canonical URL, favicon/app icons, and Open Graph / social meta tags populated from page front matter with site-wide defaults.

#### Scenario: Page-specific metadata overrides site defaults
- **WHEN** a page specifies custom `title` and `metaDescription` front matter
- **THEN** the generated `<head>` renders those values in `<title>`, `<meta name="description">`, and Open Graph tags
