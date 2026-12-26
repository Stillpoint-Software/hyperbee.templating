using System.Collections.Generic;
using Hyperbee.Templating.Provider.XS.Compiler;
using Hyperbee.Templating.Text;
using Hyperbee.XS;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Compiler;

[TestClass]
public class XsTokenExpressionProviderTests
{
    [TestMethod]
    public void Should_compile_expression()
    {
        // arrange

        const string expression = """"
                                  vars => String.Concat( "all your ",
                                      vars.Value<string>,
                                      " are belong to us."
                                  ).ToUpper();
                                  """";

        var compiler = new XsTokenExpressionProvider();

        var tokens = new Dictionary<string, string>
        {
            ["Value"] = "base"
        };

        var variables = new MemberDictionary( tokens );
        var tokenExpression = compiler.GetTokenExpression( expression, variables );

        // act

        var result = tokenExpression( variables );

        // assert

        Assert.AreEqual( "ALL YOUR BASE ARE BELONG TO US.", result );
    }

    [TestMethod]
    public void Should_compile_cast_expression()
    {
        // arrange

        const string expression = """"
                                  vars => String.Concat( "all your ",
                                      (1 + vars.Value<int>).ToString(),
                                      " base are belong to us."
                                  ).ToUpper();
                                  """";

        var compiler = new XsTokenExpressionProvider();

        var tokens = new Dictionary<string, string>
        {
            ["Value"] = "1"
        };

        var variables = new MemberDictionary( tokens );
        var tokenExpression = compiler.GetTokenExpression( expression, variables );

        // act

        var result = tokenExpression( variables );

        // assert

        Assert.AreEqual( "ALL YOUR 2 BASE ARE BELONG TO US.", result );
    }

    [TestMethod]
    public void Should_compile_statement_expression()
    {
        // arrange

        const string expression = """"
                                  vars => String.Concat( "all your ",
                                      vars.Value<string>,
                                      " are belong to us."
                                  ).ToUpper();
                                  """";

        var compiler = new XsTokenExpressionProvider();

        var tokens = new Dictionary<string, string>
        {
            ["Value"] = "base"
        };

        var variables = new MemberDictionary( tokens );
        var tokenExpression = compiler.GetTokenExpression( expression, variables );

        // act

        var result = tokenExpression( variables );

        // assert

        Assert.AreEqual( "ALL YOUR BASE ARE BELONG TO US.", result );
    }

    [TestMethod]
    public void Should_compile_multiple_expressions()
    {
        // arrange

        const string expression1 = """"
                                  vars => String.Concat( "all your ",
                                      vars.Value<string>,
                                      " are belong to us."
                                  ).ToUpper();
                                  """";
        const string expression2 = """"
                                   vars => String.Concat( "all your ",
                                       vars.Value<string>,
                                       " are not belong to us."
                                   ).ToUpper();
                                   """";

        var compiler = new XsTokenExpressionProvider();

        var tokens = new Dictionary<string, string> { ["Value"] = "base" };

        var variables = new MemberDictionary( tokens );

        var tokenExpression1 = compiler.GetTokenExpression( expression1, variables );
        var tokenExpression2 = compiler.GetTokenExpression( expression2, variables );

        // act

        var result1 = tokenExpression1( variables );
        var result2 = tokenExpression2( variables );

        // assert

        Assert.AreEqual( "ALL YOUR BASE ARE BELONG TO US.", result1 );
        Assert.AreEqual( "ALL YOUR BASE ARE NOT BELONG TO US.", result2 );
    }

    [TestMethod]
    [DataRow( "vars => vars.Value<string>" )]
    [DataRow( "vars => vars.Value<string>;" )]
    [DataRow( "vars => vars.Value<string> // the value" )]
    [DataRow( "vars => vars.Value<string>; // the value" )]
    [DataRow( "vars => { vars.Value<string>; }" )]
    [DataRow( "vars => return vars.Value<string>; // the value" )]
    [DataRow( "vars => var x = vars.Value<string>; x" )]
    public void Should_compile_with_or_without_a_final_semicolon( string expression )
    {
        // arrange

        var compiler = new XsTokenExpressionProvider();
        var variables = new MemberDictionary( new Dictionary<string, string> { ["Value"] = "base" } );

        // act

        var result = compiler.GetTokenExpression( expression, variables )( variables );

        // assert

        Assert.AreEqual( "base", result );
    }

    [TestMethod]
    public void Should_report_the_error_for_the_expression_as_written()
    {
        // arrange

        const string body = "1 +";

        var compiler = new XsTokenExpressionProvider();
        var variables = new MemberDictionary( new Dictionary<string, string>() );

        var expected = Assert.ThrowsExactly<SyntaxException>( () => new XsParser().Parse( body ) );

        // act

        var actual = Assert.ThrowsExactly<SyntaxException>( () => compiler.GetTokenExpression( $"vars => {body}", variables ) );

        // assert

        Assert.AreEqual( expected.Message, actual.Message );
    }
}
