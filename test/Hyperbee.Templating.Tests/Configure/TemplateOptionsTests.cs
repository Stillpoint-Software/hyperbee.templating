using System;
using System.Collections.Generic;
using System.ComponentModel;
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Configure;

[TestClass]
public class TemplateOptionsTests
{
    private class Settings
    {
        public string Name { get; init; }
        public int Count { get; init; }
        public bool Enabled;
        public string Missing { get; init; }
        public object Other { get; init; }
    }

    [TestMethod]
    public void Should_add_variables_from_an_object()
    {
        // arrange & act
        var options = TemplateOptions.Create().AddVariables( new Settings
        {
            Name = "me",
            Count = 2,
            Enabled = true,
            Other = new object()
        } );

        // assert - only strings and primitive values are added
        Assert.HasCount( 3, options.Variables );
        Assert.AreEqual( "me", options.Variables["name"] );
        Assert.AreEqual( "2", options.Variables["Count"] );
        Assert.AreEqual( "True", options.Variables["Enabled"] );
    }

    [TestMethod]
    public void Should_add_variables_from_a_collection()
    {
        // arrange & act
        var options = new TemplateOptions().AddVariables( new Dictionary<string, string>
        {
            ["name"] = "me",
            ["empty"] = null,
            [" "] = "blank"
        } );

        // assert
        Assert.HasCount( 1, options.Variables );
        Assert.AreEqual( "me", options.Variables["name"] );
    }

    [TestMethod]
    public void Should_set_options()
    {
        // arrange
        var provider = new TemplateOptions().TokenExpressionProvider;

        // act
        var options = new TemplateOptions()
            .SetIgnoreMissingTokens( true )
            .SetMaxTokenDepth( 5 )
            .SetSubstituteEnvironmentVariables( true )
            .SetTokenExpressionProvider( provider );

        // assert
        Assert.IsTrue( options.IgnoreMissingTokens );
        Assert.AreEqual( 5, options.MaxTokenDepth );
        Assert.IsTrue( options.SubstituteEnvironmentVariables );
        Assert.AreSame( provider, options.TokenExpressionProvider );
    }

    [TestMethod]
    public void Should_honor_max_token_depth()
    {
        // arrange
        static TemplateOptions Options() => new TemplateOptions()
            .AddVariable( "a", "{{b}}" )
            .AddVariable( "b", "{{c}}" )
            .AddVariable( "c", "value" );

        // act & assert
        Assert.AreEqual( "value", Template.Render( "{{a}}", Options().SetMaxTokenDepth( 3 ) ) );
        Assert.ThrowsExactly<TemplateException>( () => Template.Render( "{{a}}", Options().SetMaxTokenDepth( 2 ) ) );
    }

    [TestMethod]
    public void Should_honor_validator()
    {
        // arrange
        var options = new TemplateOptions()
            .AddVariable( "db.host", "server" )
            .SetValidator( key => !key.IsEmpty && char.IsLetter( key[0] ) );

        // act & assert
        Assert.AreEqual( "server", Template.Render( "{{db.host}}", options ) );
        Assert.ThrowsExactly<ArgumentException>( () => Template.Render( "{{db.host}}", new TemplateOptions( options.Variables ) ) );
    }

    [TestMethod]
    public void Should_pass_environment_variables_to_the_token_handler()
    {
        // arrange
        const string name = "HYPERBEE_TEMPLATING_TEST";
        Environment.SetEnvironmentVariable( name, "west" );

        try
        {
            var options = new TemplateOptions()
                .SetSubstituteEnvironmentVariables( true )
                .SetTokenHandler( ( _, args ) =>
                {
                    if ( args.UnknownToken && args.Value != null )
                        args.Action = TokenAction.Replace;
                } );

            // act
            var result = Template.Render( "region: {{" + name + "}}", options );

            // assert
            Assert.AreEqual( "region: west", result );
        }
        finally
        {
            Environment.SetEnvironmentVariable( name, null );
        }
    }

    [TestMethod]
    public void Should_reject_unknown_token_style()
    {
        Assert.ThrowsExactly<InvalidEnumArgumentException>( () => new TemplateOptions { TokenStyle = (TokenStyle) 99 }.TokenDelimiters() );
    }

    public static IEnumerable<object[]> Methods()
    {
        yield return [new TemplateOptions().AddMethod( "Join" ).Expression<string>( () => "none" ), "", "none"];
        yield return [new TemplateOptions().AddMethod( "Join" ).Expression<string, string>( a => a ), "\"a\"", "a"];
        yield return [new TemplateOptions().AddMethod( "Join" ).Expression<string, string, string>( ( a, b ) => a + b ), "\"a\", \"b\"", "ab"];
        yield return [new TemplateOptions().AddMethod( "Join" ).Expression<string, string, string, string>( ( a, b, c ) => a + b + c ), "\"a\", \"b\", \"c\"", "abc"];
        yield return [new TemplateOptions().AddMethod( "Join" ).Expression<string, string, string, string, string>( ( a, b, c, d ) => a + b + c + d ), "\"a\", \"b\", \"c\", \"d\"", "abcd"];
        yield return [new TemplateOptions().AddMethod( "Join" ).Expression<string, string, string, string, string, string>( ( a, b, c, d, e ) => a + b + c + d + e ), "\"a\", \"b\", \"c\", \"d\", \"e\"", "abcde"];
        yield return [new TemplateOptions().AddMethod( "Join" ).Expression<string, string, string, string, string, string, string>( ( a, b, c, d, e, f ) => a + b + c + d + e + f ), "\"a\", \"b\", \"c\", \"d\", \"e\", \"f\"", "abcdef"];
        yield return [new TemplateOptions().AddMethod( "Join" ).Expression<string, string, string, string, string, string, string, string>( ( a, b, c, d, e, f, g ) => a + b + c + d + e + f + g ), "\"a\", \"b\", \"c\", \"d\", \"e\", \"f\", \"g\"", "abcdefg"];
        yield return [new TemplateOptions().AddMethod( "Join" ).Expression<string, string, string, string, string, string, string, string, string>( ( a, b, c, d, e, f, g, h ) => a + b + c + d + e + f + g + h ), "\"a\", \"b\", \"c\", \"d\", \"e\", \"f\", \"g\", \"h\"", "abcdefgh"];
        yield return [new TemplateOptions().AddMethod( "Join" ).Expression<string, string, string, string, string, string, string, string, string, string>( ( a, b, c, d, e, f, g, h, i ) => a + b + c + d + e + f + g + h + i ), "\"a\", \"b\", \"c\", \"d\", \"e\", \"f\", \"g\", \"h\", \"i\"", "abcdefghi"];
    }

    [TestMethod]
    [DynamicData( nameof( Methods ) )]
    public void Should_call_methods_with_up_to_nine_arguments( TemplateOptions options, string arguments, string expected )
    {
        // act
        var result = Template.Render( $"{{{{x => x.Join( {arguments} )}}}}", options );

        // assert
        Assert.AreEqual( expected, result );
    }
}
