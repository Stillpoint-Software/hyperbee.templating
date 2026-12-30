---
layout: default
title: Examples
description: "A template and its result for every feature of Hyperbee.Templating: variables, expressions, if, each, while, inline values and methods."
parent: Reference
nav_order: 2
---

# Examples

A template and its result for each feature. They all use the same variables and method:

```csharp
var options = new TemplateOptions()
    .AddVariable( "first", "Hari" )
    .AddVariable( "last", "Seldon" )
    .AddVariable( "fullname", "{{first}} {{last}}" )
    .AddVariable( "member", "yes" )
    .AddVariable( "guest", "no" )
    .AddVariable( "count", "3" )
    .AddVariable( "price", "12.5" )
    .AddVariable( "cities", "Terminus,Trantor,Siwenna" )
    .AddMethod( "Initial" ).Expression<string, string>( name => name[..1] );

string Render( string template ) => Template.Render( template, options );
```

## Variables

A variable, and one that is built from two others:

```txt title="Template"
Dear {{first}}, your name is {{fullname}}.
```

```text
Dear Hari, your name is Hari Seldon.
```

## Expressions

Text, numbers and formatting:

```txt title="Template"
{{x => x.last.ToUpper()}}
{{x => x.count<int> * 2}} seats
{{x => (x.count<int> * x.price<decimal>).ToString( "0.00" )}} in total
```

```text
SELDON
6 seats
37.50 in total
```

A choice between two texts:

```txt title="Template"
{{count}} {{x => x.count<int> == 1 ? "ticket" : "tickets"}}
```

```text
3 tickets
```

## If

With a variable, with `!`, and with an expression:

```txt title="Template"
{{if member}}Welcome back.{{else}}Join us!{{/if}}
{{if !guest}}You are signed in.{{/if}}
{{if x => x.count<int> > 2}}Group discount applied.{{/if}}
```

```text
Welcome back.
You are signed in.
Group discount applied.
```

## Each

A line for each item in a list:

```txt title="Template"
{{each city:x => x.cities.Split( ',' )}}- {{city}}
{{/each}}
```

```text
- Terminus
- Trantor
- Siwenna
```

A sorted list, on one line:

```txt title="Template"
{{x => string.Join( " + ", x.cities.Split( ',' ).Order().Take( 2 ) )}}
```

```text
Siwenna + Terminus
```

## While

```txt title="Template"
{{i:"1"}}{{while x => x.i<int> <= x.count<int>}}[{{i}}]
{{i:{{x => x.i<int> + 1}}}}{{/while}}
```

```text
[1]
[2]
[3]
```

## Inline values

Set a value for the rest of the template, as text or from an expression:

```txt title="Template"
{{greeting:"Hello"}}{{shout:{{x => x.first.ToUpper()}}}}{{greeting}}, {{shout}}!
```

```text
Hello, HARI!
```

## Your own methods

```txt title="Template"
{{x => x.Initial( x.first )}}. {{last}}
```

```text
H. Seldon
```
