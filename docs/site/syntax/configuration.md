---
layout: default
title: Options
description: "Set variables, methods, token styles, missing token handling, and the expression provider with TemplateOptions in Hyperbee.Templating."
parent: Reference
nav_order: 2
---

# Options

You pass a `TemplateOptions` object to `Template.Render`. Set its properties, or call the methods below, which can be chained.

| Method | Description |
|--------|-------------|
| `AddVariable(string key, string value)` | Adds a single variable, or replaces it. |
| `AddVariables(IEnumerable<KeyValuePair<string, string>> variables)` | Adds the variables from a dictionary or another collection. Throws if a name already exists. |
| `AddVariables(object variableObject)` | Adds a variable for each public property or field that is a string or a primitive type, such as `int` or `bool`. |
| `AddMethod(string name)` | Starts a method. Follow it with `.Expression<TInput, TOutput>( ... )`. |
| `SetTokenStyle(TokenStyle tokenStyle)` | Sets the [token style](tokens.html#token-delimiters). |
| `SetValidator(KeyValidator validator)` | Sets a function that decides which token names are valid. |
| `SetMaxTokenDepth(int maxTokenDepth)` | Sets how deep token values can be nested. The default is 20. |
| `SetIgnoreMissingTokens(bool ignoreMissingTokens)` | Leaves missing tokens out of the output, instead of writing an error. |
| `SetTokenHandler(Action<TemplateParser, TemplateEventArgs> tokenHandler)` | Sets a function that can change what each token writes. See [Token handler](token-handler.html). |
| `SetTokenExpressionProvider(ITokenExpressionProvider expressionProvider)` | Sets the engine that compiles expressions. See [XS expressions](#xs-expressions). |
| `SetSubstituteEnvironmentVariables(bool substituteEnvironmentVariables)` | Looks up missing variables in the environment, for a token handler to use. |

To use your own dictionary, such as one with [scopes](../concepts/scopes.html), pass it to the constructor: `new TemplateOptions( variables )`.

By default, a token name starts with a letter and contains only letters, digits, and underscores. It can end with an index, such as `people[0]`.

`SetSubstituteEnvironmentVariables` offers the value to the [token handler](token-handler.html#environment-variables), which decides whether to use it.

## XS expressions

Two engines can run your [expressions](../concepts/expressions.html). The default one uses C# syntax and the C# compiler. The other one is [XS](https://stillpoint-software.github.io/hyperbee.xs/), a scripting language for .NET expression trees, in the package `Hyperbee.Templating.Provider.XS`. The rest of the template stays the same. XS expressions are compiled without the C# compiler, so the first render doesn't have to wait for it to start.

```bash
dotnet add package Hyperbee.Templating.Provider.XS
```

```csharp
using Hyperbee.Templating.Provider.XS.Compiler;

var options = new TemplateOptions()
    .AddVariable("name", "me")
    .SetTokenExpressionProvider(new XsTokenExpressionProvider());

var result = Template.Render("hello {{x => x.name.ToUpper()}}.", options);

Console.WriteLine(result); // Output: hello ME.
```

Create the provider once and share it, because it keeps the expressions it has compiled. To write your own provider, for example to [decide which expressions may run](../security/limits.html), implement `ITokenExpressionProvider`.
