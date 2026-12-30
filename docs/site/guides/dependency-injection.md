---
layout: default
title: Use your services
description: "Use Hyperbee.Templating with dependency injection in .NET: call registered services from templates, and decide in one place what they can see."
parent: Guides
nav_order: 8
---

# Use your services

Your application already knows the prices, the customers and the exchange rates. Templates can ask it. The library needs no special integration for this: a method is a delegate, so it can call any service from your container.

The best place for that is one class that builds the options. It is then the only code that decides what templates can see.

```csharp
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection()
    .AddSingleton<PriceList>()
    .AddTransient<OfferTemplates>()
    .BuildServiceProvider();

var offers = services.GetRequiredService<OfferTemplates>();

var template = "{{customer}}, the {{plan}} plan is {{x => x.Price( x.plan )}}.";

Console.WriteLine( offers.Render( template, customer: "Ada", plan: "large" ) );

public class PriceList
{
    private readonly Dictionary<string, decimal> _prices = new()
    {
        ["small"] = 9.5m,
        ["large"] = 24m
    };

    public string Find( string plan ) => $"${_prices[plan]:0.00}";
}

public class OfferTemplates( PriceList prices )
{
    public string Render( string template, string customer, string plan )
    {
        var options = new TemplateOptions()
            .AddVariable( "customer", customer )
            .AddVariable( "plan", plan )
            .AddMethod( "Price" ).Expression<string, string>( prices.Find );

        return Template.Render( template, options );
    }
}
```

```text
Ada, the large plan is $24.00.
```

## Why it is built this way

- **Templates get a menu, not the kitchen.** `OfferTemplates` offers `Price`. It doesn't pass on the service provider, so a template has no `x.GetService( ... )` to call.
- **The parameters are the contract.** Anyone who calls `Render` can see which values an offer needs.
- **Each render has its own options.** A template can set variables while it runs, so sharing one set of options between requests would mix them up. Creating options is cheap, because compiled expressions are kept separately.
- **Lifetimes are the ones you know.** A class that uses a scoped service, such as a database context, must be scoped or transient itself.

Do people outside your team write the templates? This class is the place to [limit what they can do](../security/limits.html).

## One class for each kind of template

An offer for a customer and a report for your finance team should not see the same methods. Give each its own class, with its own methods and variables. There is then no shared list of methods that grows until everything can call everything.
