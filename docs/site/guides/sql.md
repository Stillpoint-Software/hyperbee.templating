---
layout: default
title: SQL from embedded resources
description: "Keep SQL in .sql files embedded in your .NET assembly, and use template conditions for optional filters, sorting and table names."
parent: Guides
nav_order: 3
---

# SQL from embedded resources

You can't review a query that only exists while the program runs. Built from string fragments, it has no colors, no formatting, and a missing space somewhere in the middle.

Put it in a `.sql` file. Your editor understands it, your reviewer can read it, and tokens handle the parts that change: an optional filter, a sort order, a schema name.

This guide uses [Hyperbee.Resources](https://stillpoint-software.github.io/hyperbee.resources/), which is installed with Hyperbee.Templating.

## Add the SQL file

```sql title="Queries/FindOrders.sql"
select o.id, o.total
from {{schema}}.orders o
where o.customer_id = @customer
{{if since}}  and o.created >= @since{{/if}}
order by {{if newest_first}}o.created desc{{else}}o.id{{/if}}
```

Embed the folder in your project file:

```xml
<ItemGroup>
  <EmbeddedResource Include="Queries\*.sql" />
</ItemGroup>
```

Add a class that says where the files are. Its namespace must match the folder:

```csharp title="Queries/QueryLocator.cs"
using Hyperbee.Resources;

namespace MyApp.Queries;

public class QueryLocator : IResourceLocator
{
    public string Namespace => typeof( QueryLocator ).Namespace;
}
```

## Build the statement

```csharp
using Hyperbee.Resources;
using Hyperbee.Templating.Core;
using MyApp.Queries;

var queries = new ResourceProvider<QueryLocator>();

var parameters = ResourceOptions.Create()
    .Parameter( "schema", "sales" )
    .Parameter( "since", "true" );

var sql = queries.GetParameterizedResource( "FindOrders.sql", parameters );

Console.WriteLine( sql );
```

```text
select o.id, o.total
from sales.orders o
where o.customer_id = @customer
  and o.created >= @since
order by o.id
```

Then run it with your usual data library, and pass `@customer` and `@since` as query parameters.

## Keep user input out of the template

Use tokens for the structure of the statement, with values that your code chooses. Pass everything that comes from a user as a query parameter, as `@customer` is here. A value that is written into the text of the statement can change what the statement does.

In the example, `since` only says that the filter is wanted. The date itself goes in `@since`.

## Use expressions and methods

`GetParameterizedResource` covers variables. For methods or a token handler, read the resource and render it with your own options:

```csharp
using Hyperbee.Resources;
using MyApp.Queries;

var queries = new ResourceProvider<QueryLocator>();

var options = new TemplateOptions()
    .AddVariable( "schema", "sales" )
    .AddVariable( "newest_first", "yes" );

var sql = Template.Render( queries.GetResource( "FindOrders.sql" ), options );

Console.WriteLine( sql.Split( '\n' )[^1] );
```

```text
order by o.created desc
```
