---
layout: default
title: Text from other people
description: "Put user input in .NET templates safely: why values are rendered, how to refuse tokens in input, and how to escape HTML, JSON and SQL."
parent: Security
nav_order: 2
---

# Text from other people

You wrote the template. A customer wrote their name. What happens when the name is not a name?

```csharp
var options = new TemplateOptions()
    .AddVariable( "name", "{{x => 6 * 7}}" );

Console.WriteLine( Template.Render( "Dear {{name}},", options ) );
```

```text
Dear 42,
```

The value was rendered, so the customer's expression ran on your server. [Values can contain tokens](../concepts/concepts.html#what-happens-when-you-render) by design, because that is how one value builds on another. So check text from a form, an API or a database before you use it as a value.

## Refuse tokens in input

Every token needs an opening brace, whichever [token style](../syntax/tokens.html#token-delimiters) you use. Refuse text that has one:

```csharp
Console.WriteLine( Safe( "Ada" ) );

try
{
    Safe( "{{x => 6 * 7}}" );
}
catch ( ArgumentException ex )
{
    Console.WriteLine( ex.Message );
}

static string Safe( string text ) =>
    text.Contains( '{' )
        ? throw new ArgumentException( "This text can't contain a brace." )
        : text;
```

```text
Ada
This text can't contain a brace.
```

Look for a single `{`, not for `{{`. An expression can join two values, and a value that ends with `{` followed by one that starts with `{` makes a token.

Apply the same check to text from other people that a method returns, because results are rendered too.

If such text is legitimate, as it may be in a support ticket about templates, put it into the result after you render.

## Escape for the format

Values are written exactly as they are. The library can't know whether you are writing a web page or a shell script, so you tell it, with a method for each format:

```csharp
using System.Net;
using System.Text.Json;

var options = new TemplateOptions()
    .AddVariable( "path", @"C:\apps\orders" )
    .AddVariable( "title", "Orders <new> & returns" )
    .AddMethod( "Json" ).Expression<string, string>(
        text => JsonEncodedText.Encode( text ).ToString() )
    .AddMethod( "Html" ).Expression<string, string>(
        text => WebUtility.HtmlEncode( text ) );

var template =
    """
    { "path": "{{x => x.Json( x.path )}}" }
    <h1>{{x => x.Html( x.title )}}</h1>
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
{ "path": "C:\\apps\\orders" }
<h1>Orders &lt;new&gt; &amp; returns</h1>
```

Escaping and refusing tokens are two different jobs. `HtmlEncode` leaves braces alone, so text from other people needs both.

For SQL, don't escape. Pass the text as a [query parameter](../guides/sql.html#keep-user-input-out-of-the-template).

## Passwords with braces

A generated password can contain `{{` by accident. Pick a [token style](../syntax/tokens.html#token-delimiters) whose opening delimiter your passwords can't contain.
