---
layout: default
title: Methods
description: "Call .NET methods in template expressions, and register your own with TemplateOptions.AddMethod, with up to nine typed parameters."
parent: Reference
nav_order: 4
---

# Methods

## .NET methods

An expression can call any method of the value it has. A variable is a string, so its methods are the ones you know:

```csharp
var options = new TemplateOptions().AddVariable( "name", "Ada Lovelace" );

var template = "{{x => x.name.Split( ' ' )[0].ToUpper()}} {{x => x.name[4..]}}";

Console.WriteLine( Template.Render( template, options ) );
```

```text
ADA Lovelace
```

## Your own methods

Register a method with `AddMethod( name ).Expression<...>( ... )`. The type arguments are the parameters, and the last one is the return type. A method can have up to nine parameters.

```csharp
var options = new TemplateOptions()
    .AddVariable( "bytes", "1536" )
    .AddMethod( "Kilobytes" ).Expression<int, string>(
        value => $"{value / 1024.0:0.0} KB" )
    .AddMethod( "Join" ).Expression<string, string, string>(
        ( first, second ) => $"{first} and {second}" );

var template =
    """
    {{x => x.Kilobytes( x.bytes<int> )}}
    {{x => x.Join( "Alice", "Bob" )}}
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
1.5 KB
Alice and Bob
```

- **Pass the exact parameter type.** `x.bytes` is a string, and `x.bytes<int>` is an `int`.
- **The result is an `object`.** Cast it to use its members: `((string) x.Join( "a", "b" )).Length`.
- **A method is ordinary .NET code.** It can use your services, read files, or call another library.

An exception in a method is handled like any other failed expression. See [Errors](errors.html).
