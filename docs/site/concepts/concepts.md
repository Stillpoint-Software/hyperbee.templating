---
layout: default
title: Concepts
description: "How Hyperbee.Templating works: a template, variables that can be layered in scopes, C# expressions, and a handler that sees every token."
has_children: true
nav_order: 2
---

# Concepts

A template is text with tokens. When you render it, each token is resolved and the result is written.

```text
            variables        methods         token handler
          (with scopes)    (your code)      (your last word)
                │               │                  │
template ──► find token ──► get its value ──► write the value ──► output
                ▲               │
                └───────────────┘
             a value can contain more tokens
```

There are four ideas to know:

- [Variables](variables.html) are named text values. A value can use other variables.
- [Scopes and overrides](scopes.html) layer variables, so the same template gives the right result for each environment, role or machine.
- [Expressions](expressions.html) are C# lambdas that calculate, choose and format.
- [Trust and security](trust.html) explains who may write templates and values, and how to escape output.
