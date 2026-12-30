---
layout: default
title: Secrets
description: "Fill passwords and API keys into .NET templates from a vault at render time, fetch only the ones used, and mask them in deployment logs."
parent: Guides
nav_order: 4
---

# Secrets

A password in a variables file ends up in the repository, in the backup, and on somebody's laptop. Keep it in your vault, and fetch it at the moment a template needs it.

## Fetch secrets as they are used

The [token handler](../syntax/token-handler.html) is called for each variable or expression that writes a value. When a name has no variable, the handler can supply one. Here, any name that starts with `secret_` comes from the vault:

```csharp
// stands in for your vault client
var vault = new Dictionary<string, string> { ["orders_db"] = "s3cr3t!", ["unused"] = "never read" };

var options = new TemplateOptions()
    .AddVariable( "connection", "User=orders;Password={{secret_orders_db}}" )
    .SetTokenHandler( ( _, args ) =>
    {
        if ( !args.UnknownToken || !args.Name.StartsWith( "secret_" ) )
            return;

        args.Value = vault[args.Name["secret_".Length..]];
        args.Action = TokenAction.Replace;
    } );

Console.WriteLine( Template.Render( "{{connection}}", options ) );
```

```text
User=orders;Password=s3cr3t!
```

- **Only the secrets a template uses are read.** `unused` is never touched.
- **A secret works anywhere a variable does**, including inside other values, as `connection` shows.
- **A secret that doesn't exist stops the render.** The lookup throws, and you get a `TemplateException`.

## Use a secret in an expression

Expressions read variables directly, without the handler. Add a method for them:

```csharp
using System.Text;

var vault = new Dictionary<string, string> { ["api_key"] = "abc123" };

var options = new TemplateOptions()
    .AddMethod( "Secret" ).Expression<string, string>( name => vault[name] )
    .AddMethod( "Base64" ).Expression<string, string>( value => Convert.ToBase64String( Encoding.UTF8.GetBytes( value ) ) );

var template = """key: {{x => x.Base64( (string) x.Secret( "api_key" ) )}}""";

Console.WriteLine( Template.Render( template, options ) );
```

```text
key: YWJjMTIz
```

An expression that throws writes an error into the output by default. [Stop on missing values](missing-values.html) to turn that into an exception.

## Keep secrets out of logs

Remember what the handler supplied, and mask it before you log the result:

```csharp
var vault = new Dictionary<string, string> { ["orders_db"] = "s3cr3t!" };
var used = new HashSet<string>();

var options = new TemplateOptions()
    .SetTokenHandler( ( _, args ) =>
    {
        if ( !args.UnknownToken || !args.Name.StartsWith( "secret_" ) )
            return;

        args.Value = vault[args.Name["secret_".Length..]];
        args.Action = TokenAction.Replace;
        used.Add( args.Value );
    } );

var config = Template.Render( "user=orders password={{secret_orders_db}}", options );

var log = used.Aggregate( config, ( text, secret ) => text.Replace( secret, "****" ) );

Console.WriteLine( log );
```

```text
user=orders password=****
```

You can also render the same template twice: once with the vault for the file, and once with a handler that always supplies `****` for the log.

## Next

- If other people write the templates, supply only [secrets that they may read](../security/security.html#best-practices).
- A password that contains `{{` would be read as a token. [Choose another token style](../security/text.html#passwords-with-braces).
