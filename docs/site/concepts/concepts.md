---
layout: default
title: How it works
description: "How Hyperbee.Templating renders a template: variables that build on each other, layers that override them, and expressions that make decisions."
has_children: true
nav_order: 2
---

# How it works

This section explains the ideas behind the library, so that you can predict what a template will do. If you would rather start from working code, go to the [guides](../guides/guides.html) and come back when something surprises you.

There are three ideas. Each page answers one question, and uses the answer from the page before it:

| Read | To answer | Afterwards you can |
|------|-----------|--------------------|
| 1. [Variables](variables.html) | How do I stop writing the same host name in nine places? | Build every value from a few facts. |
| 2. [Scopes](scopes.html) | How do I change one of those facts for production only? | Serve any number of environments and machines from one set of files. |
| 3. [Expressions](expressions.html) | What if the answer has to be worked out? | Calculate, choose, loop and call your own code. |

## What happens when you render

Everything on those pages comes from one loop. The library reads the template from start to end. When it finds a token, it gets the value and looks **inside that value for more tokens** before it writes anything.

Take a template that contains only `{{database}}`, and these variables:

```text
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

**Start here:** [Variables](variables.html)
