---
layout: default
title: Syntax
description: "Every Hyperbee.Templating token and statement on one page: variables, expressions, if, while, each, inline values and methods."
parent: Reference
nav_order: 1
---

# Syntax

| Write | To |
|-------|----|
| `{{name}}` | Write the value of a variable. |
| `{{x => x.name.ToUpper()}}` | Write the result of an expression. |
| `{{if name}} ... {{/if}}` | Write a block when a variable is [true](tokens.html#truthy-tokens). |
| `{{if !name}} ... {{/if}}` | Write a block when it is false. |
| `{{if x => x.count<int> > 1}} ... {{else}} ... {{/if}}` | Choose between two blocks with an expression. |
| `{{each item:x => x.list.Split( ',' )}} {{item}} {{/each}}` | Write a block for each item. |
| `{{while x => x.i<int> < 3}} ... {{/while}}` | Repeat a block while a condition is true. |
| `{{name:"value"}}` | Set a variable. |
| `{{name:{{x => x.other.ToUpper()}}}}` | Set a variable to the result of an expression. |
| `{{x => x.Method( x.name )}}` | Call [your own method](methods.html). |

The delimiters `{{` and `}}` can be [changed](tokens.html#token-delimiters). Spaces just inside them are ignored. Keywords are not case-sensitive.

## Variable token

`{{ name }}` is replaced with the value of the variable. The value can contain tokens, which are resolved too. See [Variables](../concepts/variables.html).

## Expression token

`{{ x => expression }}` is a lambda in C# syntax. Its parameter holds the variables and methods, and can have any name. See [Expressions](../concepts/expressions.html).

## If

`{{ if condition }} ... {{ else }} ... {{ /if }}`

The condition is a variable or an expression. `{{else}}` is optional. Put `!` before a variable to reverse it. Inside an expression, `!` works as it does in C#.

For a choice between more than two blocks, put another `if` inside the `else`. Nothing inside a block that isn't written is evaluated.

## Each

`{{ each item:x => expression }} ... {{ /each }}`

The expression returns a collection of strings. The block is written once for each one, and the variable, here `item`, holds it. An empty collection writes nothing.

The collection is read once, before the first item, so a block can change the variables it came from. After the loop, the variable has no value.

## While

`{{ while condition }} ... {{ /while }}`

The condition is checked before each repetition. The block has to change something that the condition reads, usually with an inline value.

## Inline values

`{{ name:"value" }}` and `{{ name:{{ x => expression }} }}` set a variable and write nothing.

## Nesting

`if`, `each` and `while` can be nested in each other to any depth, and each must be closed. A template that leaves one open throws a `TemplateException`.

Start and end a loop in the same text: a variable's value can contain an `if`, but not an `each` or a `while`.
