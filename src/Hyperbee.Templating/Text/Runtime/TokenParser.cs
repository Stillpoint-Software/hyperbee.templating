using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Core;

namespace Hyperbee.Templating.Text.Runtime;

internal class TokenParser
{
    private readonly KeyValidator _validateKey;
    private readonly string _tokenLeft;
    private readonly string _tokenRight;

    internal TokenParser( TemplateOptions options )
    {
        _validateKey = options.Validator ?? throw new ArgumentNullException( nameof( options ), $"{nameof( options.Validator )} cannot be null." );
        (_tokenLeft, _tokenRight) = options.TokenDelimiters();
    }

    /*
       token syntax:
      
       {{token: definition}}
      
       {{token}}
       {{x => x.token}}
      
       {{if [!]token}}
       {{if x => x.token}}
      
       {{else}
       {{/if}}
      
       {{while [!]token}}
       {{while x => x.token}}
       {{/while}}
      
       {{each n[,i]: x => enumerable}} 
          {{n}}
       {{/each}}
      
       {{each n[,i]: Person}} // person values or person[]
          {{n}}
       {{/each}}
 
       {{each x => x.Person* }} // rewrites to x => x.Enumerate( "Person[*]" )
          {{n}}
       {{/each}}

       {{each x => x.Enumerate( regex ) }} 
          {{n}}
       {{/each}}
    */

    public TokenDefinition ParseToken( ReadOnlySpan<char> token, int tokenId )
    {
        var span = token.Trim();
        var keyword = FirstWord( span );
        var content = span[keyword.Length..].TrimStart();

        var tokenType = GetKeywordType( keyword );

        switch ( tokenType )
        {
            case TokenType.Undefined:
                return ParseValue( tokenId, span );

            case TokenType.If:
            case TokenType.While:
                return ParseCondition( tokenId, tokenType, content );

            case TokenType.Each:
                return ParseValue( tokenId, content ) with { TokenType = TokenType.Each };

            default:
                if ( !content.IsEmpty )
                    throw new TemplateException( $"Invalid `{keyword.ToString()}` statement. Invalid trailing characters." );

                return new TokenDefinition( tokenId, tokenType );
        }
    }

    private static ReadOnlySpan<char> FirstWord( ReadOnlySpan<char> span )
    {
        var length = 0;

        while ( length < span.Length && !char.IsWhiteSpace( span[length] ) )
            length++;

        return span[..length];
    }

    private static TokenType GetKeywordType( ReadOnlySpan<char> word )
    {
        return word switch
        {
            _ when word.Equals( "if", StringComparison.OrdinalIgnoreCase ) => TokenType.If,
            _ when word.Equals( "else", StringComparison.OrdinalIgnoreCase ) => TokenType.Else,
            _ when word.Equals( "/if", StringComparison.OrdinalIgnoreCase ) => TokenType.Endif,
            _ when word.Equals( "while", StringComparison.OrdinalIgnoreCase ) => TokenType.While,
            _ when word.Equals( "/while", StringComparison.OrdinalIgnoreCase ) => TokenType.EndWhile,
            _ when word.Equals( "each", StringComparison.OrdinalIgnoreCase ) => TokenType.Each,
            _ when word.Equals( "/each", StringComparison.OrdinalIgnoreCase ) => TokenType.EndEach,
            _ => TokenType.Undefined
        };
    }

    // [!]token | x => expression

    private TokenDefinition ParseCondition( int tokenId, TokenType tokenType, ReadOnlySpan<char> span )
    {
        var isExpression = span.IndexOfIgnoreQuoted( "=>" ) != -1;
        var isNegated = span.StartsWith( "!" );

        if ( isExpression && isNegated )
            throw new TemplateException( $"Invalid `{tokenType}` statement. The '!' operator is not supported for token expressions." );

        if ( isExpression )
            return new TokenDefinition( tokenId, tokenType, TokenEvaluation.Expression, TokenExpression: span.ToString() );

        var name = isNegated ? span[1..].TrimStart() : span;

        if ( !_validateKey( name ) )
            throw new TemplateException( $"Invalid `{tokenType}` statement. Missing or invalid identifier." );

        return new TokenDefinition( tokenId, tokenType, isNegated ? TokenEvaluation.Falsy : TokenEvaluation.Truthy, name.ToString() );
    }

    // token | x => expression | token: text | token: x => expression

    private TokenDefinition ParseValue( int tokenId, ReadOnlySpan<char> span )
    {
        var arrowPos = span.IndexOfIgnoreQuoted( "=>" );
        var isExpression = arrowPos != -1;

        // a colon after the arrow belongs to the expression
        var definePos = (isExpression ? span[..arrowPos] : span).IndexOfIgnoreQuoted( ":" );

        if ( definePos != -1 )
        {
            var name = span[..definePos].Trim().ToString();
            var definition = UnQuote( span[(definePos + 1)..] );

            return isExpression
                ? new TokenDefinition( tokenId, TokenType.Define, TokenEvaluation.Expression, name, RemoveDelimiters( definition ).ToString() )
                : new TokenDefinition( tokenId, TokenType.Define, TokenEvaluation.None, name, definition.ToString() );
        }

        if ( isExpression )
            return new TokenDefinition( tokenId, TokenType.Value, TokenEvaluation.Expression, TokenExpression: span.ToString() );

        if ( !_validateKey( span ) )
            throw new TemplateException( "Invalid token name." );

        return new TokenDefinition( tokenId, TokenType.Value, Name: span.ToString() );
    }

    private ReadOnlySpan<char> RemoveDelimiters( ReadOnlySpan<char> span )
    {
        return span.StartsWith( _tokenLeft ) && span.EndsWith( _tokenRight )
            ? span[_tokenLeft.Length..^_tokenRight.Length].Trim()
            : span;
    }

    private static ReadOnlySpan<char> UnQuote( ReadOnlySpan<char> span )
    {
        var trimmed = span.Trim();

        return trimmed.Length > 1 && trimmed[0] == '"' && trimmed[^1] == '"'
            ? trimmed[1..^1]
            : span;
    }
}
