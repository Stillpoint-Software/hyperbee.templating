---
layout: default
title: Configuration for each environment
description: "Generate appsettings.json, or any config file, for dev, staging and production in .NET from one template and layered variables."
parent: Guides
nav_order: 1
---

# Configuration for each environment

Compare your development and production config files. How many lines differ on purpose, and how many because somebody forgot one? With one template, the only differences are the ones you wrote down.

This guide uses [scopes](../concepts/scopes.html), so it needs two packages:

```bash
dotnet add package Hyperbee.Templating
dotnet add package Hyperbee.Collections
```

## The template

```json title="appsettings.template.json"
{
  "Environment": "{{env}}",
  "ConnectionStrings": { "Orders": "{{connection}}" },
  "Logging": { "Level": "{{if production}}Warning{{else}}Debug{{/if}}" },
  "Workers": {{x => x.cores<int> * 2}}
}
```

## Render it for every environment

```csharp
using Hyperbee.Collections;

var defaults = new Dictionary<string, string>
{
    ["host"] = "localhost",
    ["cores"] = "2",
    ["connection"] = "Server={{host}};Database=orders_{{env}}"
};

var environments = new Dictionary<string, Dictionary<string, string>>
{
    ["dev"] = new(),
    ["staging"] = new() { ["host"] = "db.staging.internal" },
    ["prod"] = new() { ["host"] = "db.prod.internal", ["cores"] = "16", ["production"] = "yes" }
};

foreach ( var (name, values) in environments )
{
    var variables = new LinkedDictionary<string, string>();
    variables.Push( "defaults", defaults );
    variables.Push( name, values );
    variables["env"] = name;

    Template.Render( "appsettings.template.json", $"appsettings.{name}.json",
        new TemplateOptions( variables ) );
}
```

Three files, and one place to change them. The production file:

```json title="appsettings.prod.json"
{
  "Environment": "prod",
  "ConnectionStrings": { "Orders": "Server=db.prod.internal;Database=orders_prod" },
  "Logging": { "Level": "Warning" },
  "Workers": 32
}
```

Development defines nothing of its own, so it is all defaults:

```json title="appsettings.dev.json"
{
  "Environment": "dev",
  "ConnectionStrings": { "Orders": "Server=localhost;Database=orders_dev" },
  "Logging": { "Level": "Debug" },
  "Workers": 4
}
```

If a value can contain a quote or a backslash, [escape it for JSON](../security/text.html#escape-for-the-format).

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
    Template.Render( file, Path.Combine( "output", Path.GetFileName( file ) ), options );
```

```text title="output/run.sh"
exec orders --server db.prod.internal --port 5432
```

## Load the values from your configuration

If the values already live in JSON files, environment variables or a key store, let `Microsoft.Extensions.Configuration` read them. It uses `:` between the parts of a key, which a token name can't contain, so replace it:

```json title="deploy.json"
{
  "Database": { "Host": "db.internal", "Port": 5432 },
  "Servers": [ "web1", "web2" ]
}
```

```csharp
using Microsoft.Extensions.Configuration;

var configuration = new ConfigurationBuilder()
    .SetBasePath( Directory.GetCurrentDirectory() )
    .AddJsonFile( "deploy.json" )
    .Build();

var options = new TemplateOptions().AddVariables(
    configuration.AsEnumerable().Select( pair => KeyValuePair.Create( pair.Key.Replace( ':', '_' ), pair.Value ) )
);

Console.WriteLine( Template.Render( "{{Database_Host}}:{{Database_Port}} {{Servers_0}} {{Servers_1}}", options ) );
```

```text
db.internal:5432 web1 web2
```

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

## Next

- [Stop when a value is missing](missing-values.html), before the file reaches a server.
- [Deploy to many machines](many-machines.html).
