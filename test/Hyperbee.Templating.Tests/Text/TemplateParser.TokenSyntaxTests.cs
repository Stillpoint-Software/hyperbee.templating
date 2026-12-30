using System.Collections.Generic;
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Text;

[TestClass]
public class TemplateParserTokenSyntaxTests
{
    [TestMethod]
    [DataRow( TokenStyle.DollarBrace, "a ${x => { return x.name; }} b" )]
    [DataRow( TokenStyle.PoundBrace, "a #{x => { return x.name; }} b" )]
    [DataRow( TokenStyle.SingleBrace, "a {x => { return x.name; }} b" )]
    [DataRow( TokenStyle.DoubleBrace, "a {{x => { return x.name; } }} b" )]
    public void Should_render_block_lambda( TokenStyle style, string template )
    {
        // act
        var result = Template.Render( template, Options().SetTokenStyle( style ) );

        // assert
        Assert.AreEqual( "a me b", result );
    }

    [TestMethod]
    [Timeout( 10_000 )]
    public void Should_repeat_while_token_is_falsy()
    {
        // arrange: `done` becomes true when the count reaches three
        const string template = "{{while !done}}{{i}}{{i:{{x => x.i<int> + 1}}}}{{done:{{x => x.i<int> == 3}}}}{{/while}}";

        // act
        var result = Template.Render( template, Options() );

        // assert
        Assert.AreEqual( "012", result );
    }

    [TestMethod]
    [DataRow( "{{IF yes}}a{{ELSE}}b{{/IF}}", "a" )]
    [DataRow( "{{ if   yes }}a{{ /if }}", "a" )]
    [DataRow( "{{iffy}}{{elsewhere}}{{whiles}}{{eachone}}", "1234" )]
    [DataRow( "{{v:text}}{{v}}", "text" )]
    [DataRow( "{{v:\" a b \"}}{{v}}", " a b " )]
    [DataRow( "{{v:a:b}}{{v}}", "a:b" )]
    [DataRow( "{{v:\"a=>b\"}}{{v}}", "a=>b" )]
    [DataRow( "{{x => x.no == \"0\" ? \"a:b\" : \"c\"}}", "a:b" )]
    public void Should_render_token_syntax( string template, string expected )
    {
        // act
        var result = Template.Render( template, Options() );

        // assert
        Assert.AreEqual( expected, result );
    }

    [TestMethod]
    [DataRow( "{{}}" )]
    [DataRow( "{{if}}a{{/if}}" )]
    [DataRow( "{{if !}}a{{/if}}" )]
    [DataRow( "{{if a b}}a{{/if}}" )]
    [DataRow( "{{if !x => x.yes}}a{{/if}}" )]
    [DataRow( "{{if yes}}a{{else b}}c{{/if}}" )]
    [DataRow( "{{if yes}}a{{/if b}}" )]
    [DataRow( "{{if yes}}a{{/ifs}}" )]
    [DataRow( "{{a b}}" )]
    public void Should_throw_on_invalid_token( string template )
    {
        Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, Options() ) );
    }

    private static TemplateOptions Options() => new( new Dictionary<string, string>
    {
        ["name"] = "me",
        ["yes"] = "yes",
        ["no"] = "0",
        ["i"] = "0",
        ["done"] = "false",
        ["iffy"] = "1",
        ["elsewhere"] = "2",
        ["whiles"] = "3",
        ["eachone"] = "4"
    } );
}
