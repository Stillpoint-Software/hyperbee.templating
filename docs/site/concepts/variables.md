---
layout: default
title: Variables
description: "Define template variables, build values from other variables, set values inside a template, and use dotted names in Hyperbee.Templating."
parent: Concepts
nav_order: 1
---

# Variables

A variable is a name and a text value. Names are not case-sensitive.

## Supply variables

Add them one at a time, from a dictionary, or from the properties of an object:

```csharp
var options = new TemplateOptions()
    .AddVariable( "region", "west" )
    .AddVariables( new Dictionary<string, string> { ["tier"] = "gold" } )
    .AddVariables( new { Service = "orders", Replicas = 3 } );

var result = Template.Render( "{{service}} in {{region}}: {{replicas}} replicas, {{tier}}", options );

Console.WriteLine( result );
```

```text
orders in west: 3 replicas, gold
```

An object adds its public properties and fields that are strings, numbers, characters or booleans. Convert other types, such as `decimal` and `DateTime`, to text yourself.

You can also pass your own `IDictionary<string, string>` to `new TemplateOptions( variables )`. The template then reads that dictionary directly, which is how [scopes](scopes.html) work. Give it `StringComparer.OrdinalIgnoreCase` to keep names case-insensitive.

## Build values from other values

A value can contain tokens, including conditions and expressions. They are resolved when the value is used, not when it is added, so the order does not matter.

```csharp
var options = new TemplateOptions()
    .AddVariable( "url", "{{scheme}}://{{host}}{{if port}}:{{port}}{{/if}}/{{x => x.service.ToLower()}}" )
    .AddVariable( "scheme", "https" )
    .AddVariable( "host", "api.internal" )
    .AddVariable( "port", "8443" )
    .AddVariable( "service", "Orders" );

Console.WriteLine( Template.Render( "{{url}}", options ) );
```

```text
https://api.internal:8443/orders
```

`Template.Resolve` gives you one resolved value without a template:

```csharp
var options = new TemplateOptions()
    .AddVariable( "folder", "/srv/{{service}}" )
    .AddVariable( "service", "orders" );

Console.WriteLine( Template.Resolve( "folder", options ) );
```

```text
/srv/orders
```

Values can be nested 20 levels deep. A value that refers to itself reaches that limit and throws a `TemplateException`, so a loop between variables is found and not followed forever. Change the limit with `SetMaxTokenDepth`.

An expression sees the text of a variable as it was added. `x.url` in the first example is the text with its tokens, not the finished address.

## Set a value inside a template

```csharp
var template =
    """
    {{version:"2.4.1"}}{{image:{{x => $"registry.internal/orders:{x.version}"}}}}image: {{image}}
    previous tag: {{version}}
    """;

Console.WriteLine( Template.Render( template, new TemplateOptions() ) );
```

```text
image: registry.internal/orders:2.4.1
previous tag: 2.4.1
```

The value is written to the variables you passed in, so it is still there after the render. Push a [scope](scopes.html#keep-a-render-from-changing-your-variables) first when you want to throw it away.

## Names

A name starts with a letter and contains letters, digits and underscores. It can end with an index, such as `server[0]`.

To use other names, such as `Database.Host`, supply your own rule. In an expression, read such a name with an indexer:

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

A name cannot contain a colon, because `{{name:value}}` sets a value.
