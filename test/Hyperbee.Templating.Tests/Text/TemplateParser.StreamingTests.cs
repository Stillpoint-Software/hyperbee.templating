using System;
using System.IO;
using System.Linq;
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;
using Hyperbee.Templating.Text.Runtime;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Text;

// Rendering from a reader goes through a buffer. Rendering from a string does not.
// These tests use a reader so that tokens, loops, and conditions cross the buffer boundary.

[TestClass]
public class TemplateParserStreamingTests
{
    private const int TestTimeout = 10_000; // a parser that stops advancing never returns

    private int _bufferSize;

    [TestInitialize]
    public void Initialize() => _bufferSize = TemplateParser.BufferSize;

    [TestCleanup]
    public void Cleanup() => TemplateParser.BufferSize = _bufferSize;

    [TestMethod]
    [Timeout( TestTimeout )]
    [DataRow( 0, 100 )]
    [DataRow( 0, 4200 )]
    [DataRow( 0, 9000 )]
    [DataRow( 3000, 3000 )]
    [DataRow( 4000, 50 )]
    [DataRow( 4090, 10 )]
    [DataRow( 4090, 5000 )]
    public void Should_render_each_across_buffers( int prefix, int body )
    {
        // arrange
        var before = new string( 'p', prefix );
        var text = new string( 'q', body );
        var template = $"{before}{{{{each n:x => x.list.Split( ',' )}}}}{{{{n}}}}{text}{{{{/each}}}}end";

        // act
        var result = Render( template, Options() );

        // assert
        Assert.AreEqual( $"{before}1{text}2{text}3{text}end", result );
    }

    [TestMethod]
    [Timeout( TestTimeout )]
    [DataRow( 0, 100 )]
    [DataRow( 0, 9000 )]
    [DataRow( 4000, 50 )]
    [DataRow( 4090, 5000 )]
    public void Should_render_while_across_buffers( int prefix, int body )
    {
        // arrange
        var before = new string( 'p', prefix );
        var text = new string( 'q', body );
        var template = $"{before}{{{{while x => x.i<int> < 3}}}}{{{{i}}}}{text}{{{{i:{{{{x => x.i<int> + 1}}}}}}}}{{{{/while}}}}end";

        // act
        var result = Render( template, Options() );

        // assert
        Assert.AreEqual( $"{before}0{text}1{text}2{text}end", result );
    }

    [TestMethod]
    [Timeout( TestTimeout )]
    [DataRow( 4000 )]
    [DataRow( 4096 )]
    [DataRow( 9000 )]
    [DataRow( 50000 )]
    public void Should_suppress_falsy_block_across_buffers( int body )
    {
        // arrange
        var text = new string( 'q', body );
        var template = $"start {{{{if no}}}}{text}{{{{else}}}}other{{{{/if}}}} end";

        // act
        var result = Render( template, Options() );

        // assert
        Assert.AreEqual( "start other end", result );
    }

    [TestMethod]
    [Timeout( TestTimeout )]
    public void Should_render_text_after_loop_across_buffers()
    {
        // arrange
        var text = new string( 'q', 5000 );
        var template = $"{{{{each n:x => x.list.Split( ',' )}}}}{{{{n}}}}{text}{{{{/each}}}}{text}{{{{name}}}}{text}";

        // act
        var result = Render( template, Options() );

        // assert
        Assert.AreEqual( $"1{text}2{text}3{text}{text}me{text}", result );
    }

    // Every buffer size from 1 up moves each token across every possible boundary.

