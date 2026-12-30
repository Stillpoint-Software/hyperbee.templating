namespace Hyperbee.Templating.Core;

internal static class ReadOnlySpanExtensions
{
    // IndexOf that ignores escaped characters

    public static int IndexOfIgnoreEscaped( this ReadOnlySpan<char> span, ReadOnlySpan<char> value )
    {
        for ( var pos = 0; pos < span.Length; pos++ )
        {
            var offset = span[pos..].IndexOfAny( '\\', value[0] );

            if ( offset == -1 )
                break;

            pos += offset;

            if ( span[pos] == '\\' )
                pos++; // ignore the escaped character
            else if ( span[pos..].StartsWith( value ) )
                return pos;
        }

        return -1;
    }

    // IndexOf that ignores quoted strings

    public static int IndexOfIgnoreQuoted( this ReadOnlySpan<char> span, ReadOnlySpan<char> value )
    {
        for ( var pos = 0; pos < span.Length; pos++ )
        {
            var offset = span[pos..].IndexOfAny( '"', value[0] );

            if ( offset == -1 )
                break;

            pos += offset;

            if ( span[pos] == '"' )
                pos = span.IndexOfClosingQuote( pos );
            else if ( span[pos..].StartsWith( value ) )
                return pos;
        }

        return -1;
    }

    // Finds the quote that closes the string opened at `start`. An unclosed string ends with the span.

    public static int IndexOfClosingQuote( this ReadOnlySpan<char> span, int start )
    {
        for ( var pos = start + 1; pos < span.Length; pos++ )
        {
            if ( span[pos] == '\\' )
                pos++; // ignore the escaped character
            else if ( span[pos] == '"' )
                return pos;
        }

        return span.Length;
    }
}
