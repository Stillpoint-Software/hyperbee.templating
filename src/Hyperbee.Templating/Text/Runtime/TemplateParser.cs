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

    public TemplateParser( TemplateOptions options )
    {
        options ??= new TemplateOptions();

        _maxTokenDepth = options.MaxTokenDepth;
        (_tokenLeft, _tokenRight) = options.TokenDelimiters();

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

                // write the text before the token

                var textLength = start >= 0 ? start : GetTextLength( span, buffer.IsCompleted );

                if ( state.Frames.IsTruthy )
                    writer.Write( span[..textLength] );

                buffer.Position += textLength;

                // find the token end

                var token = start >= 0 ? span[(start + _tokenLeft.Length)..] : default;
                var tokenLength = start >= 0 ? IndexOfTokenEnd( token ) : -1;

                if ( tokenLength >= 0 )
                {
                    buffer.Position += _tokenLeft.Length + tokenLength + _tokenRight.Length;
                    ProcessToken( token[..tokenLength], ref buffer, writer, state );
                    continue;
                }

                // no complete token: read more, and scan again from the current position

                if ( !buffer.IsCompleted )
                {
                    buffer.Read( keepText: state.Frames.HasLoop );
                    continue;
                }

                if ( start >= 0 )
                    throw new TemplateException( "Missing right token delimiter." );

                break;
            }

            if ( state.Frames.Depth != 0 )
                throw new TemplateException( "Missing end if, end while, or end each.", state.Frames.Peek().Token.Id );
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

    // unless the template is complete, keep back what could be the start of a delimiter

    private int GetTextLength( ReadOnlySpan<char> span, bool isCompleted )
    {
        return isCompleted ? span.Length : Math.Max( 0, span.Length - (_tokenLeft.Length - 1) );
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

        var start = value.IndexOfIgnoreEscaped( _tokenLeft );

        if ( start == -1 ) // token is literal
        {
            writer.Write( value );
            return;
        }

        // nested token processing
        do
        {
            // write any leading literal

            if ( start > 0 && state.Frames.IsTruthy )
                writer.Write( value[..start] );

            value = value[(start + _tokenLeft.Length)..];

            // find token end

            var stop = IndexOfTokenEnd( value );

            if ( stop == -1 )
                throw new TemplateException( "Missing right token delimiter." );

            var innerValue = value[..stop];
            value = value[(stop + _tokenRight.Length)..];

            // process token
            var innerToken = TokenParser.ParseToken( innerValue, state.NextTokenId++ );
            tokenAction = TokenProcessor.ProcessToken( innerToken, state, out var tokenValue );

            if ( tokenAction != TokenAction.Ignore )
                WriteTokenValue( writer, tokenValue, tokenAction, state, recursionCount );

            // find next token start

            start = !value.IsEmpty ? value.IndexOfIgnoreEscaped( _tokenLeft ) : -1;

            if ( start == -1 && !value.IsEmpty && state.Frames.IsTruthy )
                writer.Write( value );

        } while ( start != -1 );
    }

    // Finds the right delimiter that ends a token. Quoted strings, and delimiters that are nested in a
    // code expression, are ignored.

    private int IndexOfTokenEnd( ReadOnlySpan<char> span )
    {
        var depth = 0;
        var pos = 0;

        while ( true )
        {
            var offset = span[pos..].IndexOfAny( '"', _tokenLeft[0], _tokenRight[0] );

            if ( offset == -1 )
                return -1;

            pos += offset;
            var current = span[pos..];

            if ( current[0] == '"' )
            {
                var quotedLength = current.QuotedLength();

                if ( quotedLength == -1 )
                    return -1;

                pos += quotedLength;
            }
            else if ( current.StartsWith( _tokenLeft ) )
            {
                depth++;
                pos += _tokenLeft.Length;
            }
            else if ( current.StartsWith( _tokenRight ) )
            {
                if ( depth-- == 0 )
                    return pos;

                pos += _tokenRight.Length;
            }
            else
            {
                pos++;
            }
        }
    }
}
