---
layout: default
title: Expressions
description: "Rich expressions in .NET text templates: calculate, choose, query lists, format values and call your own methods, with typed variables."
parent: How it works
nav_order: 3
---

# Expressions

**The question:** what if the answer has to be worked out?

Some values can't be looked up. The worker count depends on the cores. The size depends on the cores as well. The peers of a server are all the servers except itself. An expression works them out in the template, next to the text that needs them:

```ini title="cluster.template.conf"
name    = {{x => x.service.ToUpper()}}
workers = {{x => Math.Min( x.cores<int> * 2, 32 )}}
size    = {{x => x.cores<int> switch { < 4 => "S", < 16 => "M", _ => "L" } }}
peers   = {{x => string.Join( " ", x.servers.Split( ',' ).Where( s => s != x.me ) )}}
```

```csharp
var options = new TemplateOptions()
    .AddVariable( "service", "orders" )
    .AddVariable( "cores", "24" )
    .AddVariable( "me", "web2" )
    .AddVariable( "servers", "web1,web2,web3" );

Template.Render( "cluster.template.conf", "cluster.conf", options );
```

```ini title="cluster.conf"
name    = ORDERS
workers = 32
size    = L
peers   = web1 web3
```

## Read an expression

Everything before `=>` names the variables, usually `x`. Everything after it is the answer.

| Write | To get |
|-------|--------|
| `x.name` | The value, as text. |
| `x.cores<int>` | The value as a number. It also works with `bool`, `double`, `DateTime` and others. |
| `x["Database.Host"]` | A value whose name has other characters in it. |
| `x.TryGetValue( "name", out var value )` | The value, if there is one. |
| `x.Price( x.plan )` | The result of [your own method](#bring-your-own-code). |

If you know .NET, you already know the rest. Expressions use C# syntax, with LINQ, string interpolation, `switch` and regular expressions. If you want a lighter engine, you can [switch to XS](../syntax/configuration.html#xs-expressions).

## Make decisions

`if`, `each` and `while` take expressions too, so a condition can say what it means:

```csharp
var options = new TemplateOptions()
    .AddVariable( "environment", "production" )
    .AddVariable( "replicas", "3" );

var template =
    """
    {{if x => x.environment == "production" && x.replicas<int> < 2}}
    WARNING: production has no spare replica.
    {{else}}Replicas look fine.{{/if}}
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
Replicas look fine.
```

An `each` expression returns a collection of strings, so call `ToString()` on items of other types.

## Take more than one step

When one line gets hard to read, use a block:

```csharp
var options = new TemplateOptions()
    .AddVariable( "path", "/srv/orders/config/app.json" );

var template =
    """
    {{x => {
        var parts = x.path.Split( '/' );
        return $"{parts[^1]} is {parts.Length - 1} levels deep";
    } }}
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
app.json is 4 levels deep
```

Leave a space between your last `}` and the closing `}}`. Otherwise the token ends too early.

## Bring your own code

This is where a template stops being a text file and starts being part of your application. Register a method, and templates can use your price list, your naming rules or your services:

```csharp
var prices = new Dictionary<string, decimal> { ["small"] = 9.5m, ["large"] = 24m };

var options = new TemplateOptions()
    .AddVariable( "plan", "large" )
    .AddMethod( "Price" ).Expression<string, string>( plan => $"${prices[plan]:0.00}" );

var template = "The {{plan}} plan is {{x => x.Price( x.plan )}} a month.";

Console.WriteLine( Template.Render( template, options ) );
```

```text
The large plan is $24.00 a month.
```

A method is also the way to use types that expressions don't know, such as `System.Text.Json` or your own classes. See [Methods](../syntax/methods.html), and [use your services](../guides/dependency-injection.html) from a container.

## Know before you rely on it

- **The first use is slow, and the rest are fast.** An expression is compiled once, and then kept for the life of the process. The very first one also loads the compiler, so render something small at startup if that matters.
- **Put changing data in variables.** `{{x => x.count<int> + 1}}` is compiled once, whatever the count is.
- **An expression sees a value before its tokens are filled in.** If `url` is `https://{{host}}`, then `x.url` is that text.
- **`x.price<double>` uses the current culture.** Set `CultureInfo.CurrentCulture` if values with a decimal point may be read on a computer that uses commas.
- **Expressions run with your application's permissions.** [Security](../security/security.html) explains how to limit them.
