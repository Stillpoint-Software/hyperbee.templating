# Hyperbee.Templating

**Smart Text Templates for .NET**

`Hyperbee.Templating` is a fast text templating engine. Templates can use variables, rich expressions, conditions, loops, and your own methods. Use it to write emails, source code, scripts, SQL, reports and configuration files.

```
dotnet add package Hyperbee.Templating
```

A value can be a template too. Here `greeting` and `line` hold their own tokens, and the template loops, decides, calculates and calls your code:

```csharp
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;

var catalog = new Dictionary<string, (string Title, int Price)>
{
    ["tent"] = ("Two-person tent", 89),
    ["lamp"] = ("Camp lamp", 24),
    ["mug"] = ("Enamel mug", 12)
};

var template =
    """
    {{greeting}}

    {{each id:x => x.cart.Split( ',' )}}{{line}}
    {{/each}}
    {{if x => x.total<int> >= 50}}Shipping is on us.{{else}}Add ${{x => 50 - x.total<int>}} more and shipping is free.{{/if}}
    """;

Console.WriteLine( Email( "Ada", "yes", "tent,lamp" ) );
Console.WriteLine( "---" );
Console.WriteLine( Email( "Sam", "no", "mug" ) );

string Email( string name, string member, string cart )
{
    var total = cart.Split( ',' ).Sum( id => catalog[id].Price );

    var options = new TemplateOptions()
        .AddVariable( "greeting", "{{if member}}Welcome back, {{name}}!{{else}}Hi {{name}}, good to meet you.{{/if}}" )
        .AddVariable( "line", "  * {{x => x.Title( x.id )}}, ${{x => x.Price( x.id )}}" )
        .AddVariable( "name", name )
        .AddVariable( "member", member )
        .AddVariable( "cart", cart )
        .AddVariable( "total", total.ToString() )
        .AddMethod( "Title" ).Expression<string, string>( id => catalog[id].Title )
        .AddMethod( "Price" ).Expression<string, int>( id => catalog[id].Price );

    return Template.Render( template, options );
}
```

```text
Welcome back, Ada!

  * Two-person tent, $89
  * Camp lamp, $24

Shipping is on us.
---
Hi Sam, good to meet you.

  * Enamel mug, $12

Add $38 more and shipping is free.
```

Targets `net11.0`, `net10.0`, and `netstandard2.1`. MIT licensed. [Read the documentation](https://stillpoint-software.github.io/hyperbee.templating/).

## What it does well

- **[Fast, at any size](https://stillpoint-software.github.io/hyperbee.templating/concepts/performance.html).** A short message renders in about 3 microseconds. Files and streams are read and written a piece at a time.
- **[Rich expressions](https://stillpoint-software.github.io/hyperbee.templating/concepts/expressions.html).** Calculate, choose, search lists and format values, with typed variables.
- **[Your own methods](https://stillpoint-software.github.io/hyperbee.templating/guides/dependency-injection.html).** Templates can call your services, and you decide which ones.
- **[Layered variables](https://stillpoint-software.github.io/hyperbee.templating/concepts/scopes.html).** Values can build on each other, and you can override them for one environment, customer or machine.
- **[A say in every value](https://stillpoint-software.github.io/hyperbee.templating/syntax/token-handler.html).** Fetch secrets, stop on missing values, or mask output.
- **[Delimiters that fit the file](https://stillpoint-software.github.io/hyperbee.templating/syntax/tokens.html#token-delimiters).** Choose `{{ }}`, `${ }`, `#{ }` or `{ }`.

By default, an expression can do anything your application can, and values are written without encoding. [Security](https://stillpoint-software.github.io/hyperbee.templating/security/security.html) shows how to limit templates, handle text from other people, and escape output.

## Guides

- [Emails and messages](https://stillpoint-software.github.io/hyperbee.templating/guides/messages.html)
- [Generate scripts and code](https://stillpoint-software.github.io/hyperbee.templating/guides/generate-files.html)
- [SQL from embedded resources](https://stillpoint-software.github.io/hyperbee.templating/guides/sql.html)
- [Configuration for each environment](https://stillpoint-software.github.io/hyperbee.templating/guides/environments.html), and [how it differs from appsettings.json](https://stillpoint-software.github.io/hyperbee.templating/concepts/configuration.html)
- [Deploy to many machines](https://stillpoint-software.github.io/hyperbee.templating/guides/many-machines.html)
- [Secrets](https://stillpoint-software.github.io/hyperbee.templating/guides/secrets.html) and [missing values](https://stillpoint-software.github.io/hyperbee.templating/guides/missing-values.html)
- [Use your services](https://stillpoint-software.github.io/hyperbee.templating/guides/dependency-injection.html), with dependency injection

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

### Layered Variables

A value is resolved when it is used, so an override in a higher layer reaches the values below it. `LinkedDictionary` is in the `Hyperbee.Collections` package.

```csharp
using Hyperbee.Collections;

var variables = new LinkedDictionary<string, string>();

variables.Push("defaults", new Dictionary<string, string>
{
    ["host"] = "localhost",
    ["connection"] = "Server={{host}};Database=orders"
});

variables.Push("production", new Dictionary<string, string>
{
    ["host"] = "db.prod.internal"
});

var result = Template.Render("{{connection}}", new TemplateOptions(variables));

Console.WriteLine(result); // Output: Server=db.prod.internal;Database=orders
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
