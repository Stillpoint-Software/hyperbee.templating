---
layout: default
title: Generate scripts and code
description: "Generate C# classes, shell scripts and other source files in .NET from a text template, with loops, lookups and control over blank lines."
parent: Guides
nav_order: 2
---

# Generate scripts and code

Some code is only typing: a class for each table, a script for each service, a project file for each customer. Describe the pattern once, and let a small model fill it in. The template still looks like the file it produces, so you can read it.

## Generate a class

```csharp
var columns = new Dictionary<string, string> 
{
    ["Id"] = "int",
    ["Total"] = "decimal",
    ["Note"] = "string?"
};

var options = new TemplateOptions()
    .AddVariable( "name", "Order" )
    .AddVariable( "columns", string.Join( ',', columns.Keys ) )
    .AddMethod( "TypeOf" ).Expression<string, string>( column => columns[column] );

var template =
    """
    public class {{name}}
    {
    {{each c:x => x.columns.Split( ',' )}}    public {{x => x.TypeOf( x.c )}} {{c}} { get; set; }
    {{/each}}}
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
public class Order
{
    public int Id { get; set; }
    public decimal Total { get; set; }
    public string? Note { get; set; }
}
```

The model stays in your code. The variable holds the names to loop over, and the method looks up everything else about them.

## Control blank lines

Statements write nothing themselves, but the line breaks around them are part of the template. In the example above, `{{each}}` and `{{/each}}` both sit at the start of a line. Each item then adds exactly one line, and no blank line is left at the end.

## Separate items

A comma goes between items, but not after the last one. When an item needs nothing but its own text, join them:

```csharp
var options = new TemplateOptions().AddVariable( "names", "id,total,note" );

var template = """insert into orders ({{x => x.names.Replace( ",", ", " )}})""";

Console.WriteLine( Template.Render( template, options ) );
```

```text
insert into orders (id, total, note)
```

When an item needs more than that, write the separator in front of every item except the first:

```csharp
var options = new TemplateOptions()
    .AddVariable( "names", "id,total,note" )
    .AddVariable( "sep", "" );

var template =
    """
    set {{each n:x => x.names.Split( ',' )}}{{sep}}{{n}} = @{{n}}{{sep:", "}}{{/each}}
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
set id = @id, total = @total, note = @note
```

## Count with while

```csharp
var options = new TemplateOptions()
    .AddVariable( "i", "1" )
    .AddVariable( "count", "3" );

var template =
    """
    {{while x => x.i<int> <= x.count<int>}}node{{i}}
    {{i:{{x => x.i<int> + 1}}}}{{/while}}
    """;

Console.WriteLine( Template.Render( template, options ) );
```

```text
node1
node2
node3
```

## Choose delimiters for the target language

| Generating | Use |
|------------|-----|
| C#, JSON, SQL, shell scripts | `{{ }}`, the default |
| Helm charts, GitHub Actions, Vue or Angular templates | `#{ }` |
| Ruby, or anything else with `#{ }` | `{{ }}` or `${ }` |

See [token delimiters](../syntax/tokens.html#token-delimiters).
