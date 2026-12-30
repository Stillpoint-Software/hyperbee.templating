---
layout: default
title: Limit what a template can do
description: "Control what .NET text templates can do: choose which methods are visible, turn expressions off, check every value, and limit time and memory."
parent: Security
nav_order: 1
---

# Limit what a template can do

Use these controls together. Each one covers something that the others don't.

| Control | Decides | Doesn't cover |
|---------|---------|---------------|
| [Methods](#choose-which-methods-are-visible) | Which of your methods a template can call | .NET types, such as `File` |
| [No expressions](#turn-expressions-off) | That no code runs | Endless loops, and reading your variables |
| [Token handler](#check-every-value) | Which values are written | Values that an expression reads |
| [A separate process](#limit-time-and-memory) | How much time and memory a render gets | Nothing else on this list |

## Choose which methods are visible

Methods belong to one `TemplateOptions`. Give different templates different options, and each sees only its own:

```csharp
var customer = new TemplateOptions()
    .AddMethod( "Price" ).Expression<string, string>( plan => "$24.00" );

var staff = new TemplateOptions()
    .AddMethod( "Price" ).Expression<string, string>( plan => "$24.00" )
    .AddMethod( "Cost" ).Expression<string, string>( plan => "$11.50" );

var template = """{{x => x.Cost( "large" )}}""";

Console.WriteLine( Template.Render( template, staff ) );
Console.WriteLine( Template.Render( template, customer ) );
```

```text
$11.50
{{Error (1):Failed to invoke method 'Cost'.}}
```

This keeps honest templates tidy. It doesn't stop a template from going around your methods and using .NET directly. For that, turn expressions off.

## Turn expressions off

The library asks an `ITokenExpressionProvider` to compile each expression. Supply one that refuses, and only variables, simple conditions and inline values are left. No code from the template runs:

```csharp
using Hyperbee.Templating.Compiler;

var options = new TemplateOptions()
    .AddVariable( "name", "Ada" )
    .AddVariable( "vip", "yes" )
    .SetTokenExpressionProvider( new NoExpressions() )
    .SetTokenHandler( ( _, args ) =>
    {
        if ( args.UnknownToken )
            throw new InvalidOperationException( $"Token {args.Id} is not allowed." );
    } );

var template = "Hello {{name}}.{{if vip}} Welcome back!{{/if}}";

Console.WriteLine( Template.Render( template, options ) );

try
{
    Template.Render( "{{x => Environment.MachineName}}", options );
}
catch ( TemplateException ex )
{
    Console.WriteLine( ex.InnerException.Message );
}

public class NoExpressions : ITokenExpressionProvider
{
    public TokenExpression GetTokenExpression( string text, MemberDictionary members )
    {
        throw new NotSupportedException( "Expressions are turned off." );
    }
}
```

```text
Hello Ada. Welcome back!
Token 1 is not allowed.
```

The handler turns a refused expression into an exception. Without it, the render goes on and the output contains an error message. `{{each}}` needs an expression, so it is refused too. Prepare lists in your own code, and pass them as a finished value.

## Check every value

The [token handler](../syntax/token-handler.html) runs just before a value is written. Here it allows a short list of names:

```csharp
var allowed = new HashSet<string> { "name", "city" };

var options = new TemplateOptions()
    .AddVariable( "name", "Ada" )
    .AddVariable( "apikey", "k-123" )
    .SetTokenHandler( ( _, args ) =>
    {
        if ( args.Name.Length > 0 && !allowed.Contains( args.Name ) )
            args.Action = TokenAction.Ignore;
    } );

Console.WriteLine( Template.Render( "{{name}} [{{apikey}}]", options ) );
Console.WriteLine( Template.Render( "{{name}} [{{x => x.apikey}}]", options ) );
```

```text
Ada []
Ada [k-123]
```

The second line shows the limit: an expression reads the variable directly, and the handler sees only a nameless result. If a template must not see a value, don't pass it.

## Limit time and memory

The library limits how deep values can be nested, to 20 levels by default. It has no limit on time or on the size of the output. A `while` loop can run forever, even with expressions turned off.

If you render templates from people you don't know, do it in a separate process that you can stop. Give that process a time limit, a memory limit, and an account that can't reach anything important.
