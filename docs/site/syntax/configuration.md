---
layout: default
title: Configuration
description: "Set variables, methods, token styles, missing token handling, and the expression provider with TemplateOptions in Hyperbee.Templating."
parent: Syntax
nav_order: 2
---

# Templating Configuration

## Configuration Syntax

Templates are configured with a `TemplateOptions` object, which you pass to `Template.Render`.
This section lists the methods of `TemplateOptions`.

### Configuration Methods Table

| Method | Description |
|--------|-------------|
| `AddVariable(string key, string value)` | Adds a single variable, or replaces it. |
| `AddVariables(IEnumerable<KeyValuePair<string, string>> variables)` | Adds the variables from a dictionary. |
| `AddVariables(object variableObject)` | Adds a variable for each public property or field that is a string or a primitive type. |
| `AddMethod(string name)` | Starts a method. Follow it with `.Expression<TInput, TOutput>( ... )`. |
| `SetTokenStyle(TokenStyle tokenStyle)` | Sets the [token style](tokens.html#token-delimiters). |
| `SetValidator(KeyValidator validator)` | Sets a function that decides which token names are valid. |
| `SetMaxTokenDepth(int maxTokenDepth)` | Sets how deep token values can be nested. The default is 20. |
| `SetIgnoreMissingTokens(bool ignoreMissingTokens)` | Leaves missing tokens out of the output, instead of writing an error. |
| `SetTokenHandler(Action<TemplateParser, TemplateEventArgs> tokenHandler)` | Sets a function that can change the value or action of each token. |
| `SetTokenExpressionProvider(ITokenExpressionProvider expressionProvider)` | Sets the provider that compiles expressions. |
| `SetSubstituteEnvironmentVariables(bool substituteEnvironmentVariables)` | Looks up missing variables in the environment. See the note below. |

By default, a token name starts with a letter and contains only letters, digits, and underscores. It can end with an index, such as `people[0]`.

**Note:** `SetSubstituteEnvironmentVariables` passes the value to the token handler, but still treats the token as missing. To use the
value, set the action to `Replace` in a token handler:

```csharp
Environment.SetEnvironmentVariable( "REGION", "west" );

var options = new TemplateOptions()
    .SetSubstituteEnvironmentVariables( true )
    .SetTokenHandler( ( _, args ) =>
    {
        if ( args.UnknownToken && args.Value != null )
            args.Action = TokenAction.Replace;
    } );

var result = Template.Render( "region: {{REGION}}", options );

Console.WriteLine( result ); // Output: region: west
```

## Configuration

You can set the options inline or build them with the methods above.

### Simple Configuration

If you are performing simple variable substitution you can set `Variables` inline.

```csharp
const string template = "hello {{who}}.";

var result = Template.Render(template, new()
{
    Variables =
    {
        ["who"] = "you"
    }
});

Console.WriteLine(result); // Output: hello you.
```

### Configuration Object

You can perform more complex configuration by creating an instance of `TemplateOptions` first.
This approach is particularly useful when you need to add methods or configure advanced settings.

#### Example: Adding Variables and Methods

```csharp
var options = new TemplateOptions()
    .AddVariables( 
        new Dictionary<string, string>
        {
            ["greeting"] = "Hello",
            ["name"] = "John"
        } 
    )
    .AddMethod("Shout").Expression<string, string>(input => input.ToUpper() + "!");

const string template = "{{greeting}} {{x => x.Shout(x.name)}}";

var result = Template.Render(template, options);
Console.WriteLine(result); // Output: Hello JOHN!
```

#### Example: Adding Variables from an Object

```csharp
var options = new TemplateOptions()
    .AddVariables(
        new
        {
            greeting = "Hello",
            name = "John",
            location = "world",
            timeOfDay = "morning"
        }
    );

const string template = "{{greeting}} {{name}}, good {{timeOfDay}} from {{location}}!";

var result = Template.Render(template, options);
Console.WriteLine(result); // Output: Hello John, good morning from world!
```

#### Example: Adding Methods with Multiple Parameters

```csharp
var options = new TemplateOptions()
    .AddMethod("Join").Expression<string, string, string>((first, second) => $"{first} and {second}");

const string template = """{{x => x.Join("Alice", "Bob")}}""";

var result = Template.Render(template, options);
Console.WriteLine(result); // Output: Alice and Bob
```

### Missing tokens

A token without a value is written as an error, so that you can see it in the output:

```csharp
var result = Template.Render("hello {{name}}.", new TemplateOptions());

Console.WriteLine(result); // Output: hello {{Error (1):name}}.
```

Use `SetIgnoreMissingTokens( true )` to leave it out, or supply a value with a token handler:

```csharp
var options = new TemplateOptions()
    .SetTokenHandler((_, args) =>
    {
        if (!args.UnknownToken)
            return;

        args.Value = $"[{args.Name}]";
        args.Action = TokenAction.Replace;
    });

var result = Template.Render("hello {{name}}.", options);

Console.WriteLine(result); // Output: hello [name].
```

### XS expressions

Expressions are compiled as C# by default. To write them in [XS](https://stillpoint-software.github.io/hyperbee.xs/) instead, install `Hyperbee.Templating.Provider.XS`
and set its provider. XS compiles expressions without Roslyn.

```csharp
using Hyperbee.Templating.Provider.XS.Compiler;

var options = new TemplateOptions()
    .AddVariable("name", "me")
    .SetTokenExpressionProvider(new XsTokenExpressionProvider());

var result = Template.Render("hello {{x => x.name.ToUpper()}}.", options);

Console.WriteLine(result); // Output: hello ME.
```
