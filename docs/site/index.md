---
layout: default
title: Text templates for .NET
description: "Text templates for .NET with layered variables, rich expressions, conditions and loops. Generate config files, scripts, SQL, email and code from one template."
nav_order: 1
tableOfContents: false
hero:
  title: One template. Every environment.
  tagline: Write the file once. Layer in what changes for staging, for production, or for a single machine. Hyperbee.Templating works out the rest.
  image:
    alt: Hyperbee logo
    light: ../starlight/src/assets/hyperbee-light.svg
    dark: ../starlight/src/assets/hyperbee-dark.svg
  actions:
    - text: Get started
      link: getting-started.html
      icon: right-arrow
    - text: See what you can build
      link: guides/guides.html
      variant: minimal
---

<p class="hb-lead">It starts with one config file. Then staging needs a different host, production needs more workers, and one server needs its own port. Soon there are twelve copies, and nobody is sure which one is right.</p>

Keep one file instead:

```ini title="orders.template.conf"
database = {{database}}
workers  = {{x => x.cores<int> * 2}}
logging  = {{if production}}warning{{else}}debug{{/if}}
```

<div class="hb-columns">

```ini title="orders.dev.conf"
database = localhost/orders_dev
workers  = 4
logging  = debug
```

```ini title="orders.prod.conf"
database = db.internal/orders_prod
workers  = 32
logging  = warning
```

</div>

## Change one value, and the rest follows

Variables come in layers. Each layer says only what is different, and the highest one wins.

<div class="hb-layers">
<div><span>web2</span><span></span><span class="wins">cores = 32</span><span></span></div>
<div><span>production</span><span class="wins">host = db.internal</span><span>cores = 16</span><span class="wins">env = prod</span></div>
<div><span>defaults</span><span>host = localhost</span><span>cores = 2</span><span>env = dev</span></div>
<div class="result"><span>web2 gets</span><span>db.internal</span><span>32</span><span>prod</span></div>
</div>

Values can be built from other values. Write `database` once, as `{{host}}/orders_{{env}}`, and it is right on every machine, including the ones you add next year.

[See how layers work](concepts/scopes.html)

## Expressions that do real work

A template can do more than insert a value. It can calculate, choose, search and format.

<div class="hb-columns">

```txt title="Calculate"
{{x => x.price<decimal> * x.qty<int>}}
```

```txt title="Choose"
{{x => x.cores<int> > 8 ? "L" : "S"}}
```

```txt title="Repeat"
{{each s:x => x.servers.Split( ',' )}}
backup {{s}}
{{/each}}
```

```txt title="Call your own code"
{{x => x.Price( x.plan )}}
```

</div>

[See what expressions can do](concepts/expressions.html)

## What will you build?

<div class="hb-cards">
<div>

**Config for every environment**

One `appsettings.json` template for development, staging and production.

[Configure environments](guides/environments.html)

</div>
<div>

**A deployment tool**

Defaults, environment, role and machine, resolved for each server.

[Deploy to many machines](guides/many-machines.html)

</div>
<div>

**Email people want to read**

Receipts and alerts with loops, plurals and safe HTML.

[Write emails and messages](guides/messages.html)

</div>
<div>

**SQL you can review**

Real `.sql` files with optional filters, and no string building.

[Build SQL](guides/sql.html)

</div>
<div>

**Code that writes code**

Classes, scripts and project files from a small model.

[Generate code](guides/generate-files.html)

</div>
<div>

**Secrets that stay secret**

Passwords fetched from your vault at the moment they are needed.

[Use a vault](guides/secrets.html)

</div>
</div>

## You decide what a template can do

- **Offer your own methods.** Each set of options has its own, so different templates can call different things.
- **Turn expressions off**, or allow only the ones you have approved.
- **Check every value** before it is written: supply it, mask it, or stop the render.

By default, an expression can do whatever your application can, so start with templates you trust. [Security](security/security.html) shows how to set the limits.

## Try it

```bash
dotnet add package Hyperbee.Templating
```

```csharp
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;

var options = new TemplateOptions()
    .AddVariable( "name", "Ada" )
    .AddVariable( "count", "3" );

var template =
    """
    Hi {{name}}, you have {{count}} new
    {{x => x.count<int> == 1 ? "order" : "orders"}}.
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
Hi Ada, you have 3 new
orders.
```

It runs on .NET 8 and later, and is MIT licensed. [Get started](getting-started.html), read the [source](https://github.com/Stillpoint-Software/hyperbee.templating), or [contribute](https://github.com/Stillpoint-Software/.github/blob/main/.github/CONTRIBUTING.md). This site is built with [Starlight](https://starlight.astro.build/).
