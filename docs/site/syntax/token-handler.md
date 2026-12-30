---
layout: default
title: Token handler
description: "Intercept every token in Hyperbee.Templating to supply, change, hide or reject values: the event arguments, actions and order of events."
parent: Reference
nav_order: 5
---

# Token handler

The token handler is a function that runs for each token that writes a value, just before it is written. It can supply a missing value, change one, leave it out, or stop the render.

```csharp
var options = new TemplateOptions()
    .AddVariable( "name", "Ada" )
    .SetTokenHandler( ( _, args ) =>
    {
        if ( args.UnknownToken )
        {
            args.Value = $"<{args.Name}?>";
            args.Action = TokenAction.Replace;
        }
        else
        {
            args.Value = args.Value.ToUpper();
        }
    } );

Console.WriteLine( Template.Render( "{{name}} from {{city}}", options ) );
```

```text
ADA from <city?>
```

## Arguments

| Property | Meaning |
|----------|---------|
| `Name` | The variable's name. Empty for an expression. |
| `Value` | The value to write. You can change it. |
| `UnknownToken` | True when the variable doesn't exist, or the expression failed. |
| `Action` | What happens next. You can change it. |
| `Id` | The number of the token, counted as tokens are processed. |

## Actions

| `TokenAction` | Effect |
|---------------|--------|
| `Replace` | Writes `Value`. This is the default when there is a value. |
| `Ignore` | Writes nothing. The default for a missing value with `SetIgnoreMissingTokens( true )`. |
| `Error` | Writes an error in place of a missing value. The default for a missing value. |

To supply a missing value, set both `Value` and `Action`.

## When it runs

- It runs for variables and expressions that write a value, including those inside other values.
- It sees a value before the tokens inside it are resolved. The handler then runs again for each of those tokens.
- It doesn't run for conditions, loops or inline values, or for anything in a block that isn't written.
- An exception that it throws ends the render with a `TemplateException`.

## Environment variables

With `SetSubstituteEnvironmentVariables( true )`, a missing variable is looked up in the environment, and the handler decides whether to use it:

```csharp
Environment.SetEnvironmentVariable( "REGION", "west" );

var options = new TemplateOptions()
    .SetSubstituteEnvironmentVariables( true )
    .SetTokenHandler( ( _, args ) =>
    {
        if ( args.UnknownToken && args.Value != null )
            args.Action = TokenAction.Replace;
    } );

Console.WriteLine( Template.Render( "region: {{REGION}}", options ) );
```

```text
region: west
```

## See also

- [Limit what a template can do](../security/limits.html#check-every-value): what a handler can and can't protect.
- [Secrets](../guides/secrets.html): a handler that reads from a vault.
- [Missing values](../guides/missing-values.html): handlers that stop the render, or list everything that is missing.
