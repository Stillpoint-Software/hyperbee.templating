using System;
using System.Collections.Generic;
using System.IO;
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

    // Braces and quotes in a character literal are not part of the token syntax

    [TestMethod]
    [Timeout( 10_000 )]
    [DataRow( "x => x.open.Split( '{' )[1]", "b" )]
    [DataRow( "x => x.close.Split( '}' )[1]", "b" )]
    [DataRow( "x => x.quote.Split( '\"' )[1]", "b" )]
    [DataRow( "x => x.apostrophe.Split( '\\'' )[1]", "b" )]
    [DataRow( "x => { return x.open.Split( '{' )[1] + x.close.Split( '}' )[1]; }", "bb" )]
    [DataRow( "x => { /* don't stop */ return x.name; }", "me" )]
    [DataRow( "x => (x.name + \"{\" + '}').Length", "4" )]
    public void Should_render_expression_with_literals( string expression, string expected )
    {
        foreach ( var style in Enum.GetValues<TokenStyle>() )
        {
            // arrange
            var options = Options().SetTokenStyle( style );
            var (left, right) = options.TokenDelimiters();
            var template = $"a {left}{expression} {right} c {left}v:{left}{expression} {right}{right}{left}v{right}";

            // act
            var result = Template.Render( template, options );
            var piecewise = Template.Render( new OneCharacterReader( template ), options );

            // assert
            Assert.AreEqual( $"a {expected} c {expected}", result, $"{style}" );
            Assert.AreEqual( result, piecewise, $"{style}, read in pieces" );
        }
    }

    // Text is not code. Only the token's own delimiters have a meaning in it.

    [TestMethod]
    [Timeout( 10_000 )]
    [DataRow( TokenStyle.DollarBrace, "${v:a { b}[${v}]", "[a { b]" )]
    [DataRow( TokenStyle.PoundBrace, "#{v:a { b}[#{v}]", "[a { b]" )]
    [DataRow( TokenStyle.DoubleBrace, "{{v:a { b}}[{{v}}]", "[a { b]" )]
    [DataRow( TokenStyle.DoubleBrace, "{{v:a } b}}[{{v}}]", "[a } b]" )]
    [DataRow( TokenStyle.DollarBrace, "${v:'${name}'}[${v}]", "['me']" )]
    [DataRow( TokenStyle.DollarBrace, "${v:don't}[${v}]", "[don't]" )]
    [DataRow( TokenStyle.PoundBrace, "#{v:don't}[#{v}]", "[don't]" )]
    [DataRow( TokenStyle.SingleBrace, "{v:don't}[{v}]", "[don't]" )]
    [DataRow( TokenStyle.DoubleBrace, "{{v:don't}}[{{v}}]", "[don't]" )]
    public void Should_render_text_with_braces_and_apostrophes( TokenStyle style, string template, string expected )
    {
        // act
        var result = Template.Render( template, Options().SetTokenStyle( style ) );
        var piecewise = Template.Render( new OneCharacterReader( template ), Options().SetTokenStyle( style ) );

        // assert
        Assert.AreEqual( expected, result );
        Assert.AreEqual( expected, piecewise );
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
        ["open"] = "a{b",
        ["close"] = "a}b",
        ["quote"] = "a\"b",
        ["apostrophe"] = "a'b",
        ["yes"] = "yes",
        ["no"] = "0",
        ["i"] = "0",
        ["done"] = "false",
        ["iffy"] = "1",
        ["elsewhere"] = "2",
        ["whiles"] = "3",
        ["eachone"] = "4"
    } );

    private sealed class OneCharacterReader( string text ) : StringReader( text )
    {
        public override int Read( char[] buffer, int index, int count ) => base.Read( buffer, index, Math.Min( count, 1 ) );
    }
}
