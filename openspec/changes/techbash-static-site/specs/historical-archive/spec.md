# Spec Delta

## Purpose

Defines the historical TechBash event archive (`/archive/` and per-year pages from 2016 onward) powered by structured archive data so past conference details, schedules, speakers, sponsors, and materials remain browsable without manual layout duplication.

## ADDED Requirements

### Requirement: Historical archive hub page
The site SHALL provide an `/archive/` overview page listing past TechBash conference years (2016–2026) with summary metadata (year, dates, venue/notes) and links to each year's dedicated archive page.

#### Scenario: Visitor browses archive hub
- **WHEN** a visitor navigates to `/archive/`
- **THEN** the page displays all documented TechBash years in reverse chronological order with links to each year's archive page

### Requirement: Per-year historical event pages driven by structured data
Each archived conference year SHALL have a clean URL at `/<year>/` (such as `/2016/` through `/2026/`) rendered with the shared archive layout and structured archive data (event summary, schedules, speakers, sponsors, photos/videos, and materials) where available.

#### Scenario: Year archive page renders structured historical details
- **WHEN** a visitor navigates to `/2017/` or another archived event year
- **THEN** the page renders within the shared site chrome and displays that year's event overview, available speaker/sponsor/schedule records, and archive navigation links

### Requirement: Extensible archive structure for future years
Adding a new past conference year SHALL require only adding or updating structured archive data and a year content entry without modifying the compiler or shared layout templates.

#### Scenario: New conference year added to archive data
- **WHEN** a maintainer adds a new year entry to the archive data and content folder and rebuilds the site
- **THEN** the `/archive/` hub and the new `/<year>/` page automatically appear in the static output and `sitemap.xml`
