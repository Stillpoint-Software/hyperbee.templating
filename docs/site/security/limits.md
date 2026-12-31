---
layout: default
title: Limit what a template can do
description: "Control what .NET text templates can do: choose the types and methods they can use, turn expressions off, check every value, and limit time and memory."
parent: Security
nav_order: 1
---

# Limit what a template can do

Use these controls together. Each one covers something that the others don't.

| Control | Decides | Doesn't cover |
|---------|---------|---------------|
| [Types](#choose-which-types-are-allowed) | Which .NET types an expression can use | Time and memory, and reading your variables |
| [Methods](#choose-which-methods-are-visible) | Which of your methods a template can call | .NET types, such as `Environment` |
| [No expressions](#turn-expressions-off) | That no code runs | Endless loops, and reading your variables |
| [Token handler](#check-every-value) | Which values are written | Values that an expression reads |
| [A separate process](#limit-time-and-memory) | How much time and memory a render gets | Nothing else on this list |

## Choose which types are allowed

`RestrictExpressions` takes a list of types. Expressions can use those, and the basics. Anything else stops the render:

```csharp
var options = new TemplateOptions()
    .AddVariable( "cores", "24" )
    .RestrictExpressions( typeof( Math ) );

Console.WriteLine( Template.Render( "workers = {{x => Math.Min( x.cores<int> * 2, 32 )}}", options ) );

try
{
    Template.Render( "{{x => Environment.MachineName}}", options );
}
catch ( TemplateException ex )
{
    Console.WriteLine( ex.InnerException.Message );
}
```

```text
workers = 32
The expression uses System.Environment.get_MachineName, but System.Environment is not an allowed type.
```

The check looks at the compiled expression, not at its text. Writing the call another way doesn't hide it. It works with C# expressions and with [XS](../syntax/configuration.html#xs-expressions).

| | Types |
|---|-------|
| **Always allowed** | Text, numbers, `bool` and the other C# keyword types, enums, your variables, and your registered methods. |
| **Allowed when you say so** | Everything else, including your own classes. |
| **Never allowed** | Reflection, `dynamic`, `Activator`, native calls, and this library. They could reach other types without being checked. |

Call `RestrictExpressions()` with no types to allow only the basics. That still covers comparisons, arithmetic, string methods and `switch`.

For LINQ, add `typeof( Enumerable )`. For dates, add `typeof( DateTime )`. Think about each type before you add it, because an expression can use **all** of its public members. To offer one operation instead of a whole type, register a method.

### Decide with a function

When a list gets too long, pass a function. It gets a type, and returns whether expressions can use it:

```csharp
Func<Type, bool> isAllowed = type =>
    type == typeof( Math ) || type.Namespace == "System.Text.RegularExpressions";

var options = new TemplateOptions()
    .AddVariable( "file", "report-2026.pdf" )
    .RestrictExpressions( isAllowed );

var template = """Year: {{x => Regex.Match( x.file, "[0-9]+" ).Value}}""";

Console.WriteLine( Template.Render( template, options ) );
```

```text
Year: 2026
```

- **Name what you allow.** A function that returns `true` for all of `System` also allows `Environment`.
- **Keep one function, and use it for every render.** The library asks it once for each type and remembers the answer. A new function for each render means that expressions are compiled again each time.
- **Write your own types with their full names**, such as `MyApp.Pricing.Money`. With a list of types, the short name works in C# expressions too.

### When an expression is refused

The render stops with a `TemplateException`, even with `SetIgnoreMissingTokens( true )`. The [token handler](../syntax/token-handler.html) isn't asked. An expression that doesn't compile stops the render too, because a type that the compiler can't see looks the same as a typing mistake.

Allowed types limit what an expression can call, not how long it runs. For templates from people you don't know, also [limit time and memory](#limit-time-and-memory).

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

This keeps honest templates tidy. By itself, it doesn't stop a template from going around your methods and using .NET directly. For that, [choose which types are allowed](#choose-which-types-are-allowed) as well.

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

The library limits how deep values can be nested, to 20 levels by default. It has no limit on time or on the size of the output. A `while` loop can run forever, even with expressions restricted or turned off.

If you render templates from people you don't know, do it in a separate process that you can stop. Give that process a time limit, a memory limit, and an account that can't reach anything important.
