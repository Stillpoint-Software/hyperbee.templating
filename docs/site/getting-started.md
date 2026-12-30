---
layout: default
title: Getting started
description: "Install Hyperbee.Templating, render your first template in .NET from a string, a file or a stream, and see what templates can do."
nav_order: 1
---

# Getting started

Hyperbee.Templating fills in text. You write a template with tokens in it, supply variables, and get the finished text back.

## Install

```bash
dotnet add package Hyperbee.Templating
```

It runs on .NET 8 and later.

## Render a template

```csharp
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;

var options = new TemplateOptions()
    .AddVariable( "name", "Ada" )
    .AddVariable( "vip", "yes" )
    .AddVariable( "count", "2" );

var template = "Hello {{name}}. {{if vip}}Welcome back! {{/if}}You have {{x => x.count<int> + 1}} messages.";

var result = Template.Render( template, options );

Console.WriteLine( result );
```

```text
Hello Ada. Welcome back! You have 3 messages.
```

This template uses the three things you will use most:

- **A variable.** `{{name}}` is replaced with its value.
- **A condition.** The text between `{{if vip}}` and `{{/if}}` is written only when `vip` is true.
- **An expression.** `{{x => x.count<int> + 1}}` is C#. Variables are text, and `<int>` reads one as a number.

The examples on the other pages leave out the two `using` lines.

## Let variables use other variables

A value can contain tokens. They are filled in when the value is used, so you define a value once and build others from it.

```csharp
var options = new TemplateOptions()
    .AddVariable( "host", "db.internal" )
    .AddVariable( "database", "orders" )
    .AddVariable( "connection", "Server={{host}};Database={{database}}" );

Console.WriteLine( Template.Render( "{{connection}}", options ) );
```

```text
Server=db.internal;Database=orders
```

This is what makes [scopes](concepts/scopes.html) useful: change `host` for one environment, and every value built from it follows.

## Render files and streams

`Template.Render` reads from a string, a file, or a `TextReader`. It writes to a string, a file, or a `TextWriter`.

```text title="welcome.template.txt"
Welcome to {{city}}, {{name}}.
```

```csharp
var options = new TemplateOptions()
    .AddVariable( "city", "London" )
    .AddVariable( "name", "Ada" );

Template.Render( "welcome.template.txt", "welcome.txt", options );
```

```text title="welcome.txt"
Welcome to London, Ada.
```

Files and streams are read a piece at a time, so a large template is not loaded into memory first.

## Where to go next

- [Scopes and overrides](concepts/scopes.html): one set of templates for every environment and machine.
- [Expressions](concepts/expressions.html): C# inside a template, and your own methods.
- [Guides](guides/guides.html): complete solutions for configuration, deployment, secrets, SQL and code generation.
- [Syntax](syntax/overview.html): every statement on one page.
