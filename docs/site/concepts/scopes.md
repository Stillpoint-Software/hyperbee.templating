---
layout: default
title: Scopes and overrides
description: "Layer template variables in .NET: define defaults once, override them per environment, role or machine, and see which scope a value came from."
parent: Concepts
nav_order: 2
---

# Scopes and overrides

Deployment settings are mostly the same everywhere, with a few differences for each environment, role or machine. Scopes let you write down only the differences.

A scope is a layer of variables. The top layer wins, and anything it does not define comes from the layers below. Because values are resolved when they are used, a value defined at the bottom picks up overrides made at the top.

```text
top      machine       port = 6000
         production    env = prod    host = db.prod.internal
bottom   defaults      env = dev     host = localhost     port = 5432
                       connection = Server={{host}};Port={{port}};Database=orders_{{env}}
```

## Layer your variables

`LinkedDictionary` from [Hyperbee.Collections](https://stillpoint-software.github.io/hyperbee.collections/) is a dictionary made of layers. Pass one to `TemplateOptions`:

```bash
dotnet add package Hyperbee.Collections
```

```csharp
using Hyperbee.Collections;

var variables = new LinkedDictionary<string, string>( StringComparer.OrdinalIgnoreCase );

variables.Push( "defaults", new Dictionary<string, string>
{
    ["env"] = "dev",
    ["host"] = "localhost",
    ["port"] = "5432",
    ["connection"] = "Server={{host}};Port={{port}};Database=orders_{{env}}"
} );

var options = new TemplateOptions( variables );

Console.WriteLine( Template.Render( "{{connection}}", options ) );

variables.Push( "production", new Dictionary<string, string>
{
    ["env"] = "prod",
    ["host"] = "db.prod.internal"
} );

variables.Push( "machine", new Dictionary<string, string> { ["port"] = "6000" } );

Console.WriteLine( Template.Render( "{{connection}}", options ) );
```

```text
Server=localhost;Port=5432;Database=orders_dev
Server=db.prod.internal;Port=6000;Database=orders_prod
```

`connection` is written once. Neither `production` nor `machine` mentions it, and both change it.

Push the most general layer first and the most specific last. `Pop` removes the top layer, so you can reuse the layers below for the next target.

## Choose layers by name

You decide which layers apply and in what order. This function picks them from a set of named layers and skips those that don't exist:

```csharp
using Hyperbee.Collections;

var layers = new Dictionary<string, Dictionary<string, string>>
{
    ["defaults"] = new() { ["log"] = "info", ["replicas"] = "1", ["summary"] = "{{log}}, {{replicas}} replicas" },
    ["production"] = new() { ["log"] = "warning", ["replicas"] = "4" },
    ["worker"] = new() { ["replicas"] = "8" }
};

Console.WriteLine( Summary( "staging", "web" ) );
Console.WriteLine( Summary( "production", "web" ) );
Console.WriteLine( Summary( "production", "worker" ) );

string Summary( string environment, string role )
{
    var variables = new LinkedDictionary<string, string>( StringComparer.OrdinalIgnoreCase );

    foreach ( var name in new[] { "defaults", environment, role } )
    {
        if ( layers.TryGetValue( name, out var layer ) )
            variables.Push( name, layer );
    }

    return Template.Render( "{{summary}}", new TemplateOptions( variables ) );
}
```

```text
info, 1 replicas
warning, 4 replicas
warning, 8 replicas
```

## See where a value came from

Each layer has a name, so you can report which one supplied a value. This answers the usual question about a bad deployment setting.

```csharp
using Hyperbee.Collections;

var variables = new LinkedDictionary<string, string>( StringComparer.OrdinalIgnoreCase );

variables.Push( "defaults", new Dictionary<string, string> { ["host"] = "localhost", ["port"] = "5432" } );
variables.Push( "production", new Dictionary<string, string> { ["host"] = "db.prod.internal" } );

foreach ( var name in new[] { "host", "port" } )
{
    var source = variables.Nodes().First( node => node.Dictionary.ContainsKey( name ) );
    Console.WriteLine( $"{name} = {variables[name]} (from {source.Name})" );
}
```

```text
host = db.prod.internal (from production)
port = 5432 (from defaults)
```

## Keep a render from changing your variables

Values set inside a template, and the variable of an `each` loop, are written to the top layer. Push an empty layer before you render and pop it afterwards, and your own layers stay as they were:

```csharp
using Hyperbee.Collections;

var variables = new LinkedDictionary<string, string>( StringComparer.OrdinalIgnoreCase );
variables.Push( "defaults", new Dictionary<string, string> { ["color"] = "blue" } );

variables.Push( "render" );
Console.WriteLine( Template.Render( """{{color:"green"}}{{color}}""", new TemplateOptions( variables ) ) );
variables.Pop();

Console.WriteLine( variables["color"] );
```

```text
green
blue
```

## Lists

Keep a list in one variable, so that a higher layer replaces the whole list:

```csharp
using Hyperbee.Collections;

var variables = new LinkedDictionary<string, string>( StringComparer.OrdinalIgnoreCase );
variables.Push( "defaults", new Dictionary<string, string> { ["servers"] = "local" } );
variables.Push( "production", new Dictionary<string, string> { ["servers"] = "web1,web2" } );

var template = "{{each server:x => x.servers.Split( ',' )}}[{{server}}]{{/each}}";

Console.WriteLine( Template.Render( template, new TemplateOptions( variables ) ) );
```

```text
[web1][web2]
```

Avoid looping over the variables themselves, as in `x.Where( ... )`, when you use layers. That visits every layer, including values that are overridden, in no fixed order.

## Related

- [Configuration for each environment](../guides/environments.html)
- [Deploy to many machines](../guides/many-machines.html)
