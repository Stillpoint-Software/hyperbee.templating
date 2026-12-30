# Hyperbee Templating docs site

Renders the Markdown in `docs/site` with [Starlight](https://starlight.astro.build/).
Edit pages there. This folder holds only the theme and build setup.

## Run it locally

Requires Node 22.23.4 or later.

```bash
cd docs/starlight
npm ci
npm run dev
```

Open http://localhost:4321/hyperbee.templating/. Pages reload as you edit.
Restart the server after changing `title`, `parent`, or `nav_order`, because the sidebar is built at startup.

Search works only in a production build:

```bash
npm run build
npm run preview
```

## Add a page

Add a Markdown file under `docs/site` with this front matter:

```yaml
---
title: My Page
description: One sentence that says what the page answers.
parent: Overview   # optional: the title of the parent page
nav_order: 5
---
```

The build fails if `title` or `description` is missing.

## AI and search discovery

`llms.txt` is generated on every build from `docs/site/llms-intro.txt` and each page's title and description.
`llms-full.txt` holds the summary and the full text of every page.
Edit `llms-intro.txt` when the install steps, the main API, or the common tasks change.

Pushing to `main` publishes the site through `.github/workflows/deploy-gh-pages.yml`.

`template-tokens.mjs` colors template tokens such as `{{name}}` in every code block, also inside C# strings.
