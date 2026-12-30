using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Core;

namespace Hyperbee.Templating.Text.Runtime;

public class TemplateParser
{
    internal static int BufferSize = 4096; // default to typical memory page size

    internal TokenParser TokenParser { get; }
    internal TokenProcessor TokenProcessor { get; }

    private readonly int _maxTokenDepth;
    private readonly string _tokenLeft;
    private readonly string _tokenRight;
    private readonly string _codeLeft; // opens a brace pair in code that _tokenRight would close
    private readonly string _tokenEndChars; // the characters that matter when looking for a token end

    public TemplateParser( TemplateOptions options )
    {
        options ??= new TemplateOptions();

        _maxTokenDepth = options.MaxTokenDepth;
        (_tokenLeft, _tokenRight) = options.TokenDelimiters();
        _codeLeft = _tokenRight.Length == 1 ? "{" : "{{";
        _tokenEndChars = _tokenLeft[0] == '{' ? "\"'={}" : "\"'={}" + _tokenLeft[0];

        TokenParser = new TokenParser( options );
        TokenProcessor = new TokenProcessor( options );
    }

    internal (string TokenLeft, string TokenRight) TokenDelimiters() => (_tokenLeft, _tokenRight);

    internal void ParseTemplate( ReadOnlySpan<char> template, TextWriter writer )
    {
        var buffer = new BufferManager( template );
        ParseTemplate( ref buffer, writer );
    }

    internal void ParseTemplate( TextReader reader, TextWriter writer )
    {
        var buffer = new BufferManager( reader, BufferSize );
        ParseTemplate( ref buffer, writer );
    }

    private void ParseTemplate( ref BufferManager buffer, TextWriter writer )
    {
        var state = new TemplateState(); // template state for this parsing session

        try
        {
            while ( true )
            {
                var span = buffer.CurrentSpan;
                var start = span.IndexOf( _tokenLeft );

                if ( start == -1 )
                {
                    // no token: write the text. unless this is the end of the template,
                    // keep back what could be the start of a delimiter

                    var textLength = buffer.IsCompleted ? span.Length : Math.Max( 0, span.Length - (_tokenLeft.Length - 1) );
                    WriteText( writer, span[..textLength], state );
                    buffer.Position += textLength;

                    if ( buffer.IsCompleted )
                        break;

                    buffer.Read( keepText: state.Frames.HasLoop );
                    continue;
                }

                WriteText( writer, span[..start], state );
                buffer.Position += start;

                var token = span[(start + _tokenLeft.Length)..];
                var tokenLength = IndexOfTokenEnd( token );

                if ( tokenLength == -1 )
                {
                    // incomplete token: read more, and scan it again from its start

                    if ( buffer.IsCompleted )
                        throw new TemplateException( "Missing right token delimiter." );

                    buffer.Read( keepText: state.Frames.HasLoop );
                    continue;
                }

                buffer.Position += _tokenLeft.Length + tokenLength + _tokenRight.Length;
                ProcessToken( token[..tokenLength], ref buffer, writer, state );
            }

            if ( state.Frames.Depth != 0 )
                throw new TemplateException( "Missing end if, end while, or end each.", state.Frames.Peek().Token.Id.ToString() );
        }
        catch ( TemplateException )
        {
            throw;
        }
        catch ( Exception ex )
        {
            throw new TemplateException( $"Error processing template at token {state.NextTokenId}.", ex );
        }
        finally
        {
            writer.Flush();
            buffer.Release();
        }
    }

    private static void WriteText( TextWriter writer, ReadOnlySpan<char> text, TemplateState state )
    {
        if ( !text.IsEmpty && state.Frames.IsTruthy )
            writer.Write( text );
    }

    private void ProcessToken( ReadOnlySpan<char> token, ref BufferManager buffer, TextWriter writer, TemplateState state )
    {
        state.CurrentPos = buffer.Position; // a loop continues from the end of its start token

        var tokenDefinition = TokenParser.ParseToken( token, state.NextTokenId++ );
        var tokenAction = TokenProcessor.ProcessToken( tokenDefinition, state, out var value );

        if ( tokenAction == TokenAction.ContinueLoop )
            buffer.Position = state.Frames.Peek().StartPos;
        else
            WriteTokenValue( writer, value, tokenAction, state );
    }

    private void WriteTokenValue( TextWriter writer, ReadOnlySpan<char> value, TokenAction tokenAction, TemplateState state, int recursionCount = 0 )
    {
        // infinite recursion guard

        if ( recursionCount++ == _maxTokenDepth )
            throw new TemplateException( "Recursion depth exceeded." );

        // quick outs

        switch ( tokenAction )
        {
            case TokenAction.Ignore:
                return;

            case TokenAction.Error:
                writer.Write( value );
                return;
        }

        // write the value, and process any nested tokens

        int start;

        while ( (start = value.IndexOfIgnoreEscaped( _tokenLeft )) != -1 )
        {
            WriteText( writer, value[..start], state );
            value = value[(start + _tokenLeft.Length)..];

            var tokenLength = IndexOfTokenEnd( value );

            if ( tokenLength == -1 )
                throw new TemplateException( "Missing right token delimiter." );

            var nestedToken = TokenParser.ParseToken( value[..tokenLength], state.NextTokenId++ );
            value = value[(tokenLength + _tokenRight.Length)..];

            var nestedAction = TokenProcessor.ProcessToken( nestedToken, state, out var nestedValue );

            if ( nestedAction != TokenAction.Ignore )
                WriteTokenValue( writer, nestedValue, nestedAction, state, recursionCount );
        }

        WriteText( writer, value, state );
    }

    // Finds the right delimiter that ends a token, ignoring quoted strings and nested tokens.
    // After a fat arrow the token is code, so character literals and nested braces are ignored too.

    private int IndexOfTokenEnd( ReadOnlySpan<char> span )
    {
        var isCode = false;
        var nestedLeft = _tokenLeft;
        var depth = 0;

        for ( var pos = 0; pos < span.Length; pos++ )
        {
            var offset = span[pos..].IndexOfAny( _tokenEndChars );

            if ( offset == -1 )
                break;

            pos += offset;
            var current = span[pos..];

            if ( current[0] == '"' )
            {
                pos = span.IndexOfClosingQuote( pos );
            }
            else if ( current[0] == '\'' )
            {
                if ( isCode )
                    pos += current.CharacterLiteralLength() - 1;
            }
            else if ( current.StartsWith( "=>" ) )
            {
                isCode = true;
                nestedLeft = _codeLeft;
            }
            else if ( current.StartsWith( nestedLeft ) )
            {
                depth++;
                pos += nestedLeft.Length - 1;
            }
            else if ( current.StartsWith( _tokenRight ) )
            {
                if ( depth-- == 0 )
                    return pos;

                pos += _tokenRight.Length - 1;
            }
        }

        return -1;
    }
}
