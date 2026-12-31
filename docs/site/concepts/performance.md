---
layout: default
title: Performance
description: "How fast Hyperbee.Templating renders and how much memory it uses, with measured numbers, and how streaming works for large files and loops."
parent: How it works
nav_order: 4
---

# Performance

Most templates are small and rendered often. A few are huge and rendered once. The library is built for both.

## The numbers

| What was rendered | Result |
|-------------------|-------:|
| A short message with two variables and a condition | about 0.7 µs |
| The same message, with an expression | about 0.9 µs |
| A 100 MB file with 3 million tokens | about 1.3 s |
| Extra memory for that file | 11 MB |

The short message is `Hello {{name}}. {{if vip}}Welcome back! {{/if}}You have {{count}} messages.` The expression version writes `{{x => x.count<int> + 1}}` for the count.

These are medians from a release build on .NET 10, on a laptop with an Intel Core i9-9980HK that was otherwise close to idle. Small renders were repeated until they were warm. Your numbers will differ, so measure with your own templates.

## Large files

Give `Render` files or streams, and it reads the template in blocks of 4,096 characters and writes the output as it goes. Neither the template nor the output is held in memory as a whole:

```csharp
var options = new TemplateOptions().AddVariable( "name", "Ada" );

using var reader = new StringReader( "Hello {{name}}!" ); // or a StreamReader
using var writer = new StringWriter();                    // or a StreamWriter

Template.Render( reader, writer, options );

Console.WriteLine( writer );
```

```text
Hello Ada!
```

There are two things that it does hold:

- **The text inside a loop.** A loop has to go back to its start, so everything between `{{each}}` or `{{while}}` and its end stays in memory while the loop runs. The output doesn't: a loop of a few lines wrote 93 MB and needed 14 MB of extra memory, close to what the large file needed. When 50 MB of text was placed *inside* a loop, the render used 250 MB more.
- **Strings that you ask for.** If you pass the template as a string, or ask for the result as one, you hold that string yourself.

Text inside an `{{if}}` is not a loop, and it streams like the rest.

## Expressions

An expression is compiled the first time it is used, and kept for the life of the process. Every render after that calls the compiled code, which is why an expression adds so little to the short message above.

- **Warm up at startup.** The first expression in a process also loads the C# compiler, which takes much longer than a normal render. Render one small template with an expression before the first user needs it. [XS expressions](../syntax/configuration.html#xs-expressions) don't start that compiler.
- **Put data in variables, not in the expression.** `{{x => x.count<int> + 1}}` is compiled once, whatever the count is. If you build the template text yourself and write the number into it, every number is a new expression to compile and keep.
