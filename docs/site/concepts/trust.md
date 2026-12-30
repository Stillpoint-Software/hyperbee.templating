---
layout: default
title: Trust and security
description: "Who may write Hyperbee.Templating templates and values, why expressions run as your application, and how to escape JSON, HTML and SQL output."
parent: Concepts
nav_order: 4
---

# Trust and security

Expressions are C#, and they run with the permissions of your application. That is what makes templates powerful, and it sets one rule: **treat a template like source code.** Keep templates in your repository or in another place that only trusted people can change.

## Values can contain tokens

Whatever a token writes is rendered too, so text such as `{{x => ...}}` inside a value runs. This includes the results of expressions and methods. Variables that you define are fine. Text that comes from a user, a form or another system must not reach a template.

Insert such text after rendering, or keep it out of the output altogether. For SQL, use [query parameters](../guides/sql.html).

## Escape for the format you write

Values are written exactly as they are, because the library does not know whether you are writing JSON, HTML or a shell script. Add a method for the format you need:

```csharp
using System.Net;
using System.Text.Json;

var options = new TemplateOptions()
    .AddVariable( "path", @"C:\apps\orders" )
    .AddVariable( "title", "Orders & returns" )
    .AddMethod( "Json" ).Expression<string, string>( value => JsonEncodedText.Encode( value ).ToString() )
    .AddMethod( "Html" ).Expression<string, string>( value => WebUtility.HtmlEncode( value ) );

var template =
    """
    { "path": "{{x => x.Json( x.path )}}" }
    <h1>{{x => x.Html( x.title )}}</h1>
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
{ "path": "C:\\apps\\orders" }
<h1>Orders &amp; returns</h1>
```

## Values that contain a delimiter

If a trusted value can contain `{{`, such as a generated password, choose a [token style](../syntax/tokens.html#token-delimiters) whose opening delimiter can't appear in it.

## Sharing options between threads

Many threads can render with the same `TemplateOptions`, as long as the templates only read variables. A template that sets values or uses `each` writes to the variables, so give each render its own options, or its own [scope](scopes.html#keep-a-render-from-changing-your-variables) in its own `LinkedDictionary`.
