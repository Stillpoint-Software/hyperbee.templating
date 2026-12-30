---
layout: default
title: Text templates for .NET
description: "Text templates for .NET with layered variables, C# expressions, conditions and loops. Generate config files, scripts, SQL and code for any target."
nav_order: 1
tableOfContents: false
hero:
  title: Text templates with C# expressions
  tagline: Layer your variables, override them for each environment or machine, and render config files, scripts, SQL and messages from one set of templates.
  image:
    alt: Hyperbee logo
    light: ../starlight/src/assets/hyperbee-light.svg
    dark: ../starlight/src/assets/hyperbee-dark.svg
  actions:
    - text: Get started
      link: getting-started.html
      icon: right-arrow
    - text: View on GitHub
      link: https://github.com/Stillpoint-Software/hyperbee.templating
      icon: external
      variant: minimal
---

## One template, every environment

Define a value once and override only what differs. Everything built from it follows.

```csharp
using Hyperbee.Collections;
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;

var variables = new LinkedDictionary<string, string>( StringComparer.OrdinalIgnoreCase );

variables.Push( "defaults", new Dictionary<string, string>
{
    ["env"] = "dev",
    ["host"] = "localhost",
    ["connection"] = "Server={{host}};Database=orders_{{env}}"
} );

variables.Push( "production", new Dictionary<string, string>
{
    ["env"] = "prod",
    ["host"] = "db.prod.internal"
} );

var template = "{{connection}}{{if x => x.env == \"prod\"}};Encrypt=true{{/if}}";

Console.WriteLine( Template.Render( template, new TemplateOptions( variables ) ) );
```

```text
Server=db.prod.internal;Database=orders_prod;Encrypt=true
```

The layers come from `LinkedDictionary` in [Hyperbee.Collections](https://stillpoint-software.github.io/hyperbee.collections/). For a template without them, all you need is:

```bash
dotnet add package Hyperbee.Templating
```

## What it does well

- **[Layered variables](concepts/scopes.html).** Stack defaults, environment, role and machine. Values can refer to each other, and are resolved when they are used, so an override at the top reaches everything below it.
- **[Real C# in expressions](concepts/expressions.html).** Use LINQ, `switch`, string interpolation and typed values. There is no second language to learn.
- **[Your own methods](syntax/methods.html).** Register a delegate, and any .NET code is available to a template.
- **[A say in every value](syntax/token-handler.html).** One function sees each token before it is written. Use it to fetch secrets, stop on missing values, or mask output.
- **[Conditions, loops and inline values](syntax/overview.html).** Nest them as deep as you need.
- **[Delimiters that fit the file](syntax/tokens.html#token-delimiters).** Choose `{{ }}`, `${ }`, `#{ }` or `{ }`.
- **Files and streams.** Templates of any size are rendered as they are read.

## What people build with it

- [Configuration files for each environment](guides/environments.html)
- [Settings for every machine in a deployment](guides/many-machines.html)
- [SQL statements with optional parts](guides/sql.html)
- [Scripts, project files and source code](guides/generate-files.html)
- Emails, notifications and other messages

Templates can run C#, so treat them like source code: render only the ones you trust. [Trust and security](concepts/trust.html) explains how.

## Credits

Special thanks to:

- [Starlight](https://starlight.astro.build/) for the documentation theme.

## Contributing

We welcome contributions! Please see our [Contributing Guide](https://github.com/Stillpoint-Software/.github/blob/main/.github/CONTRIBUTING.md) for more details.
