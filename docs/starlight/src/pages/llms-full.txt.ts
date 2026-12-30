import type { APIRoute } from 'astro';
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { readPages, sidebarFromFrontMatter } from '../../sidebar.mjs';

// Serves llms-full.txt: the summary in docs/site/llms-intro.txt, then the text of every page in sidebar
// order, so that an AI tool can read all of the documentation with one request.
const content = resolve('../site');
const site = 'https://stillpoint-software.github.io/hyperbee.templating/';

type Item = { slug?: string; items?: Item[] };
const slugs = (items: Item[]): string[] =>
  items.flatMap((item) => (item.items ? slugs(item.items) : [item.slug!]));

export const GET: APIRoute = () => {
  const pages = new Map(readPages(content).map((page) => [page.slug, page]));
  const texts = slugs(sidebarFromFrontMatter(content)).map((slug) => {
    const url = `${site}${slug}.html`;
    const body = readFileSync(join(content, pages.get(slug)!.file), 'utf8')
      .replace(/^\uFEFF?---\r?\n[\s\S]*?\r?\n---\r?\n/, '')
      // links between pages are relative, and mean nothing outside the site
      .replace(/\]\((?!https?:)([^)\s]+)\)/g, (_, link) => `](${new URL(link, url)})`)
      .replace(/<a href="(?!https?:)([^"]+)">/g, (_, link) => `<a href="${new URL(link, url)}">`)
      .trim();
    return `Source: ${url}\n\n${body}`;
  });

  const intro = readFileSync(join(content, 'llms-intro.txt'), 'utf8').trim();

  return new Response(`${[intro, ...texts].join('\n\n---\n\n')}\n`, {
    headers: { 'Content-Type': 'text/plain; charset=utf-8' },
  });
};
