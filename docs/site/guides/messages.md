---
layout: default
title: Emails and messages
description: "Write order confirmations, alerts and other messages in .NET from a template: loops, plurals, optional parts, totals and safe HTML."
parent: Guides
nav_order: 1
---

# Emails and messages

"You have 1 new message(s)." Everybody has received one of those. It takes one expression to do better, and a few more to write a receipt that looks as if somebody cared.

```html title="receipt.template.html"
<p>Hi {{x => x.Html( x.name )}},</p>
<p>Thanks for your {{if first_order}}first {{/if}}order!
We packed {{count}} {{x => x.count<int> == 1 ? "item" : "items"}}:</p>
<ul>
{{each id:x => x.items.Split( ',' )}}  <li>{{x => x.Title( x.id )}}, {{x => x.Price( x.id )}}</li>
{{/each}}</ul>
<p>Total: {{x => x.Total()}}</p>
```

The template holds the words and the layout. The order stays in your code, and methods look things up in it:

```csharp
using System.Net;

var order = new Dictionary<string, (string Title, decimal Price)>
{
    ["b1"] = ( "Salt & Honey", 18.50m ),
    ["b2"] = ( "The Night Train", 12m )
};

var options = new TemplateOptions()
    .AddVariable( "name", "Ada" )
    .AddVariable( "first_order", "yes" )
    .AddVariable( "count", order.Count.ToString() )
    .AddVariable( "items", string.Join( ',', order.Keys ) )
    .AddMethod( "Html" ).Expression<string, string>( Html )
    .AddMethod( "Title" ).Expression<string, string>( id => Html( order[id].Title ) )
    .AddMethod( "Price" ).Expression<string, string>( id => Money( order[id].Price ) )
    .AddMethod( "Total" ).Expression<string>( () => Money( order.Values.Sum( i => i.Price ) ) );

Template.Render( "receipt.template.html", "receipt.html", options );

static string Html( string text ) => WebUtility.HtmlEncode( text );
static string Money( decimal amount ) => $"${amount:0.00}";
```

```html title="receipt.html"
<p>Hi Ada,</p>
<p>Thanks for your first order!
We packed 2 items:</p>
<ul>
  <li>Salt &amp; Honey, $18.50</li>
  <li>The Night Train, $12.00</li>
</ul>
<p>Total: $30.50</p>
```

## Be careful with names

A customer chose that name. `Html` makes sure that it can't add markup to your email. Also [refuse tokens in it](../security/text.html#refuse-tokens-in-input), so that it can't run an expression.

## Share the parts that never change

A signature or a footer can be a variable with tokens of its own. Define it once, and every message can use it:

```csharp
var options = new TemplateOptions()
    .AddVariable( "shop", "Night Train Books" )
    .AddVariable( "year", "2027" )
    .AddVariable( "footer", "{{shop}}, {{year}}" );

Console.WriteLine( Template.Render( "See you soon! {{footer}}", options ) );
```

```text
See you soon! Night Train Books, 2027
```

For other languages, keep one template file for each and choose it by the customer's setting. The methods stay the same.
