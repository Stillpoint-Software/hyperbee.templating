---
layout: default
title: Security
description: "Security best practices for .NET text templates: who may write templates, what expressions can reach, and a setup for each level of trust."
has_children: true
nav_order: 4
---

# Security

Start with one fact: **by default, an expression can do anything your application can.** It can read a file, or an environment variable, without any method from you:

```csharp
Environment.SetEnvironmentVariable( "DEPLOY_KEY", "k-123" );

var template = """{{x => Environment.GetEnvironmentVariable( "DEPLOY_KEY" )}}""";

Console.WriteLine( Template.Render( template, new TemplateOptions() ) );
```

```text
k-123
```

For templates that your team writes and reviews, that is fine. They are part of your source code. For templates that other people can edit, set limits first. The most useful one is a single call: [`RestrictExpressions`](limits.html#choose-which-types-are-allowed) lets expressions use only the types that you choose.

## Choose a setup

Ask who can change the template:

| Who writes it | Set it up like this |
|---------------|---------------------|
| **Your team**, in your repository | Use everything. Review templates like code. |
| **People you know**, such as operators who edit config files | [Allow only the types](limits.html#choose-which-types-are-allowed) they need, and offer [methods](limits.html#choose-which-methods-are-visible) for the rest. |
| **Anyone else**, such as customers | [Turn expressions off](limits.html#turn-expressions-off), or [allow no extra types](limits.html#choose-which-types-are-allowed). Pass only variables they may see. Render in a [separate process with a time limit](limits.html#limit-time-and-memory). |

Then ask who can change the values. A value is rendered like the template around it, so [text from other people](text.html) needs care even when you wrote the template yourself.

## Best practices

1. **Create options in one place.** A small class that builds `TemplateOptions` means nobody has to remember the rules. [Dependency injection](../guides/dependency-injection.html) is a good home for it.
2. **Pass only what the template needs.** An expression can read every variable you supply, in every [layer](../concepts/scopes.html).
3. **Keep methods narrow.** Offer `Price( plan )`, not `Query( sql )`. Check the arguments, because the template chooses them.
4. **Fetch secrets when they are used**, and only from an approved list of names. See [Secrets](../guides/secrets.html).
5. **Fail on anything unexpected.** By default, a problem becomes text in the output. [Throw](../guides/missing-values.html) instead, so an error message can't end up in a file.
6. **Escape for the format you write.** [Add a method](text.html#escape-for-the-format) for HTML or JSON, and use query parameters for SQL.
7. **Leave environment variables off** unless you need them. They are off by default.

## What is not a boundary

Three features look like protection, but none of them is a boundary by itself. **Registering methods** decides which names work on `x`, as in `x.Price( ... )`, and an expression can still use .NET itself. **XS expressions** run in a different engine, and can reach files and environment variables too. **The token handler** sees values as they are written, but not what an expression reads along the way.

[Limit what a template can do](limits.html) shows what does set a boundary, and how far it goes.
