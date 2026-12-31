import { defineConfig } from 'astro/config';
import starlight from '@astrojs/starlight';
import { fileURLToPath } from 'node:url';
import { sidebarFromFrontMatter } from './sidebar.mjs';
import { templateTokens } from './template-tokens.mjs';

const content = fileURLToPath(new URL('../site', import.meta.url));

export default defineConfig({
  site: 'https://stillpoint-software.github.io',
  base: '/hyperbee.templating',
  // Emit page.html rather than page/index.html, so published links keep working.
  build: { format: 'file' },
  integrations: [
    starlight({
      title: 'Hyperbee Templating',
      description: 'Smart Text Templates for .NET. Fast, with rich expressions, conditions, loops and your own methods.',
      logo: { light: './src/assets/hyperbee-light.svg', dark: './src/assets/hyperbee-dark.svg' },
      social: [
        { icon: 'github', label: 'GitHub', href: 'https://github.com/Stillpoint-Software/hyperbee.templating' },
      ],
      editLink: { baseUrl: 'https://github.com/Stillpoint-Software/hyperbee.templating/edit/main/docs/starlight/' },
      markdown: { processedDirs: ['../site'] },
      expressiveCode: {
        plugins: [templateTokens()],
        // long lines wrap on a phone; commands get a plain box, without a drawn terminal window
        defaultProps: { wrap: true, overridesByLang: { bash: { frame: 'none' } } },
      },
      customCss: [
        '@fontsource-variable/outfit',
        '@fontsource-variable/jetbrains-mono',
        './src/styles/hyperbee.css',
      ],
      routeMiddleware: './src/route-data.ts',
      components: {
        PageTitle: './src/components/PageTitle.astro',
        Footer: './src/components/Footer.astro',
      },
      sidebar: sidebarFromFrontMatter(content),
    }),
  ],
});
