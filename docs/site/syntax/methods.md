---
layout: default
title: Methods
description: "Call .NET methods inside template expressions, and register your own methods with TemplateOptions.AddMethod."
parent: Syntax
nav_order: 4
---

# Templating Methods

## Methods

Templating supports two types of methods:

- Framework Methods
- User-Defined Methods

The syntax for invoking **framework** methods, and **user-defined** methods is the same; the difference lies in how **user-defined** methods are declared.

### Framework Method Invocation

You can invoke framework methods within the template. 

| Syntax                                | Description                                
|---------------------------------------|---------------------------------
| `{{x => x.variable.ToUpper()}}`       | Invoke a framework method.           

### User-Defined Methods

You can define custom methods and use them within the template. Register them with `AddMethod( name ).Expression<TInput, TOutput>( ... )`.
The last type is the return type. A method can have up to nine parameters.

| Syntax                                | Description
|---------------------------------------|------------
| `{{x => x.CustomUpper( x.variable )}}`| Invoke a user-defined method. 

```csharp

var options = new TemplateOptions()
    .AddVariable( "name", "me" )
    .AddMethod( "CustomUpper" ).Expression<string, string>( arg => arg.ToUpper() ) ;

var template = "hello {{x => x.CustomUpper(x.name)}}.";

var result = Template.Render(template, options);
Console.WriteLine(result); // Output: hello ME.
```
