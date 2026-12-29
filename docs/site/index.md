---
layout: default
title: Text templates for .NET
description: "Render text templates in .NET with variables, C# expressions, conditions, loops, and your own methods. Install, first example, and syntax."
nav_order: 1
tableOfContents: false
hero:
  title: Text templates with C# expressions
  tagline: Fill in variables, run conditions and loops, and call your own methods from a plain text template.
  image:
    alt: Hyperbee logo
    light: ../starlight/src/assets/hyperbee-light.svg
    dark: ../starlight/src/assets/hyperbee-dark.svg
  actions:
    - text: Learn the syntax
      link: syntax/overview.html
      icon: right-arrow
    - text: View on GitHub
      link: https://github.com/Stillpoint-Software/hyperbee.templating
      icon: external
      variant: minimal
---

## Getting Started

```bash
dotnet add package Hyperbee.Templating
```

```csharp
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;

var template = "Hello {{name}}. {{if vip}}Welcome back! {{/if}}You have {{x => x.count<int> + 1}} messages.";

var result = Template.Render( template, new TemplateOptions
{
    Variables =
    {
        ["name"] = "Ada",
        ["vip"] = "yes",
        ["count"] = "2"
    }
} );

Console.WriteLine( result ); // Hello Ada. Welcome back! You have 3 messages.
```

## Features

* Variable substitution syntax engine
* Value replacements
* Expression replacements
* Token nesting
* Conditional tokens
* Conditional flow
* Iterators
* User-defined methods

## Usage

### Basic Example: Variable Substitution

```csharp
var template = "hello {{fullname}}.";

var result = Template.Render(template, new()
{
    Variables =
    {
        ["fullname"] = "{{first}} {{last}}",
        ["first"] = "Hari",
        ["last"] = "Seldon"
    }
});

Console.WriteLine(result); // Output: hello Hari Seldon.
```

For more examples and detailed instructions, refer to the [examples](syntax/examples.html) section.

## When to use it

**Use Hyperbee.Templating when:**

- You fill in text such as messages, SQL scripts, or configuration files, and simple replacement is not enough.
- You want to write expressions in C# instead of learning a template language.
- You need to read a template from a file or stream, and write the result to one.

**Use something else when:**

- **People you don't trust can edit the templates.** Expressions run C# code. Use [Scriban](https://github.com/scriban/scriban) or [Fluid](https://github.com/sebastienros/fluid), which only expose what you allow.
- **You generate HTML pages.** Use [Razor](https://learn.microsoft.com/aspnet/core/mvc/views/razor), which encodes values. This library does not.
- **You share templates with other languages.** Use Mustache or Liquid, with [Handlebars.Net](https://github.com/Handlebars-Net/Handlebars.Net) or Fluid.
- **You only insert a few values.** String interpolation is simpler.

## Credits

Special thanks to:

- [Starlight](https://starlight.astro.build/) for the documentation theme.

## Contributing

We welcome contributions! Please see our [Contributing Guide](https://github.com/Stillpoint-Software/.github/blob/main/.github/CONTRIBUTING.md) for more details.
