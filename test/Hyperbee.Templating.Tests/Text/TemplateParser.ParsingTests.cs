using System;
using Hyperbee.Templating.Text;
using Hyperbee.Templating.Text.Runtime;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Text;

[TestClass]
public class TemplateParserParsingTests
{
    [TestMethod] //BF this is a minimal placeholder. enhance this test.
    [DataRow( "token", nameof( TokenType.Value ), nameof( TokenEvaluation.None ) )]
    [DataRow( " token ", nameof( TokenType.Value ), nameof( TokenEvaluation.None ) )]
    [DataRow( "x=>x.token", nameof( TokenType.Value ), nameof( TokenEvaluation.Expression ) )]
    [DataRow( "x => x.token", nameof( TokenType.Value ), nameof( TokenEvaluation.Expression ) )]
    [DataRow( "token:x => x.token", nameof( TokenType.Define ), nameof( TokenEvaluation.Expression ) )]
    [DataRow( "token: \"x => x.token\" ", nameof( TokenType.Define ), nameof( TokenEvaluation.None ) )]
    public void Should_parse_token( string token, string expectedTokenType, string expectedTokenEvaluation )
    {
        // arrange
        var tokenParser = new TokenParser( new() );

        // act
        const int tokenId = 1;
        var result = tokenParser.ParseToken( token, tokenId );

        // assert
        Assert.AreEqual( Enum.Parse<TokenType>( expectedTokenType ), result.TokenType );
        Assert.AreEqual( Enum.Parse<TokenEvaluation>( expectedTokenEvaluation ), result.TokenEvaluation );
    }
}
