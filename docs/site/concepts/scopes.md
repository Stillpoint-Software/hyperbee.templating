---
layout: default
title: Scopes
description: "Layer template variables in .NET: write defaults once, override them per environment, role or machine, and see which layer a value came from."
parent: How it works
nav_order: 2
---

# Scopes

One value has to be different in production, or for one customer. Copying all the settings works, until the copies drift apart.

A scope is a layer of variables on top of the others. It holds only what is different, and the highest layer that has a value wins.

```csharp
using Hyperbee.Collections;

var variables = new LinkedDictionary<string, string>();

variables.Push( "defaults", new Dictionary<string, string>
{
    ["env"] = "dev",
    ["host"] = "localhost",
    ["port"] = "5432",
    ["database"] = "{{host}}:{{port}}/orders_{{env}}"
} );

var options = new TemplateOptions( variables );

Console.WriteLine( Template.Render( "{{database}}", options ) );

variables.Push( "production", new Dictionary<string, string>
{
    ["env"] = "prod",
    ["host"] = "db.internal"
} );

Console.WriteLine( Template.Render( "{{database}}", options ) );

variables.Push( "web2", new Dictionary<string, string> { ["port"] = "6000" } );

Console.WriteLine( Template.Render( "{{database}}", options ) );
```

```text
localhost:5432/orders_dev
db.internal:5432/orders_prod
db.internal:6000/orders_prod
```

Look at what is missing. Neither `production` nor `web2` mentions `database`, and both change it. Values are [worked out late](variables.html#values-are-worked-out-late), so a definition at the bottom uses the overrides at the top.

The layers come from `LinkedDictionary`, in the [Hyperbee.Collections](https://stillpoint-software.github.io/hyperbee.collections/) package:

```bash
dotnet add package Hyperbee.Collections
```

`Push` the general layers first and the specific ones last. `Pop` takes the top one off, ready for the next machine.

## "Where did that value come from?"

Somebody will ask, probably during an incident. Layers have names, so you can answer:

```csharp
using Hyperbee.Collections;

var variables = new LinkedDictionary<string, string>();

variables.Push( "defaults", new Dictionary<string, string>
{
    ["host"] = "localhost",
    ["port"] = "5432"
} );

variables.Push( "production", new Dictionary<string, string>
{
    ["host"] = "db.internal"
} );

foreach ( var name in new[] { "host", "port" } )
{
    var layer = variables.Nodes()
        .First( node => node.Dictionary.ContainsKey( name ) );
    Console.WriteLine( $"{name} = {variables[name]}, from {layer.Name}" );
}
```

```text
host = db.internal, from production
port = 5432, from defaults
```

Print this next to each deployment, and the question answers itself.

## Pick the layers for a target

You choose which layers apply and in what order. A common order is defaults, environment, role, machine. This function skips the ones that don't exist:

```csharp
using Hyperbee.Collections;

var layers = new Dictionary<string, Dictionary<string, string>>
{
    ["defaults"] = new() { ["log"] = "info", ["replicas"] = "1" },
    ["production"] = new() { ["log"] = "warning", ["replicas"] = "4" },
    ["worker"] = new() { ["replicas"] = "8" }
};

Console.WriteLine( Describe( "staging", "web" ) );
Console.WriteLine( Describe( "production", "web" ) );
Console.WriteLine( Describe( "production", "worker" ) );

string Describe( string environment, string role )
{
    var variables = new LinkedDictionary<string, string>();

    foreach ( var name in new[] { "defaults", environment, role } )
    {
        if ( layers.TryGetValue( name, out var layer ) )
            variables.Push( name, layer );
    }

    return Template.Render( "{{replicas}} replicas, log {{log}}",
        new TemplateOptions( variables ) );
}
```

```text
1 replicas, log info
4 replicas, log warning
8 replicas, log warning
```

Production workers take `replicas` from their role and `log` from their environment. Nobody had to write down that combination.

## Throw changes away

A template can [set values](variables.html#set-a-value-inside-a-template), and an `each` loop sets its variable. Both write to the top layer. Push an empty layer first and pop it afterwards, and your own layers stay clean:

```csharp
using Hyperbee.Collections;

var variables = new LinkedDictionary<string, string>();
variables.Push( "defaults", new Dictionary<string, string> { ["color"] = "blue" } );

variables.Push( "render" );

var template = """{{color:"green"}}{{color}}""";
Console.WriteLine( Template.Render( template, new TemplateOptions( variables ) ) );

variables.Pop();

Console.WriteLine( variables["color"] );
```

```text
green
blue
```

## Lists and names

Keep a list in one variable, such as `servers = web1,web2`. A higher layer then replaces the whole list. To loop over the variables themselves, use `variables.EnumerateItems()`. It gives each name once, with the value that applies, in no fixed order. A plain `foreach` over `variables` visits every layer, including values that have been overridden.

If the names come from people, ignore their case. With this dictionary, `Host` and `host` are the same name:

```csharp
using Hyperbee.Collections;

var variables = new LinkedDictionary<string, string>(
    StringComparer.OrdinalIgnoreCase );
```
