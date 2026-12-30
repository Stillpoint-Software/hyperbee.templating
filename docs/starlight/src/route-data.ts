import { defineRouteMiddleware } from '@astrojs/starlight/route-data';

const siteName = 'Hyperbee Templating';

// Finishes the metadata that search engines read:
// - The address of the home page is the site root. Starlight gives /index.html, because pages are built as files.
// - Each page describes itself with JSON-LD.
export const onRequest = defineRouteMiddleware((context) => {
  const { entry, head, pagination, sidebar } = context.locals.starlightRoute;
  if (entry.id === '404') return;

  // The first page of a section is "Overview" in the sidebar. Name the section in the previous and next links.
  for (const link of [pagination.prev, pagination.next]) {
    const section = sidebar.find(
      (item) => item.type === 'group' && item.entries[0]?.type === 'link' && item.entries[0].href === link?.href,
    );
    if (link && section) link.label = section.label;
  }

  const canonical = head.find((item) => item.tag === 'link' && item.attrs?.rel === 'canonical');
  const ogUrl = head.find((item) => item.tag === 'meta' && item.attrs?.property === 'og:url');
  if (!canonical?.attrs || !ogUrl?.attrs) throw new Error(`${entry.id}: the page has no canonical link or og:url`);

  const url = String(canonical.attrs.href).replace(/\/index\.html$/, '/');
  canonical.attrs.href = url;
  ogUrl.attrs.content = url;

  const isHome = url.endsWith('/');
  const data = {
    '@context': 'https://schema.org',
    '@type': isHome ? 'WebSite' : 'WebPage',
    ...(isHome && { name: siteName }),
    headline: entry.data.title,
    description: entry.data.description,
    url,
  };
  // Escape "<" so that text such as "</script>" cannot end the script element.
  const content = JSON.stringify(data).replaceAll('<', '\\u003c');
  head.push({ tag: 'script', attrs: { type: 'application/ld+json' }, content });
});
