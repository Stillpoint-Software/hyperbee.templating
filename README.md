# Hyperbee.Templating

`Hyperbee.Templating` renders text templates in .NET. Templates can use variables, C# expressions, conditions, loops, and your own methods.

```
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

Targets `net11.0`, `net10.0`, and `netstandard2.1`. MIT licensed. [Read the documentation](https://stillpoint-software.github.io/hyperbee.templating/).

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

## Features

* Variable substitution syntax engine
* Value replacements
* Expression replacements
* Token nesting
* Conditional tokens
* Conditional flow
* Iterators
* User-defined methods

## Packages

| Package | What it does |
|:--------|:-------------|
| `Hyperbee.Templating` | Renders templates. Expressions are written in C# and compiled with Roslyn. |
| `Hyperbee.Templating.Provider.XS` | Compiles expressions as [XS](https://stillpoint-software.github.io/hyperbee.xs/) instead of C#. See [XS expressions](https://stillpoint-software.github.io/hyperbee.templating/syntax/configuration.html#xs-expressions). |

## Basic Usage

### Variable Substitution

Use `Template.Render` to replace variables.

```csharp
var template = "hello {{name}}.";

var result = Template.Render(template, new()
{
    Variables =
    {
        ["name"] = "me"
    }
});

Console.WriteLine(result); // Output: hello me.
```

### Expression Substitution

```csharp
var template = "hello {{x => x.name.ToUpper()}}.";

var result = Template.Render(template, new()
{
    Variables =
    {
        ["name"] = "me"
    }
});

Console.WriteLine(result); // Output: hello ME.
```

### Token Nesting

Variable values can contain other tokens.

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

### Conditional Tokens

You can use conditional tokens to control the flow based on conditions.

```csharp
var template = "{{if condition}}hello {{name}}.{{/if}}";

var result = Template.Render(template, new()
{
    Variables =
    {
        ["condition"] = "true",
        ["name"] = "me"
    }
});

Console.WriteLine(result); // Output: hello me.
```

```csharp
var template = "hello {{if condition}}{{name1}}{{else}}{{name2}}{{/if}}.";

var result = Template.Render(template, new()
{
    Variables =
    {
        ["condition"] = "false",
        ["name1"] = "me",
        ["name2"] = "you",
    }
});

Console.WriteLine(result); // Output: hello you.
```

### While Statement

You can use a while statement to repeat a block of text while a condition is true.

```csharp
var template = "{{while x => x.counter<int> < 3}}{{counter}}{{counter:{{x => x.counter<int> + 1}}}}{{/while}}";

var result = Template.Render(template, new()
{
    Variables =
    {
        ["counter"] = "0"
    }
});

Console.WriteLine(result); // Output: 012
```

### Each Statement

```csharp
var template = "{{each n:x => x.list.Split( \",\" )}}World {{n}},{{/each}}";

var result = Template.Render(template, new()
{
    Variables = 
    { 
        ["list"] = "John,James,Sarah" 
    }
});

Console.WriteLine(result); // Output: World John,World James,World Sarah,
```

```csharp
var template = "{{each n:x => x.Where( t => Regex.IsMatch( t.Key, \"people*\" ) ).Select( t => t.Value )}}hello {{n}}. {{/each}}";

var result = Template.Render(template, new()
{
    Variables = 
    {
        ["people[0]"] = "John",
        ["people[1]"] = "Jane",
        ["people[2]"] = "Doe"
    }
});

Console.WriteLine(result); // Output: hello John. hello Jane. hello Doe. 
```

### Methods

You can invoke methods within token expressions.

```csharp
var options = new TemplateOptions()
    .AddVariable("name", "me")
    .AddMethod("ToUpper").Expression<string,string>( value => value.ToUpper() );

var template = "hello {{x => x.ToUpper( x.name )}}.";

var result = Template.Render(template, options);

Console.WriteLine(result); // Output: hello ME.
```

## Target frameworks

| Package                         | Targets                          | Oldest consumer |
|:--------------------------------|:---------------------------------|:----------------|
| Hyperbee.Templating             | `net11.0;net10.0;netstandard2.1` | net8.0 |
| Hyperbee.Templating.Provider.XS | `net11.0;net10.0;netstandard2.1` | net8.0 |

`net8.0` and `net9.0` both reached end of support on 2026-11-10 and are no longer built
directly. Both packages add `netstandard2.1` in their place, so a `net8.0` or `net9.0`
project resolves that asset and keeps working.

The `netstandard2.1` assets differ from the `net10.0` and `net11.0` assets in two ways:

* `Hyperbee.Templating` loads compiled token expressions with `Assembly.Load` instead of a
  collectible `AssemblyLoadContext`, which `netstandard2.1` does not include.
* `Hyperbee.Templating.Provider.XS` runs on the `netstandard2.1` asset of `Hyperbee.XS`,
  which leaves out the `package` directive. Every other XS extension is available.

Building this repository requires the .NET 11 SDK; the older targeting packs come from
NuGet, so one SDK covers every target.

## Credits

Special thanks to:

- [Starlight](https://starlight.astro.build/) for the documentation theme.

## Contributing

We welcome contributions! Please see our [Contributing Guide](https://github.com/Stillpoint-Software/.github/blob/main/.github/CONTRIBUTING.md) for more details.

## Status

| Branch     | Action                                                                                                                                                                                                                      |
|------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `main`     | [![Build status](https://github.com/Stillpoint-Software/Hyperbee.Templating/actions/workflows/manage_package.yml/badge.svg?event=release)](https://github.com/Stillpoint-Software/Hyperbee.Templating/actions/workflows/manage_package.yml)                 |
