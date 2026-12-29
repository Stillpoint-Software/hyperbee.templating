---
layout: default
title: Syntax
description: "How Hyperbee.Templating templates work: variables, expressions, conditions, loops, inline definitions, and methods."
has_children: true
nav_order: 1
---

# Templating Syntax

Hyperbee Templating is a lightweight templating and variable substitution syntax engine. The library supports value replacements, 
code expressions, token nesting, in-line definitions, conditional flow, and looping. It is designed to be lightweight.
Expressions are written in C# and compiled with Roslyn.

## Features

* Variable substitution syntax engine
* Value replacements
* Expression replacements
* Token nesting
* Conditional tokens
* Conditional flow
* Iterators
* User-defined methods

## In this section

* [Overview](overview.html): Every token type and statement, in short form.
* [Configuration](configuration.html): `TemplateOptions`, token styles, missing tokens, and the XS expression provider.
* [Tokens](tokens.html): Variable and expression tokens, truthy values, and delimiters.
* [Methods](methods.html): Calling framework methods and your own methods.
* [Examples](examples.html): A working example of each feature.

## Untrusted templates

Expression tokens run C# code with the permissions of your application. Only render templates that you trust. Variable values can
contain tokens too, so don't pass untrusted text as a value either.

Values are written as they are, without HTML encoding.
