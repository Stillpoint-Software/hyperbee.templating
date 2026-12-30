---
layout: default
title: Deploy to many machines
description: "Give every server its own settings from one template in .NET: layer defaults, environment, role and machine, and render once per target."
parent: Guides
nav_order: 5
---

# Deploy to many machines

Forty servers would be easy if they were all the same. But one has a different port, the workers need more threads, and every web server has to know about all the others.

A deployment tool answers one question over and over: what is this setting, **on this machine**? Here is that part of the tool, in one page of code. It layers the variables from general to specific, puts the machine's own values on top, and renders once for each target.

This guide needs `Hyperbee.Templating` and `Hyperbee.Collections`.

```ini title="service.template.conf"
# {{machine}} ({{role}}, {{env}})
listen = {{address}}:{{port}}
workers = {{x => x.cores<int> * x.workers_per_core<int>}}
{{if role_worker}}queue = {{queue}}
{{else}}peers = {{x => string.Join( " ", x.web.Split( ',' ).Where( s => s != x.machine ) )}}
{{/if}}
```

```csharp
using Hyperbee.Collections;

var layers = new Dictionary<string, Dictionary<string, string>>
{
    ["defaults"] = new()
    {
        ["port"] = "8080",
        ["workers_per_core"] = "2",
        ["address"] = "{{machine}}.{{env}}.internal",
        ["queue"] = "orders-{{env}}",
        ["web"] = "web1,web2,web3"
    },
    ["prod"] = new() { ["port"] = "443" },
    ["worker"] = new()
    {
        ["role_worker"] = "yes",
        ["workers_per_core"] = "4"
    }
};

var machines = new[]
{
    new Machine( "web1", "web", new() { ["cores"] = "8" } ),
    new Machine( "web2", "web", new() { ["cores"] = "8", ["port"] = "8443" } ),
    new Machine( "job1", "worker", new() { ["cores"] = "16" } )
};

var variables = new LinkedDictionary<string, string>();
variables.Push( "defaults", layers["defaults"] );
variables.Push( "prod", layers["prod"] );
variables["env"] = "prod";

foreach ( var machine in machines )
{
    variables.Push( machine.Role, layers.GetValueOrDefault( machine.Role ) );
    variables.Push( machine.Name, machine.Values );
    variables["machine"] = machine.Name;
    variables["role"] = machine.Role;

    Template.Render( "service.template.conf", $"{machine.Name}.conf",
        new TemplateOptions( variables ) );

    variables.Pop(); // machine
    variables.Pop(); // role
}

public record Machine( string Name, string Role, Dictionary<string, string> Values );
```

`web2` has its own port, and knows its neighbors but doesn't list itself:

```ini title="web2.conf"
# web2 (web, prod)
listen = web2.prod.internal:8443
workers = 16
peers = web1 web3
```

`job1` is a worker, so the same template gives it a queue and no peers:

```ini title="job1.conf"
# job1 (worker, prod)
listen = job1.prod.internal:443
workers = 64
queue = orders-prod
```

## How it works

The lowest layer defines the shape. `address` and `queue` are written there once, in terms of values that the layers above supply. Each machine then adds two layers and removes them again, so nothing below is copied or changed. Decisions that depend on the machine, such as which servers are its peers, are left to the template.

## Render in parallel

Give each target its own `LinkedDictionary`. The dictionaries that you push are copied, so they can be shared:

```csharp
using System.Collections.Concurrent;
using Hyperbee.Collections;

var defaults = new Dictionary<string, string>
{
    ["address"] = "{{machine}}.internal"
};
var results = new ConcurrentDictionary<string, string>();

Parallel.ForEach( new[] { "web1", "web2", "web3" }, machine =>
{
    var variables = new LinkedDictionary<string, string>();
    variables.Push( "defaults", defaults );
    variables.Push( machine );
    variables["machine"] = machine;

    results[machine] = Template.Render( "{{address}}",
        new TemplateOptions( variables ) );
} );

Console.WriteLine( string.Join( " ", results.Values.Order() ) );
```

```text
web1.internal web2.internal web3.internal
```

Before you use this for real, make sure that a [missing value stops the deployment](missing-values.html), and fetch passwords [from a vault](secrets.html).
