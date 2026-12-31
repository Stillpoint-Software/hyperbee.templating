---
layout: default
title: Options
description: "Set variables, methods, token styles, missing token handling, and the expression provider with TemplateOptions in Hyperbee.Templating."
parent: Reference
nav_order: 5
---

# Options

You pass a `TemplateOptions` object to `Template.Render`. Its methods can be chained:

```csharp
var options = new TemplateOptions()
    .AddVariable( "name", "Ada" )
    .AddMethod( "Shout" ).Expression<string, string>( text => text.ToUpper() + "!" )
    .SetIgnoreMissingTokens( true );

var template = "Hi {{x => x.Shout( x.name )}}{{missing}}";

Console.WriteLine( Template.Render( template, options ) );
```

```text
Hi ADA!
```

## Variables and methods

| Method | What it does |
|--------|--------------|
| `AddVariable( name, value )` | Adds a variable, or replaces it. |
| `AddVariables( dictionary )` | Adds every pair in a dictionary or another collection. Throws if a name already exists. |
| `AddVariables( object )` | Adds the public properties and fields that are strings or primitive types, such as `int` and `bool`. |
| `AddMethod( name )` | Starts a [method](methods.html). Follow it with `.Expression<...>( ... )`. |

To use your own dictionary, such as one with [scopes](../concepts/scopes.html), pass it to the constructor: `new TemplateOptions( variables )`.

## Behavior

| Method | What it sets | Default |
|--------|--------------|---------|
| `SetTokenStyle` | The [delimiters](tokens.html#token-delimiters) around a token. | `{{ }}` |
| `SetIgnoreMissingTokens` | Whether to leave out a [missing value](../guides/missing-values.html), instead of writing an error. | `false` |
| `SetTokenHandler` | A function that sees each value before it is written. See [Token handler](token-handler.html). | None |
| `SetSubstituteEnvironmentVariables` | Whether to look up missing names in the environment. A [token handler](token-handler.html#environment-variables) decides if the value is used. | `false` |
| `SetValidator` | Which [names](../concepts/variables.html#names) are valid. | Letters, digits and `_` |
| `SetMaxTokenDepth` | How deep values can be nested in each other. | 20 |
| `SetTokenExpressionProvider` | The engine that compiles expressions. | C# syntax |
| `RestrictExpressions` | Which [types an expression can use](../security/limits.html#choose-which-types-are-allowed): a list of types, or a function that decides. | Any type |

## XS expressions

Two engines can run your [expressions](../concepts/expressions.html). The default one uses C# syntax and the C# compiler. The other one is [XS](https://stillpoint-software.github.io/hyperbee.xs/), a scripting language for .NET expression trees, in the package `Hyperbee.Templating.Provider.XS`. The rest of the template stays the same. XS expressions are compiled without the C# compiler, so the first render doesn't have to wait for it to start.

```bash
dotnet add package Hyperbee.Templating.Provider.XS
```

```csharp
using Hyperbee.Templating.Provider.XS.Compiler;

var options = new TemplateOptions()
    .AddVariable( "name", "me" )
    .SetTokenExpressionProvider( new XsTokenExpressionProvider() );

Console.WriteLine( Template.Render( "hello {{x => x.name.ToUpper()}}.", options ) );
```

```text
hello ME.
```

Create the provider once and share it, because it keeps the expressions it has compiled. To write your own provider, for example to [turn expressions off](../security/limits.html#turn-expressions-off), implement `ITokenExpressionProvider`.

### Restricted types in XS

`RestrictExpressions` works with XS too, with two differences:

- XS finds your own types only if you add their assembly through the type resolver.
- Directive extensions, such as `package`, are refused, because they run before an expression can be checked.

A provider that you wrote yourself throws `NotSupportedException` when types are restricted, until it implements the `GetTokenExpression` overload that takes an `ExpressionAllowlist`.
