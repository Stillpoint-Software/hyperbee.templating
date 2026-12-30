---
layout: default
title: Getting started
description: "Install Hyperbee.Templating and write your first text template in .NET: variables, conditions, expressions, loops and your own methods."
nav_order: 1
---

# Getting started

In the next five minutes you will write an email template, let it make decisions, and call your own code from it.

## Install the package

```bash
dotnet add package Hyperbee.Templating
```

## Fill in a value

```csharp
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;

var options = new TemplateOptions()
    .AddVariable( "name", "Ada" );

Console.WriteLine( Template.Render( "Hi {{name}}!", options ) );
```

```text
Hi Ada!
```

`{{name}}` is a token. It is replaced with the variable of that name. The examples from here on leave out the two `using` lines.

## Let the template decide

Put the template in a file, where you can see its shape:

```txt title="reminder.template.txt"
Hi {{name}},

You left {{count}} {{x => x.count<int> == 1 ? "book" : "books"}} in your cart.
{{if member}}As a member, you pay no shipping.
{{/if}}
```

There are two new things in it:

- `{{if member}}` is a **condition**. The text up to `{{/if}}` is written only if `member` is true.
- `{{x => ...}}` is an **expression**. It chooses between "book" and "books". Variables are text, and `<int>` reads one as a number.

```csharp
var options = new TemplateOptions()
    .AddVariable( "name", "Ada" )
    .AddVariable( "count", "2" )
    .AddVariable( "member", "yes" );

Template.Render( "reminder.template.txt", "reminder.txt", options );
```

```txt title="reminder.txt"
Hi Ada,

You left 2 books in your cart.
As a member, you pay no shipping.

```

`Render` took two file names this time. It also accepts a `TextReader` and a `TextWriter`, and [streams large files](concepts/performance.html#large-files).

## Repeat, and ask your own code

A loop writes its text once for each item. A method lets the template look something up in your application:

```csharp
var titles = new Dictionary<string, string>
{
    ["b1"] = "The Night Train",
    ["b2"] = "Salt & Honey"
};

var options = new TemplateOptions()
    .AddVariable( "books", "b1,b2" )
    .AddMethod( "Title" ).Expression<string, string>( id => titles[id] );

var template =
    """
    In your cart:
    {{each id:x => x.books.Split( ',' )}}  * {{x => x.Title( x.id )}}
    {{/each}}
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
In your cart:
  * The Night Train
  * Salt & Honey
```

That is most of the library. You have seen variables, conditions, expressions, loops and methods.

## Where to go from here

<div class="hb-links hb-three">
<a href="guides/guides.html"><strong>Guides</strong>Copy the solution that is closest to your problem.</a>
<a href="concepts/concepts.html"><strong>How it works</strong>The ideas behind it, in a few short pages.</a>
<a href="syntax/overview.html"><strong>Syntax</strong>Every token and statement on one page.</a>
</div>
