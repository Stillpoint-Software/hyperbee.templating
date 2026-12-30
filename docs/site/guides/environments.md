---
layout: default
title: Configuration for each environment
description: "Generate appsettings.json, or any config file, for dev, staging and production in .NET from one template and layered variables."
parent: Guides
nav_order: 4
---

# Configuration for each environment

Compare the config files of your development and production servers. How many lines differ on purpose, and how many because somebody forgot one? With one template, the only differences are the ones you wrote down.

This guide writes an nginx config, but the same code works for any text file. If you only need different settings inside your own .NET application, [compare templates with .NET configuration](../concepts/configuration.html) first.

It uses [scopes](../concepts/scopes.html), so it needs two packages:

```bash
dotnet add package Hyperbee.Templating
dotnet add package Hyperbee.Collections
```

## Write the template

```nginx title="orders.template.conf"
worker_processes {{x => x.cores<int> / 2}};
error_log /var/log/nginx/{{service}}.log {{if production}}warn{{else}}debug{{/if}};

server {
    server_name {{site}};
    location / { proxy_pass http://{{host}}:8080; }
}
```

## Render it for every environment

The defaults describe a developer's computer. Each environment lists only what is different:

```csharp
using Hyperbee.Collections;

var defaults = new Dictionary<string, string>
{
    ["service"] = "orders-{{env}}",
    ["site"] = "orders.{{env}}.example.com",
    ["host"] = "localhost",
    ["cores"] = "2"
};

var environments = new Dictionary<string, Dictionary<string, string>>
{
    ["dev"] = new(),
    ["staging"] = new() { ["host"] = "orders.staging.internal" },
    ["prod"] = new()
    {
        ["site"] = "orders.example.com",
        ["host"] = "orders.prod.internal",
        ["cores"] = "16",
        ["production"] = "yes"
    }
};

foreach ( var (name, values) in environments )
{
    var variables = new LinkedDictionary<string, string>();
    variables.Push( "defaults", defaults );
    variables.Push( name, values );
    variables["env"] = name;

    Template.Render( "orders.template.conf", $"orders.{name}.conf",
        new TemplateOptions( variables ) );
}
```

Production gets its own values for almost everything:

```nginx title="orders.prod.conf"
worker_processes 8;
error_log /var/log/nginx/orders-prod.log warn;

server {
    server_name orders.example.com;
    location / { proxy_pass http://orders.prod.internal:8080; }
}
```

Staging changed one line, and the names that contain the environment followed by themselves:

```nginx title="orders.staging.conf"
worker_processes 1;
error_log /var/log/nginx/orders-staging.log debug;

server {
    server_name orders.staging.example.com;
    location / { proxy_pass http://orders.staging.internal:8080; }
}
```

## Render a folder of templates

The same variables can fill in every file a service needs. Reuse the options for each one:

```text title="templates/app.env"
HOST={{host}}
```

```text title="templates/run.sh"
exec orders --server {{host}} --port {{port}}
```

```csharp
var options = new TemplateOptions()
    .AddVariable( "host", "db.prod.internal" )
    .AddVariable( "port", "5432" );

Directory.CreateDirectory( "output" );

foreach ( var file in Directory.EnumerateFiles( "templates" ) )
{
    var output = Path.Combine( "output", Path.GetFileName( file ) );
    Template.Render( file, output, options );
}
```

```text title="output/run.sh"
exec orders --server db.prod.internal --port 5432
```

## Load the values from somewhere else

A layer is a dictionary, so its values can come from a JSON file, a database or a command line. To read them from `appsettings.json` and the other sources of .NET configuration, see [Use them together](../concepts/configuration.html#use-them-together).

If you write JSON, a value may contain a quote or a backslash. [Escape it](../security/text.html#escape-for-the-format).

## Files that already use braces

Choose [delimiters](../syntax/tokens.html#token-delimiters) that the file doesn't use. A GitHub Actions workflow contains `${{ }}`, so use `#{ }` for your tokens:

```csharp
var options = new TemplateOptions()
    .AddVariable( "project", "orders" )
    .SetTokenStyle( TokenStyle.PoundBrace );

var template = "run: deploy #{project} --token ${{ secrets.DEPLOY_TOKEN }}";

Console.WriteLine( Template.Render( template, options ) );
```

```text
run: deploy orders --token ${{ secrets.DEPLOY_TOKEN }}
```