    [TestMethod]
    [Timeout( TestTimeout )]
    [DataRow( TokenStyle.DoubleBrace, "all your {{thing}} are belong to {{who}}." )]
    [DataRow( TokenStyle.DoubleBrace, "{ \"a\": \"{{name}}\", \"b\": { \"c\": 1 } }" )]
    [DataRow( TokenStyle.DoubleBrace, "{{name}}{{name}}" )]
    [DataRow( TokenStyle.DoubleBrace, "a {{x => \"}}\" + x.name.Replace( \"\\\"{{\", \"\" )}} b" )]
    [DataRow( TokenStyle.DoubleBrace, "a {{x => { return x.name; } }} b" )]
    [DataRow( TokenStyle.DoubleBrace, "{{v:\"x}}y\"}}{{v}}{{v:{{x => x.name.ToUpper()}}}}{{v}}" )]
    [DataRow( TokenStyle.DoubleBrace, "{{if no}}aaaa{{if yes}}bbbb{{/if}}{{else}}cc{{if yes}}dd{{else}}ee{{/if}}{{/if}}f" )]
    [DataRow( TokenStyle.DoubleBrace, "{{each a:x => x.list.Split( ',' )}}{{a}}[{{each b:x => x.list.Split( ',' )}}{{a}}{{b}} {{/each}}]{{/each}}z" )]
    [DataRow( TokenStyle.DoubleBrace, "{{each a:x => x.list.Split( ',' ).Skip( 3 )}}{{a}}{{/each}}tail {{name}}" )]
    [DataRow( TokenStyle.DoubleBrace, "{{while x => x.i<int> < 3}}{{i}},{{i:{{x => x.i<int> + 1}}}}{{/while}}{{name}}" )]
    [DataRow( TokenStyle.SingleBrace, "a {name} {if yes}b{/if} c" )]
    [DataRow( TokenStyle.PoundBrace, "# a #{name} #{if yes}b#{/if} #c" )]
    [DataRow( TokenStyle.PoundBrace, "#{v:#{x => x.name}}#{v}" )]
    [DataRow( TokenStyle.DollarBrace, "$ a ${name} ${if yes}b${/if} $" )]
    public void Should_render_the_same_for_every_buffer_size( TokenStyle style, string template )
    {
        // arrange
        var expected = Template.Render( template, Options().SetTokenStyle( style ) );
        Assert.DoesNotContain( "Error", expected );

        for ( var size = 1; size <= template.Length + 2; size++ )
        {
            // act
            TemplateParser.BufferSize = size;
            var result = Render( template, Options().SetTokenStyle( style ) );

            // assert
            Assert.AreEqual( expected, result, $"Buffer size {size}." );
        }
    }

    // A reader may return fewer characters than it was asked for before it reaches the end.
    // A network stream does this.

    [TestMethod]
    [Timeout( TestTimeout )]
    [DataRow( 1 )]
    [DataRow( 3 )]
    [DataRow( 100 )]
    public void Should_render_everything_from_a_reader_that_returns_partial_reads( int maxRead )
    {
        // arrange
        var template = string.Concat( Enumerable.Repeat( "line {{name}} {{if yes}}y{{/if}}\n", 50 ) );
        using var reader = new PartialReader( template, maxRead );

        // act
        var result = Template.Render( reader, Options() );

        // assert
        Assert.AreEqual( string.Concat( Enumerable.Repeat( "line me y\n", 50 ) ), result );
    }

    [TestMethod]
    [Timeout( TestTimeout )]
    [DataRow( "" )]
    [DataRow( "no tokens" )]
    [DataRow( "ends with a brace {" )]
    public void Should_render_literals_from_a_reader( string template )
    {
        Assert.AreEqual( template, Render( template, Options() ) );
    }

    [TestMethod]
    [Timeout( TestTimeout )]
    [DataRow( "hello {{name" )]
    [DataRow( "hello {{" )]
    [DataRow( "{{if yes}}hello" )]
    [DataRow( "{{each n:x => x.list.Split( ',' )}}{{n}}" )]
    public void Should_throw_for_incomplete_template_from_a_reader( string template )
    {
        for ( var size = 1; size <= template.Length + 2; size++ )
        {
            TemplateParser.BufferSize = size;
            Assert.ThrowsExactly<TemplateException>( () => Render( template, Options() ), $"Buffer size {size}." );
        }
    }

    private static string Render( string template, TemplateOptions options )
    {
        using var reader = new StringReader( template );
        return Template.Render( reader, options );
    }

    private static TemplateOptions Options() => new TemplateOptions()
        .AddVariable( "name", "me" )
        .AddVariable( "thing", "base" )
        .AddVariable( "who", "us" )
        .AddVariable( "yes", "yes" )
        .AddVariable( "no", "no" )
        .AddVariable( "i", "0" )
        .AddVariable( "list", "1,2,3" );

    private sealed class PartialReader( string text, int maxRead ) : StringReader( text )
    {
        public override int Read( Span<char> buffer ) => base.Read( buffer[..Math.Min( buffer.Length, maxRead )] );
    }
}
