# Spec Delta

## Purpose

Defines the current conference site pages and third-party integrations, including home sections, build-time data-driven sponsors, Sessionize speaker/schedule embeds, Zoho Campaigns newsletter signup, Zoho Forms contact page, legal pages, and custom 404.

## ADDED Requirements

### Requirement: Conference landing page and core informational pages
The site SHALL provide the home landing page (with hero, keynotes, why attend, speaker wall, schedule overview, workshops, sponsors, and event links) as well as dedicated pages for About (`/aboutus/`), Schedule (`/schedule/`), Privacy Policy (`/privacy/`), and Code of Conduct (`/code-of-conduct/`).

#### Scenario: Visitor navigates core conference pages
- **WHEN** a visitor loads `/`, `/aboutus/`, `/schedule/`, `/privacy/`, or `/code-of-conduct/`
- **THEN** each route returns static HTML wrapped in the shared site chrome with mobile-responsive layout

### Requirement: Build-time data-driven sponsor rendering
The site SHALL store current event sponsors in a structured JSON or YAML data file grouped by sponsorship tier (Headline, Platinum, Gold, Silver, Bronze, Media) and render sponsor sections at build time via a Razor partial without client-side API calls.

#### Scenario: Sponsors rendered statically by tier
- **WHEN** the sponsors data file contains sponsors across multiple tiers and the site is built
- **THEN** the generated HTML renders each populated tier in priority order with sponsor logos, alt text, and outbound links, and omits empty tiers

### Requirement: Sessionize speaker wall and schedule integration
The current conference speaker wall and schedule pages SHALL integrate with Sessionize client-side embeds configured via site data so speaker and session updates from Sessionize appear without requiring manual HTML edits.

#### Scenario: Speaker wall and schedule load Sessionize embeds
- **WHEN** a visitor views the speaker wall section or `/schedule/` page
- **THEN** the page includes the configured Sessionize embed container and script to render current speakers and sessions

### Requirement: Zoho Campaigns newsletter signup
The site SHALL include a shared newsletter signup section powered by the static Zoho Campaigns web opt-in form so visitors can subscribe from any page without a custom backend endpoint.

#### Scenario: Visitor submits newsletter email
- **WHEN** a visitor enters a valid email address in the newsletter section and submits the form
- **THEN** the form posts directly to the configured Zoho Campaigns opt-in endpoint

### Requirement: Zoho Forms contact page
The site SHALL provide a `/contact/` page that integrates a Zoho Form for attendee, speaker, and sponsor inquiries without requiring server-side form handling.

#### Scenario: Visitor accesses the contact page
- **WHEN** a visitor navigates to `/contact/`
- **THEN** the page renders within the shared site layout and displays the configured Zoho Form integration along with fallback contact details

### Requirement: Custom 404 error page
The site SHALL generate a styled `404.html` page using the shared layout chrome that informs visitors a page was not found and links back to primary site sections.

#### Scenario: Missing route renders branded 404 page
- **WHEN** a visitor requests a non-existent URL on the deployed site
- **THEN** the site displays the branded TechBash 404 page with navigation links back to the home page, schedule, blog, and archive
