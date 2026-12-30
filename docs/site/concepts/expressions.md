---
layout: default
title: Expressions
description: "Use C# in text templates: typed variables, LINQ, switch, string formatting, your own methods, and how expressions are compiled and cached."
parent: Concepts
nav_order: 3
---

# Expressions

An expression is a C# lambda. If you can write it in C#, you can use it in a template, so there is no second language to learn.

```csharp
var options = new TemplateOptions()
    .AddVariable( "name", "orders" )
    .AddVariable( "cpu", "0.5" )
    .AddVariable( "replicas", "4" );

var template =
    """
    name: {{x => x.name.ToUpper()}}
    total cpu: {{x => x.cpu<double> * x.replicas<int>}}
    size: {{x => x.replicas<int> switch { < 2 => "small", < 5 => "medium", _ => "large" } }}
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
name: ORDERS
total cpu: 2
size: medium
```

## Read variables

The lambda's parameter holds the variables:

| Write | To get |
|-------|--------|
| `x.name` | The value as text. |
| `x.count<int>` | The value converted to a type, such as `int`, `double`, `bool` or `DateTime`. |
| `x["name"]` | The value of a name that is not a C# identifier, such as `x["server[0]"]`. |
| `x.ContainsKey( "name" )` | Whether the variable exists. |
| `x.TryGetValue( "name", out var value )` | The value, if it exists. |

Numbers and dates are read and written in the invariant culture, except that `x.count<double>` reads with the current culture. Set `CultureInfo.CurrentCulture` when your values contain decimal points and your program can run under another culture.

## Use expressions in statements

Conditions and loops take expressions too:

```csharp
var options = new TemplateOptions()
    .AddVariable( "environment", "production" )
    .AddVariable( "replicas", "3" )
    .AddVariable( "ports", "80,443,8080" );

var template =
    """
    {{if x => x.environment == "production" && x.replicas<int> > 1}}high availability{{else}}single node{{/if}}
    open:{{each port:x => x.ports.Split( ',' ).Where( p => p.Length < 4 )}} {{port}}{{/each}}
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
high availability
open: 80 443
```

An `each` expression returns a collection of strings. Call `ToString()` on items of other types.

## Write several statements

Use a block body when one line is not enough:

```csharp
var options = new TemplateOptions().AddVariable( "path", "/srv/orders/config/app.json" );

var template =
    """
    {{x => {
        var parts = x.path.Split( '/' );
        return $"{parts.Length - 1} levels, file {parts[^1]}";
    } }}
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
4 levels, file app.json
```

With the default delimiters, put a space between the last brace of your C# and the token's closing `}}`. The `switch` in the first example does the same.

## Add your own methods

A method makes any .NET code available to templates. Use it for formatting rules, lookups, and types that expressions can't reach by themselves.

```csharp
var prices = new Dictionary<string, decimal> { ["small"] = 9.5m, ["large"] = 24m };

var options = new TemplateOptions()
    .AddVariable( "plan", "large" )
    .AddMethod( "Price" ).Expression<string, decimal>( plan => prices[plan] );

var template = """{{x => x.plan}} costs {{x => ((decimal) x.Price( x.plan )).ToString( "0.00" )}}""";

Console.WriteLine( Template.Render( template, options ) );
```

```text
large costs 24.00
```

A method can have up to nine parameters. It returns `object`, so cast the result when you go on to use it as another type. A name you register takes the place of a dictionary method with the same name.

Expressions can use the types in `System`, `System.Collections`, `System.Collections.Generic`, `System.Globalization`, `System.Linq`, `System.Text` and `System.Text.RegularExpressions`. For anything else, such as `System.Text.Json` or your own types, add a method.

## Compilation and speed

An expression is compiled to a delegate the first time it is used. The delegate is kept for the life of the process and shared by every render, so later renders only call it.

To keep the number of compiled expressions small, put changing data in variables. `{{x => x.count<int> + 1}}` is compiled once, whatever `count` is.

The first expression in a process also loads the C# compiler. If that matters to you, render a small template at startup, or use [XS expressions](../syntax/configuration.html#xs-expressions), which don't use the C# compiler.
