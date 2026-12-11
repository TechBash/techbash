# Spec Delta

## Purpose

Defines the frontend asset bundling pipeline and custom responsive theme that reproduces the visual design of TechBash.com across desktop and mobile viewports without legacy CSS or JavaScript framework dependencies.

## ADDED Requirements

### Requirement: Modular CSS bundling and minification
The asset pipeline SHALL bundle CSS entry points with `@import` composition and minify them into the generated static output while excluding underscore-prefixed CSS partial files from standalone emission.

#### Scenario: Entry stylesheet bundles partials into minified output
- **WHEN** the asset pipeline builds a CSS entry file that imports underscore-prefixed token and component partials
- **THEN** a single minified stylesheet is emitted to the output assets directory and no underscore-prefixed files are emitted standalone

### Requirement: TypeScript compilation and browser bundling
The asset pipeline SHALL compile and minify TypeScript source files into browser-ready JavaScript bundles without requiring external runtime dependencies such as jQuery or Knockout.js.

#### Scenario: Site script compiles to minified browser bundle
- **WHEN** the asset pipeline processes the TypeScript source files
- **THEN** minified browser-compatible JavaScript files are emitted to the output assets directory

### Requirement: Visual parity with existing TechBash.com design
The custom theme SHALL preserve the visual identity of `techbash-modern`, including brand typography, color palette, 7-segment top and footer color bands, alternating light/dark/blue content bands, and button styling, using custom CSS tokens rather than Bootstrap 4.

#### Scenario: Theme renders core brand visual elements
- **WHEN** a visitor loads the home page or an inner content page
- **THEN** the page displays the TechBash brand logo, 7-segment color bands, consistent brand typography, and themed section bands matching the existing site design

### Requirement: Mobile-first responsive layout
All site pages, navigation, content sections, sponsor grids, blog listings, and archive tables SHALL adapt cleanly to mobile, tablet, and desktop viewports without horizontal page overflow.

#### Scenario: Mobile viewport renders without horizontal overflow
- **WHEN** a visitor views any page on a 375px-wide mobile screen
- **THEN** text remains readable, interactive targets are tappable, navigation collapses into an accessible mobile menu, and the page has no unintended horizontal scroll

### Requirement: Content and style separation
Page content files SHALL NOT contain compiled asset output or require inline layout styling; generated CSS and JS assets SHALL be written only to the gitignored build output directory.

#### Scenario: Build does not dirty source directories with compiled assets
- **WHEN** a full site build runs
- **THEN** all bundled CSS and JS outputs are written exclusively to the output directory and no generated asset files are written into version-controlled source folders
