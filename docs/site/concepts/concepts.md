---
layout: default
title: How it works
description: "How Hyperbee.Templating renders a template: variables that build on each other, layers that override them, and expressions that make decisions."
has_children: true
nav_order: 2
---

# How it works

These pages explain the ideas behind the library, so that you can predict what a template will do. If you would rather start from working code, go to the [guides](../guides/guides.html) and come back when something surprises you.

Read the first three in order, because each one builds on the one before it.

<div class="hb-links hb-three">
<a href="variables.html"><strong>1. Variables</strong>Write each fact once, and build the other values from it.</a>
<a href="scopes.html"><strong>2. Scopes</strong>Change a fact for one environment, customer or machine.</a>
<a href="expressions.html"><strong>3. Expressions</strong>Calculate, choose, loop, and call your own code.</a>
</div>

The other two stand on their own:

<div class="hb-links">
<a href="performance.html"><strong>Performance</strong>Measured speed and memory, and how streaming works.</a>
<a href="configuration.html"><strong>Templates and .NET configuration</strong>How this differs from appsettings.json, and how to use both.</a>
</div>

## What happens when you render

The library reads the template from start to end. When it finds a token, it gets the value and looks **inside that value for more tokens** before it writes anything.

Take a template that contains only `{{database}}`, and these variables:

```txt title="Variables"
database = {{host}}/orders_{{env}}
host     = db.internal
env      = prod
```

This is what happens:

| Step | Sees | Does |
|------|------|------|
| 1 | `{{database}}` | Gets `{{host}}/orders_{{env}}`. It contains tokens, so it reads that too. |
| 2 | `{{host}}` | Writes `db.internal`. |
| 3 | `/orders_` | Writes it as it is. |
| 4 | `{{env}}` | Writes `prod`. |

The result is `db.internal/orders_prod`.

Notice when the work happens: `{{host}}` was looked up **at the moment it was needed**, not when `database` was defined. That one decision is why a change to `host` reaches everything that uses it, and it is what makes [scopes](scopes.html) work.

It also means that a value is never only text. If it contains a token, the token runs, so [be careful whose text you put in a variable](../security/text.html).
