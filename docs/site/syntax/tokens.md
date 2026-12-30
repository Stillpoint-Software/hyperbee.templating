---
layout: default
title: Tokens
description: "Which variable values count as true or false in Hyperbee.Templating conditions, and how to change the delimiters around tokens."
parent: Reference
nav_order: 3
---

# Tokens

This page covers which values count as true, and how to change the delimiters around a token. For the tokens themselves, see [Syntax](overview.html).

## Truthy tokens

A condition can be a variable on its own, as in `{{if vip}}`. These values count as false:

| Value | Note |
|-------|------|
| No such variable | It doesn't have to be defined. |
| Empty, or only spaces | |
| `false`, `no`, `off`, `0` | Upper or lower case. |

Everything else counts as true, including `true`, `yes`, `1` and any other text.

## Token delimiters

A token is written between `{{` and `}}`. If your text already uses those, set another style:

```csharp
var options = new TemplateOptions()
    .AddVariable( "name", "me" )
    .SetTokenStyle( TokenStyle.DollarBrace );

Console.WriteLine( Template.Render( "hello ${name}.", options ) );
```

```text
hello me.
```

| `TokenStyle` | A token looks like |
|--------------|--------------------|
| `DoubleBrace`, the default | `{{name}}` |
| `SingleBrace` | `{name}` |
| `PoundBrace` | `#{name}` |
| `DollarBrace` | `${name}` |

Choose a style whose opening delimiter doesn't appear in the text around your tokens. For example, use `#{ }` in a file that already contains `{{ }}`.

Tokens inside variable values use the same style as the template.

To write a delimiter as text inside a variable's value, put a backslash before it. The backslash is written too, so changing the style is usually better.
