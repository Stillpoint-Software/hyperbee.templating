using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Text;

[TestClass]
public class TemplateParserNestedBlockTests
{
    [TestMethod]
    [DataRow( "yes", "yes", "[AbC]" )]
    [DataRow( "yes", "no", "[AeC]" )]
    [DataRow( "no", "yes", "[]" )]
    [DataRow( "no", "no", "[]" )]
    public void Should_honor_if_else_nested_in_if( string outer, string inner, string expected )
    {
        // arrange
        const string template = "[{{if outer}}A{{if inner}}b{{else}}e{{/if}}C{{/if}}]";

        var options = new TemplateOptions()
            .AddVariable( "outer", outer )
            .AddVariable( "inner", inner );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( expected, result );
    }

    [TestMethod]
    [DataRow( "yes", "yes", "[then]" )]
    [DataRow( "yes", "no", "[then]" )]
    [DataRow( "no", "yes", "[AbC]" )]
    [DataRow( "no", "no", "[AeC]" )]
    public void Should_honor_if_else_nested_in_else( string outer, string inner, string expected )
    {
        // arrange
        const string template = "[{{if outer}}then{{else}}A{{if inner}}b{{else}}e{{/if}}C{{/if}}]";

        var options = new TemplateOptions()
            .AddVariable( "outer", outer )
            .AddVariable( "inner", inner );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( expected, result );
    }

    [TestMethod]
    public void Should_suppress_every_level_nested_in_falsy_if()
    {
        // arrange
        const string template = "[{{if no}}{{if yes}}1{{if yes}}2{{else}}3{{/if}}{{else}}4{{if yes}}5{{/if}}{{/if}}{{else}}ok{{/if}}]";

        var options = new TemplateOptions()
            .AddVariable( "no", "no" )
            .AddVariable( "yes", "yes" );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( "[ok]", result );
    }

    [TestMethod]
    public void Should_suppress_each_nested_in_falsy_if()
    {
        // arrange
        const string template = "[{{if show}}{{each n:x => x.list.Split( ',' )}}{{n}}{{/each}}{{/if}}]";

        var options = new TemplateOptions()
            .AddVariable( "show", "no" )
            .AddVariable( "list", "1,2,3" );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( "[]", result );
    }

    [TestMethod]
    public void Should_suppress_while_nested_in_falsy_if()
    {
        // arrange
        const string template = "[{{if show}}{{while x => x.i<int> < 3}}{{i}}{{i:{{x => x.i<int> + 1}}}}{{/while}}{{/if}}]{{i}}";

        var options = new TemplateOptions()
            .AddVariable( "show", "no" )
            .AddVariable( "i", "0" );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( "[]0", result );
    }

    [TestMethod]
    public void Should_suppress_blocks_nested_in_falsy_while()
    {
        // arrange
        const string template = "[{{while run}}{{if yes}}a{{/if}}{{each n:x => x.list.Split( ',' )}}{{n}}{{/each}}{{/while}}]";

        var options = new TemplateOptions()
            .AddVariable( "run", "no" )
            .AddVariable( "yes", "yes" )
            .AddVariable( "list", "1,2" );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( "[]", result );
    }

    [TestMethod]
    [DataRow( "yes", "changed" )]
    [DataRow( "no", "original" )]
    public void Should_only_define_values_in_truthy_blocks( string condition, string expected )
    {
        // arrange
        const string template = "{{if condition}}{{value:\"changed\"}}{{/if}}{{value}}";

        var options = new TemplateOptions()
            .AddVariable( "condition", condition )
            .AddVariable( "value", "original" );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( expected, result );
    }

    [TestMethod]
    public void Should_not_evaluate_expressions_in_falsy_blocks()
    {
        // arrange
        const string template =
            "[{{if no}}" +
            "{{if x => x.Touch()}}a{{/if}}" +
            "{{while x => x.Touch()}}b{{/while}}" +
            "{{each n:x => x.missing.Split( ',' )}}c{{/each}}" +
            "{{value:{{x => x.missing}}}}" +
            "{{x => x.Touch()}}" +
            "{{/if}}]";

        var calls = 0;

        var options = new TemplateOptions()
            .AddVariable( "no", "no" )
            .AddMethod( "Touch" ).Expression( () =>
            {
                calls++;
                return false;
            } );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( "[]", result );
        Assert.AreEqual( 0, calls );
    }

    [TestMethod]
    public void Should_honor_if_else_in_each()
    {
        // arrange
        const string template = "{{each n:x => x.list.Split( ',' )}}{{if x => x.n == \"2\"}}two{{else}}{{n}}{{/if}} {{/each}}";

        var options = new TemplateOptions().AddVariable( "list", "1,2,3" );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( "1 two 3 ", result );
    }

    [TestMethod]
    public void Should_honor_nested_each()
    {
        // arrange
        const string template = "{{each a:x => x.outer.Split( ',' )}}{{each b:x => x.inner.Split( ',' )}}{{a}}{{b}} {{/each}}{{/each}}";

        var options = new TemplateOptions()
            .AddVariable( "outer", "1,2" )
            .AddVariable( "inner", "x,y" );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( "1x 1y 2x 2y ", result );
    }

    [TestMethod]
    public void Should_suppress_each_when_empty()
    {
        // arrange
        const string template = "[{{each n:x => x.list.Split( ',', StringSplitOptions.RemoveEmptyEntries )}}{{n}}{{if yes}}a{{/if}}{{/each}}]";

        var options = new TemplateOptions()
            .AddVariable( "list", "" )
            .AddVariable( "yes", "yes" );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( "[]", result );
    }

    [TestMethod]
    public void Should_honor_empty_each_nested_in_each()
    {
        // arrange
        const string template = "{{each a:x => x.outer.Split( ',' )}}{{a}}[{{each b:x => x.a.Split( '-' ).Skip( 1 )}}{{b}}{{/each}}]{{/each}}";

        var options = new TemplateOptions().AddVariable( "outer", "1,2-x-y,3" );

        // act
        var result = Template.Render( template, options );

        // assert
        Assert.AreEqual( "1[]2-x-y[xy]3[]", result );
    }
}
