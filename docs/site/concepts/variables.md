---
layout: default
title: Variables
description: "Build template values from other values in .NET, so each fact is written once. Set values inside a template, and use dotted names."
parent: How it works
nav_order: 1
---

# Variables

**The question:** how do I stop writing the same host name in nine places?

The host name of your database is in the connection string, the health check, the backup script and the dashboard link. When it changes, you find eight of them.

So write it once, and build the rest from it:

```csharp
var options = new TemplateOptions()
    .AddVariable( "host", "db.internal" )
    .AddVariable( "connection", "Server={{host}};Database=orders" )
    .AddVariable( "health", "https://{{host}}/health" )
    .AddVariable( "backup", "dump --from {{host}} --to {{host}}.bak" );

foreach ( var name in new[] { "connection", "health", "backup" } )
    Console.WriteLine( Template.Resolve( name, options ) );
```

```text
Server=db.internal;Database=orders
https://db.internal/health
dump --from db.internal --to db.internal.bak
```

`Template.Resolve` gives you one finished value, without a template.

## Values are worked out late

The order in which you add variables does not matter. `connection` can use `host` before `host` exists, because nothing is looked up until a token is written.

A value can hold anything that a template can, including conditions and expressions. This one leaves out the port when there is none:

```csharp
var options = new TemplateOptions()
    .AddVariable( "url", "https://{{host}}{{if port}}:{{port}}{{/if}}/orders" )
    .AddVariable( "host", "api.internal" );

Console.WriteLine( Template.Render( "{{url}}", options ) );

options.AddVariable( "port", "8443" );

Console.WriteLine( Template.Render( "{{url}}", options ) );
```

```text
https://api.internal/orders
https://api.internal:8443/orders
```

What if two values refer to each other? The library stops at 20 levels and throws a `TemplateException`, so you get an error and not a program that hangs. `SetMaxTokenDepth` changes the limit.

## Where values come from

Add them one at a time, from a dictionary, or from an object:

```csharp
var options = new TemplateOptions()
    .AddVariable( "region", "west" )
    .AddVariables( new Dictionary<string, string> { ["tier"] = "gold" } )
    .AddVariables( new { Service = "orders", Replicas = 3 } );

var template = "{{service}} in {{region}}: {{replicas}} replicas, {{tier}}";

Console.WriteLine( Template.Render( template, options ) );
```

```text
orders in west: 3 replicas, gold
```

From an object, you get the public properties and fields that are strings, numbers, characters or booleans. Turn other types, such as `decimal` and `DateTime`, into text yourself.

You can also hand over a dictionary of your own with `new TemplateOptions( variables )`. The template then reads that dictionary directly, which the next page puts to use.

## Set a value inside a template

Sometimes a value only matters to one file. Define it there:

```csharp
var template =
    """
    {{version:"2.4.1"}}image = registry.internal/orders:{{version}}
    label = orders {{version}}
    """;

Console.WriteLine( Template.Render( template, new TemplateOptions() ) );
```

```text
image = registry.internal/orders:2.4.1
label = orders 2.4.1
```

The definition writes nothing itself. It does set the variable in the dictionary that you passed in, where it stays after the render. A [scope](scopes.html#throw-changes-away) can catch it.

## Names

A name starts with a letter and contains letters, digits and underscores. It can end with an index, such as `server[0]`. In your options, names are not case-sensitive. If you pass your own dictionary, it decides, so create it with `StringComparer.OrdinalIgnoreCase` to get the same behavior.

Do your settings have names like `Database.Host`? Supply your own rule, and read such a name in an expression with an indexer:

```csharp
var variables = new Dictionary<string, string>
{
    ["Database.Host"] = "db.internal",
    ["Database.Port"] = "5432"
};

var options = new TemplateOptions( variables )
    .SetValidator( name => !name.IsEmpty && char.IsLetter( name[0] ) );

var template = """{{Database.Host}}:{{x => x["Database.Port"]}}""";

Console.WriteLine( Template.Render( template, options ) );
```

```text
db.internal:5432
```

A colon can't be part of a name, because `{{name:"value"}}` sets a value.

**Next:** every fact is now in one place. [Scopes](scopes.html) let production have different facts.
