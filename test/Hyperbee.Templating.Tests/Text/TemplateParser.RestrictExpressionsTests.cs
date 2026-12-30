using System;
using Hyperbee.Templating.Compiler;
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Provider.XS.Compiler;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Text;

[TestClass]
public class TemplateParserRestrictExpressionsTests
{
    private static TemplateOptions CreateOptions() => new TemplateOptions()
        .AddVariable( "count", "3" )
        .RestrictExpressions( typeof( Math ) );

    [TestMethod]
    [DataRow( false )]
    [DataRow( true )]
    public void Should_render_allowed_expressions( bool useXs )
    {
        // arrange
        var options = CreateOptions();

        if ( useXs )
            options.SetTokenExpressionProvider( new XsTokenExpressionProvider() );

        // act
        var result = Template.Render( "{{x => Math.Max( x.count<int>, 10 )}} of {{count}}", options );

        // assert
        Assert.AreEqual( "10 of 3", result );
    }

    [TestMethod]
    [DataRow( false )]
    [DataRow( true )]
    public void Should_report_an_expression_that_is_not_allowed( bool useXs )
    {
        // arrange
        var options = CreateOptions();

        if ( useXs )
            options.SetTokenExpressionProvider( new XsTokenExpressionProvider() );

        // act
        var value = Template.Render( "{{x => Environment.MachineName}}", options );
        var condition = Assert.ThrowsExactly<TemplateException>( () => Template.Render( "{{if x => Environment.Is64BitProcess}}yes{{/if}}", options ) );

        // assert
        Assert.Contains( "System.Environment", value );
        Assert.DoesNotContain( Environment.MachineName, value );
        Assert.Contains( "System.Environment", condition.Message );
    }

    [TestMethod]
    public void Should_refuse_a_provider_that_does_not_support_an_allowlist()
    {
        // arrange
        var options = CreateOptions().SetTokenExpressionProvider( new CustomProvider() );

        // act
        var result = Template.Render( "{{x => 1}}", options );

        // assert
        Assert.Contains( "does not support an expression allowlist", result );
    }

    private sealed class CustomProvider : ITokenExpressionProvider
    {
        public TokenExpression GetTokenExpression( string codeExpression, MemberDictionary members ) => _ => "ran";
    }
}
