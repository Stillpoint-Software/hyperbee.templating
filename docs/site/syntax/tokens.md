---
layout: default
title: Tokens
description: "Which variable values count as true or false in Hyperbee.Templating conditions, and how to change the delimiters around tokens."
parent: Reference
nav_order: 3
---

# Tokens

This page covers which values count as true, and how to change the delimiters around a token. For the tokens themselves, see [Syntax](overview.html).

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
| SingleBrace | `{` and `}`    | `{identifier}` |
| DoubleBrace | `{{` and `}}`  | `{{identifier}}` |
| PoundBrace  | `#{` and `}`   | `#{identifier}` |
| DollarBrace | `${` and `}`   | `${identifier}` |

Choose a style whose opening delimiter doesn't appear in the text around your tokens. For example, use `#{ }` in a file that already contains `{{ }}`.

Tokens inside variable values use the same style as the template.

To write a delimiter as text inside a variable's value, put a backslash before it. The backslash is written too, so changing the style is usually better.
