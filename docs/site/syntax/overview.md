---
layout: default
title: Overview
description: "A short reference to every token and statement in Hyperbee.Templating: variables, expressions, if, while, each, and inline values."
parent: Syntax
nav_order: 1
---

# Templating Syntax Overview

Templating provides a variety of token syntaxes for different use cases. The templating syntax supports
value and expression token replacement, conditional flow, iterators, in-line declarations, and method invocation.

## Variable and Expression Tokens

Tokens are substituted with their corresponding values directly within templates. Templating supports:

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
- **identifier**: A token variable.
- **`identifier<int>`**: A pseudo generic property that gets the value as `int`.

### Token Nesting
The value of a variable can contain other tokens. If `fullname` is `{{ first }} {{ last }}`, then `{{ fullname }}` is replaced
with the values of `first` and `last`. A token can't be written directly inside a variable token.

## Conditional Flow

Conditional flow allows for dynamic content rendering based on evaluated conditions. Conditions can 
be either a `Variable Token` or an `Expression Token`. The condition is evaluated to determine whether 
the content inside a conditional block should be rendered.

**Condition**: `(Variable Token | Expression Token)` is evaluated as truthy or falsy.

### If Statement

`{{ if condition }} ... {{ /if }}`

Use `!` to reverse a variable condition: `{{ if !condition }}`.

### If-Else Statement

`{{ if condition }} ... {{ else }} ... {{ /if }}`

### While Statement

The `while` statement repeats a template block while a condition is true.

`{{ while condition }} ... {{ /while }}`

### Each Statement

The `each` statement repeats a template block for each item that an expression returns.

`{{ each item:x => expression }} {{ item }} {{ /each }}`

- **item**: The name of the variable that holds the current item.
- **expression**: An expression that returns a collection of strings. It must return at least one item.

## Inline Declarations

You can declare variable tokens inline within the template.

### Syntax

`{{ identifier: "value" }}`

- **identifier**: The name of the token variable defined.
- **value**: The value to assign.

The value can also be an expression: `{{ identifier:{{ x => x.other.ToUpper() }} }}`
