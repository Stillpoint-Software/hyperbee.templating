---
layout: default
title: Templates and .NET configuration
description: "How text templates differ from appsettings.json and .NET configuration, when each one fits, and how to fill a template from IConfiguration."
parent: How it works
nav_order: 5
---

# Templates and .NET configuration

.NET already has `appsettings.json`, a version for each environment, and environment variables on top. So why would you need a template?

Because they do different jobs. Configuration hands settings to a .NET application while it runs. A template produces text, and it doesn't matter who reads it.

| | .NET configuration | Templates |
|---|---|---|
| **You get** | Values, inside your running app | Finished text: a file, a string or a stream |
| **Read by** | A .NET application | Anything: nginx, a shell, a database, a person |
| **Overriding a value** | Replaces that key | Replaces it, and every value that is built from it |
| **Logic** | In your code | In the text, with conditions, loops and expressions |

If your own application needs another log level in production, `appsettings.Production.json` is the simple answer. You need a template when the result is a document, or when the reader isn't a .NET application.

## Use them together

Your application already knows its settings. Suppose it also has to write a config file for the proxy in front of it. Load the settings as you always do, and pass them to a template:

```json title="appsettings.json"
{
  "Site": { "Host": "orders.example.com", "Port": 8080 },
  "Backends": [ "web1", "web2" ]
}
```

```nginx title="proxy.template.conf"
upstream orders {
{{each host:x => x.backends.Split( ',' )}}    server {{host}}:{{Site_Port}};
{{/each}}}
server {
    server_name {{Site_Host}};
    location / { proxy_pass http://orders; }
}
```

```csharp
using Microsoft.Extensions.Configuration;

var configuration = new ConfigurationBuilder()
    .SetBasePath( Directory.GetCurrentDirectory() )
    .AddJsonFile( "appsettings.json" )
    .Build();

// configuration keys use ':', which a token name can't contain
var values = configuration.AsEnumerable()
    .ToDictionary( pair => pair.Key.Replace( ':', '_' ), pair => pair.Value );

var backends = configuration.GetSection( "Backends" ).GetChildren()
    .Select( child => child.Value );

var options = new TemplateOptions()
    .AddVariables( values )
    .AddVariable( "backends", string.Join( ',', backends ) );

Template.Render( "proxy.template.conf", "proxy.conf", options );
```

```nginx title="proxy.conf"
upstream orders {
    server web1:8080;
    server web2:8080;
}
server {
    server_name orders.example.com;
    location / { proxy_pass http://orders; }
}
```

This works with every configuration source, including environment variables and key vaults. Pass only the sections that the template needs, because an expression can read every variable it is given.

## When a template should write appsettings.json

Sometimes the file itself is the product. An installer creates settings for a customer, or a release pipeline builds the settings for a server that has no access to your key vault. Then `appsettings.json` is a text file like any other, and [a template can write it](../guides/environments.html).
