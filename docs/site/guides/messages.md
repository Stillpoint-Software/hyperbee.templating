---
layout: default
title: Emails and messages
description: "Write order confirmations, alerts and other messages in .NET from a template: loops, plurals, optional parts, totals and safe HTML."
parent: Guides
nav_order: 3
---

# Emails and messages

"You have 1 new message(s)." Everybody has received one of those. It takes one expression to do better, and a few more to write a receipt that looks as if somebody cared.

```html title="receipt.template.html"
<p>Hi {{x => x.Html( x.name )}},</p>
<p>Thanks for your {{if first_order}}first {{/if}}order!
We packed {{count}} {{x => x.count<int> == 1 ? "item" : "items"}}:</p>
<ul>
{{each id:x => x.items.Split( ',' )}}  <li>{{x => x.Html( x.Title( x.id ) )}}, {{x => x.Price( x.id )}}</li>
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
    .AddMethod( "Title" ).Expression<string, string>( id => order[id].Title )
    .AddMethod( "Price" ).Expression<string, string>( id => $"${order[id].Price:0.00}" )
    .AddMethod( "Total" ).Expression<string>( () => $"${order.Values.Sum( i => i.Price ):0.00}" )
    .AddMethod( "Html" ).Expression<string, string>( text => WebUtility.HtmlEncode( text ) );

Template.Render( "receipt.template.html", "receipt.html", options );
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

## Take it further

- **Write in the reader's language.** Keep a template for each language, and choose the file by the customer's setting. The methods stay the same.
- **Reuse the parts that never change.** Put a signature or a footer in a variable, with tokens of its own, and every message can use it.
- **Be careful with names.** A customer chose that name, so `Html` escapes it. [Refuse tokens in it](../security/text.html#refuse-tokens-in-input) as well.
