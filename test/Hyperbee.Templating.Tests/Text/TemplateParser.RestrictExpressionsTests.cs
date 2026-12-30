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
    [DataRow( false, "{{x => Environment.MachineName}}", "System.Environment" )]
    [DataRow( false, "{{if x => Environment.Is64BitProcess}}yes{{/if}}", "System.Environment" )]
    [DataRow( false, "{{name:{{x => Environment.MachineName}}}}{{name}}", "System.Environment" )]
    [DataRow( false, "{{x => new System.Net.Http.HttpClient()}}", "Http" )]
    [DataRow( true, "{{x => Environment.MachineName}}", "System.Environment" )]
    [DataRow( true, "{{if x => Environment.Is64BitProcess}}yes{{/if}}", "System.Environment" )]
    public void Should_stop_when_an_expression_is_not_allowed( bool useXs, string template, string expected )
    {
        // arrange
        var handled = false;
        var options = CreateOptions()
            .SetIgnoreMissingTokens( true )
            .SetTokenHandler( ( _, _ ) => handled = true );

        if ( useXs )
            options.SetTokenExpressionProvider( new XsTokenExpressionProvider() );

        // act
        var ex = Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, options ) );

        // assert
        Assert.Contains( expected, ex.Message );
        Assert.IsFalse( handled );
    }

    [TestMethod]
    public void Should_still_report_an_allowed_expression_that_fails_when_it_runs()
    {
        // arrange
        var options = CreateOptions();

        // act
        var result = Template.Render( "{{x => 1 / (x.count<int> - 3)}}", options );

        // assert
        Assert.Contains( "Error", result );
    }

    [TestMethod]
    public void Should_refuse_a_provider_that_does_not_support_an_allowlist()
    {
        // arrange
        var options = CreateOptions().SetTokenExpressionProvider( new CustomProvider() );

        // act
        var ex = Assert.ThrowsExactly<TemplateException>( () => Template.Render( "{{x => 1}}", options ) );

        // assert
        Assert.Contains( "does not support an expression allowlist", ex.Message );
    }

    private sealed class CustomProvider : ITokenExpressionProvider
    {
        public TokenExpression GetTokenExpression( string codeExpression, MemberDictionary members ) => _ => "ran";
    }
}
