# Spec Delta

## Purpose

Defines the static site compiler that transforms Markdown, Razor, and HTML content sources, YAML front matter, structured data files, and reusable partials into static HTML output with clean URLs.

## ADDED Requirements

### Requirement: Multi-format page compilation
The compiler SHALL process Markdown (`.md`, `.markdown`), Razor (`.cshtml`, `.razor`), and HTML (`.html`, `.htm`) source files under the content root into static HTML output files.

#### Scenario: Markdown page compiled to HTML
- **WHEN** the compiler runs on a Markdown file in the content root
- **THEN** it renders the Markdown body to HTML, applies the resolved layout template, and writes the resulting HTML file to the output directory

#### Scenario: Razor page compiled to HTML
- **WHEN** the compiler runs on a Razor file in the content root
- **THEN** it executes the Razor template against the page context and writes the rendered HTML file to the output directory

### Requirement: YAML front matter and metadata inheritance
The compiler SHALL parse optional YAML front matter at the top of any page or partial file and expose key-value metadata to templates, token substitutions, and nested includes.

#### Scenario: Page front matter overrides default metadata
- **WHEN** a page defines `title` and `metaDescription` in YAML front matter
- **THEN** the rendered HTML uses those values in the layout template and variable token replacements

#### Scenario: Partial front matter overrides caller metadata
- **WHEN** a page includes a partial and both define the same metadata key
- **THEN** the partial's own front matter value takes precedence within that partial while unoverridden caller metadata remains accessible

### Requirement: Reusable partial includes and circular include protection
The compiler SHALL resolve build-time includes from both token syntax (`{{> path}}`) and Razor include helpers across Markdown, HTML, and Razor files while rejecting circular or out-of-root include paths.

#### Scenario: Razor partial included inside Markdown
- **WHEN** a Markdown page references a Razor partial using include token syntax
- **THEN** the compiler renders the Razor partial at build time and embeds its output into the page before final HTML emission

#### Scenario: Circular include fails the build
- **WHEN** partial A includes partial B and partial B includes partial A
- **THEN** the compiler aborts with a non-zero exit code and reports the circular include error

#### Scenario: Path traversal outside site root is rejected
- **WHEN** a page attempts to include a file outside the configured site root using relative parent segments
- **THEN** the compiler rejects the include and fails the build

### Requirement: Structured data access during compilation
The compiler SHALL load structured JSON and YAML files from the dedicated data directory and expose them to Razor templates and partials during page rendering.

#### Scenario: Razor partial renders structured data
- **WHEN** a Razor partial reads a data file from the data directory (such as sponsors or site configuration)
- **THEN** the compiler provides the parsed data at build time so the partial renders static HTML without requiring client-side API calls

### Requirement: Clean URL output routing
The compiler SHALL map non-index content files to directory-based clean URLs (`<slug>/index.html`) while keeping `index.*` files at their directory root as `index.html`.

#### Scenario: Named page maps to clean URL folder
- **WHEN** the content root contains `aboutus.md`
- **THEN** the compiler writes the output to `aboutus/index.html`

#### Scenario: Index page maps to folder root
- **WHEN** the content root contains `archive/index.html`
- **THEN** the compiler writes the output to `archive/index.html`

### Requirement: Separation of reserved folders and static passthrough
The compiler SHALL exclude templates, partials, data files, and raw source assets from direct page emission while copying static files into the output directory preserving relative paths.

#### Scenario: Reserved directories are not emitted as standalone pages
- **WHEN** the build runs with files in templates, partials, data, and source style/script folders
- **THEN** none of those source files appear as standalone pages in the generated output directory

#### Scenario: Static files copied to output
- **WHEN** static assets (images, icons, PDFs, or hosting configuration) exist in the static directory
- **THEN** the compiler copies them into the output directory preserving their relative paths

### Requirement: Local development server
The compiler CLI SHALL provide a local static preview server mode that serves generated output with clean URL directory resolution and standard MIME types.

#### Scenario: Local server resolves clean URL directory
- **WHEN** a developer requests `/aboutus` or `/aboutus/` from the local preview server
- **THEN** the server responds with HTTP 200 and serves `aboutus/index.html` with `text/html` content type

#### Scenario: Local server serves 404 for missing routes
- **WHEN** a developer requests a path that does not exist in the generated output
- **THEN** the server responds with HTTP 404
