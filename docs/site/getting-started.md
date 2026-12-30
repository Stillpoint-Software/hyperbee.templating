---
layout: default
title: Getting started
description: "Install Hyperbee.Templating and build a config file template in .NET that changes for production, in five minutes."
nav_order: 1
---

# Getting started

In the next five minutes you will turn a config file into a template, make it think a little, and then change it for production without touching it.

## 1. Install

```bash
dotnet add package Hyperbee.Templating
dotnet add package Hyperbee.Collections
```

The first package renders templates. The second one is for step 4, where it adds the layers.

## 2. Fill in a value

```csharp
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;

var options = new TemplateOptions()
    .AddVariable( "host", "localhost" );

Console.WriteLine( Template.Render( "database = {{host}}/orders", options ) );
```

```text
database = localhost/orders
```

`{{host}}` is a token. It is replaced with the variable of that name. The examples from here on leave out the two `using` lines.

## 3. Let the template decide

A real config file has rules: twice as many workers as cores, and less logging in production. Put them in the template, where people can see them:

```ini title="orders.template.conf"
database = {{host}}/orders
workers  = {{x => x.cores<int> * 2}}
logging  = {{if production}}warning{{else}}debug{{/if}}
```

- `{{x => x.cores<int> * 2}}` is an **expression**. Variables are text, and `<int>` reads one as a number.
- `{{if production}}` is a **condition**. It is false here, because nobody has set `production`.

```csharp
var options = new TemplateOptions()
    .AddVariable( "host", "localhost" )
    .AddVariable( "cores", "2" );

Template.Render( "orders.template.conf", "orders.dev.conf", options );
```

```ini title="orders.dev.conf"
database = localhost/orders
workers  = 4
logging  = debug
```

This time `Render` was given two file names. It also works with a `TextReader` and a `TextWriter`, and it reads large files a piece at a time.

## 4. Go to production

Here is the part that saves you work. Keep the values you have, and put a second layer on top that says only what is different:

```csharp
using Hyperbee.Collections;

var variables = new LinkedDictionary<string, string>();

variables.Push( "defaults", new Dictionary<string, string>
{
    ["host"] = "localhost",
    ["cores"] = "2"
} );

variables.Push( "production", new Dictionary<string, string>
{
    ["host"] = "db.internal",
    ["cores"] = "16",
    ["production"] = "yes"
} );

Template.Render( "orders.template.conf", "orders.prod.conf",
    new TemplateOptions( variables ) );
```

```ini title="orders.prod.conf"
database = db.internal/orders
workers  = 32
logging  = warning
```

The template did not change. Add a third layer for one unusual server, and it still won't.

## Where to next

- **You have a job to do.** Go to the [guides](guides/guides.html) and copy the one that is closest.
- **You want to know how it works.** [How it works](concepts/concepts.html) is four short pages, in order.
- **You need the exact syntax.** It is [all on one page](syntax/overview.html).
