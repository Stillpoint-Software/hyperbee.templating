---
layout: default
title: Tokens
description: "Variable and expression tokens in Hyperbee.Templating, which values count as true or false, and how to change the token delimiters."
parent: Syntax
nav_order: 3
---

# Templating Tokens

## Tokens

Templating supports two kinds of tokens:

- **Variable Tokens**: These are simple variables that are replaced with their corresponding values. In a condition, they are tested as [truthy or falsy](tokens.html#truthy-tokens).
- **Expression Tokens**: These are more expressive, and can include operations, method calls, and transformations.

### Variable Token

Variable tokens are simple identifiers that are replaced with their corresponding values.

`{{ identifier }}`

- **identifier**: A simple token variable.

### Expression Token

Expression tokens are C# lambdas that are compiled when the template is rendered. They can perform operations or transformations on data.
They are passed a token context that provides invokable methods, and readonly token variables.

`{{ x => x.identifier<int> + 1 }}`

- **x**: The token context.
- **identifier**: A token variable. Variables are strings, so `x.identifier + 1` joins text.
- **`identifier<int>`**: Gets the value as `int`.

```csharp
const string template =
    """
    hello {{x => {
        return x.choice switch
        {
            "1" => "me",
            "2" => "you",
            _ => "default"
        };
    } }}.
    """;

var result = Template.Render(template, new()
{
    Variables =
    {
        ["choice"] = "2"
    }
});

Console.WriteLine(result); // Output: hello you.
```

## Truthy Tokens

When a variable token is used as a condition, its value counts as `true` or `false` according to the following rules. 

- **Falsy Values**: The following values are considered falsy:
   - If the identifier does not exist
   - `null`
   - An empty string, or only white space
   - The strings `"False"`, `"No"`, `"Off"`, and `"0"` (case-insensitive)

- **Truthy Values**: Any value that is not falsy is considered truthy. This includes non-empty strings 
  and any string that does not match the falsy values listed above.

## Token Delimiters

By default, tokens are enclosed in double curly braces (`{{` and `}}`). The delimiters can be customized
by setting `TokenStyle` on `TemplateOptions`:

```csharp
var options = new TemplateOptions()
    .AddVariable( "name", "me" )
    .SetTokenStyle( TokenStyle.DollarBrace );

var result = Template.Render( "hello ${name}.", options );

Console.WriteLine( result ); // Output: hello me.
```

The available token styles are:

| Token Style | Description    | Usage            |
| ----------- | -------------- | ---------------- |
| SingleBrace | `{` and `}`    | `{identifier}`
| DoubleBrace | `{{` and `}}`  | `{{identifier}}`
| PoundBrace  | `#{` and `}`   | `#{identifier}`
| DollarBrace | `${` and `}`   | `${identifier}`
