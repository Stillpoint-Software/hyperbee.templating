---
layout: default
title: Missing values
description: "Find undefined variables in .NET templates: fail the render, list every missing name at once, supply defaults, or leave tokens out."
parent: Guides
nav_order: 5
---

# Missing values

The worst missing value is the one nobody notices: the deployment is green, and the service connects to nothing.

This library doesn't hide a missing variable. It writes an error where the value should be:

```csharp
Console.WriteLine( Template.Render( "server={{host}}", new TemplateOptions() ) );
```

```text
server={{Error (1):host}}
```

That is easy to see in a file, but it doesn't stop anything. The next two sections do.

The number counts the tokens that were processed, so you can tell which one it is.

## Stop at the first missing value

Throw from the token handler. The render ends with a `TemplateException`, and your exception is its `InnerException`:

```csharp
var options = new TemplateOptions()
    .SetTokenHandler( ( _, args ) =>
    {
        if ( args.UnknownToken )
            throw new InvalidOperationException( $"No value for '{args.Name}' (token {args.Id})." );
    } );

try
{
    Template.Render( "server={{host}}", options );
}
catch ( TemplateException ex )
{
    Console.WriteLine( ex.InnerException.Message );
}
```

```text
No value for 'host' (token 1).
```

The handler also sees an expression that failed, for example because it reads a missing variable. `UnknownToken` is true and `Name` is empty, because an expression has no name.

## List every missing value

Before a deployment, it helps to see all the problems at once:

```csharp
var missing = new SortedSet<string>();

var options = new TemplateOptions()
    .AddVariable( "connection", "Server={{host}};Port={{port}}" )
    .SetTokenHandler( ( _, args ) =>
    {
        if ( !args.UnknownToken )
            return;

        missing.Add( args.Name.Length > 0 ? args.Name : $"expression in token {args.Id}" );
        args.Action = TokenAction.Ignore;
    } );

Template.Render( "{{connection}} {{user}}", options );

Console.WriteLine( $"Missing: {string.Join( ", ", missing )}" );
```

```text
Missing: host, port, user
```

Run this over your templates as a check in your build, once for each environment. Variables inside a block that isn't written are not reported, because they aren't needed.

## Use a default

In an expression:

```csharp
var template = """port={{x => x.TryGetValue( "port", out var port ) ? port : "5432"}}""";

Console.WriteLine( Template.Render( template, new TemplateOptions() ) );
```

```text
port=5432
```

With layers, put the default in the lowest [scope](../concepts/scopes.html). Then no template has to mention it.

## Leave it out

`SetIgnoreMissingTokens` writes nothing for a missing value:

```csharp
var options = new TemplateOptions().SetIgnoreMissingTokens( true );

Console.WriteLine( Template.Render( "server={{host}}", options ) );
```

```text
server=
```

## In conditions and loops

| Statement | When a variable is missing |
|-----------|----------------------------|
| `{{if name}}`, `{{while name}}` | The condition is false. |
| `{{if x => ...}}`, `{{while x => ...}}`, `{{each n:x => ...}}` | An expression that reads the variable throws a `TemplateException`. |
| `{{name:{{x => ...}}}}` | The same. |

These don't call the token handler, because they don't write a value.
