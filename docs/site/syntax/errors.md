---
layout: default
title: Errors
description: "How Hyperbee.Templating reports problems: error text in the output, TemplateException, and what each message means and how to fix it."
parent: Reference
nav_order: 7
---

# Errors

A problem shows up in one of two ways:

- **In the output**, when a token that writes a value has none. The token is replaced with `{{Error (id):reason}}`, and the render goes on. You can [change this](../guides/missing-values.html).
- **As a `TemplateException`**, when the template can't be followed: a condition, loop or inline value that fails, a mistake in the syntax, or an expression that [isn't allowed](../security/limits.html#when-an-expression-is-refused). `TokenId` has the number of the token where it is known, and `InnerException` has the original error if your own code threw it.

```csharp
var options = new TemplateOptions().AddVariable( "name", "Ada" );

Console.WriteLine( Template.Render( "{{x => x.name.Shout()}}", options ) );

try
{
    Template.Render( "{{if name}}Hello", options );
}
catch ( TemplateException ex )
{
    Console.WriteLine( $"{ex.Message} (token {ex.TokenId})" );
}
```

```text
{{Error (1):Method 'Shout' not found.}}
Missing end if, end while, or end each. (token 1)
```

## Messages

| Message | Cause |
|---------|-------|
| `Error (1):name` in the output | The variable `name` has no value. |
| `The given key 'name' was not present in the dictionary.` | An expression reads a variable that doesn't exist. Use `x.TryGetValue`. |
| `Method 'Name' not found.` | The method isn't registered, or the value has no such method. |
| `Compilation failed: ...` | The expression has a syntax or type error. The rest is the compiler's message. |
| `The expression uses ..., but ... is not an allowed type.` | `RestrictExpressions` is set and doesn't include that type. [Allow it](../security/limits.html#choose-which-types-are-allowed), or register a method. |
| `Missing right token delimiter.` | A token isn't closed. Look for an unclosed quote inside it. |
| `Missing end if, end while, or end each.` | A block isn't closed. |
| ``Invalid `/if` without matching `if`.`` | A block ends that didn't start, or blocks overlap. The same goes for the other statements. |
| `Invalid token name.` | A name contains a character that isn't allowed. See [Names](../concepts/variables.html#names). |
| `Invalid token identifier` (an `ArgumentException`) | A variable that you supplied has such a name. |
| `Recursion depth exceeded.` | Variables refer to each other in a circle, or are nested more than 20 deep. |
