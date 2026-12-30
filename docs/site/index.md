---
layout: default
title: Text templates for .NET
description: "Fast text templates for .NET: rich expressions, conditions, loops, your own methods and streaming files. Write email, code, SQL, reports and config."
nav_order: 1
tableOfContents: false
hero:
  title: Text templates for .NET
  tagline: Write the text the way it should look. Add your data, real expressions and your own methods. Get emails, code, SQL, reports and config files, fast and at any size.
  image:
    alt: Hyperbee logo
    light: ../starlight/src/assets/hyperbee-light.svg
    dark: ../starlight/src/assets/hyperbee-dark.svg
  actions:
    - text: Get started
      link: getting-started.html
      icon: right-arrow
    - text: Browse the guides
      link: guides/guides.html
      variant: minimal
---

A template looks like the text you want, with tokens where the text changes:

```txt title="Template"
Hi {{name}},

You left {{count}} {{x => x.count<int> == 1 ? "book" : "books"}} in your cart:
{{each id:x => x.books.Split( ',' )}}  * {{x => x.Title( x.id )}}
{{/each}}{{if member}}As a member, you pay no shipping.{{/if}}
```

```text
Hi Ada,

You left 2 books in your cart:
  * The Night Train
  * Salt & Honey
As a member, you pay no shipping.
```

Those few lines use a variable, an expression, a loop, a condition, and a method from your own code. There is not much more to learn. [Build your first template](getting-started.html)

## Small, fast and capable

<div class="hb-facts">
<div>

Fast

A short message renders in about 3 microseconds. Expressions are compiled once and then reused.

</div>
<div>

Any size

Files are read and written a piece at a time. A 100 MB template needed 15 MB of extra memory.

</div>
<div>

Rich expressions

Calculate, compare, format, and query lists, with typed values, right where the text needs them.

</div>
<div>

Your own methods

Templates can call your code. Offer a price list, a formatter, or any service you have.

</div>
<div>

Values that build on values

Define a host name once and use it in ten other values. Layer the overrides on top.

</div>
<div>

Fits any file

Pick the delimiters: `{{ }}`, `${ }`, `#{ }` or `{ }`. Your file keeps its own syntax.

</div>
</div>

The speed and memory were measured. See [the numbers and the conditions](concepts/performance.html).

## What people write with it

<div class="hb-links">
<a href="guides/messages.html"><strong>Emails and messages</strong>Receipts, alerts and reminders with loops, plurals and safe HTML.</a>
<a href="guides/generate-files.html"><strong>Code and scripts</strong>Classes, project files and shell scripts from a small model.</a>
<a href="guides/sql.html"><strong>SQL</strong>Real .sql files with optional filters and sorting.</a>
<a href="guides/environments.html"><strong>Config files</strong>One nginx.conf or .env template for every environment.</a>
<a href="guides/many-machines.html"><strong>Deployments</strong>Settings for each server from defaults, role and machine.</a>
<a href="guides/dependency-injection.html"><strong>Anything your app knows</strong>Templates that call your own services.</a>
</div>

## Isn't this what appsettings.json does?

No, and the two work well together. .NET configuration **gives settings to a running .NET application**. Templating **writes text**, for anyone and anything: a customer, a web server, a database, a compiler.

If your own app needs a different value in production, `appsettings.Production.json` does that. When you need an `nginx.conf`, a welcome email or a generated class, you need text with your values in it, and often some logic. You can even [fill a template from your configuration](concepts/configuration.html).

## Know what a template can do

An expression can do what your application can, so use templates that you trust. You can also turn expressions off, choose the methods a template can call, and check every value before it is written. [Read about security](security/security.html)

## Install

```bash
dotnet add package Hyperbee.Templating
```

```csharp
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;

var options = new TemplateOptions().AddVariable( "name", "Ada" );

Console.WriteLine( Template.Render( "Hello {{name}}!", options ) );
```

```text
Hello Ada!
```

It targets .NET 10, .NET 11 and .NET Standard 2.1, under the MIT license. The [source is on GitHub](https://github.com/Stillpoint-Software/hyperbee.templating), and [contributions are welcome](https://github.com/Stillpoint-Software/.github/blob/main/.github/CONTRIBUTING.md). This site is built with [Starlight](https://starlight.astro.build/).
