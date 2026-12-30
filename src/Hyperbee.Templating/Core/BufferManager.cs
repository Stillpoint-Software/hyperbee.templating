using System.Buffers;

namespace Hyperbee.Templating.Core;

// Supplies template text either from a fixed span, or from a reader through one pooled buffer.

internal ref struct BufferManager
{
    private readonly ReadOnlySpan<char> _fixedSpan;
    private readonly TextReader _reader;

    private char[] _buffer;
    private int _capacity; // the pool can return an array that is larger than requested
    private int _end; // end of the text in the buffer

    public BufferManager( ReadOnlySpan<char> span )
    {
        _fixedSpan = span;
        IsCompleted = true;
    }

    public BufferManager( TextReader reader, int bufferSize )
    {
        _reader = reader;
        _capacity = bufferSize;
        _buffer = ArrayPool<char>.Shared.Rent( bufferSize );
    }

    // True when there is no more text to read. The current span then holds all that remains.
    public bool IsCompleted { get; private set; }

    public int Position { get; set; }

    public readonly ReadOnlySpan<char> CurrentSpan => _buffer == null
        ? _fixedSpan[Position..]
        : _buffer.AsSpan( Position, _end - Position );

    // Reads more text after the current span. Text before the current position is dropped to make
    // room, unless it is kept so that a loop can go back to its start.

    public void Read( bool keepText )
    {
        if ( !keepText && Position > 0 )
        {
            CurrentSpan.CopyTo( _buffer );
            _end -= Position;
            Position = 0;
        }

        if ( _end == _capacity )
            Grow();

        // a reader can return less than requested before it reaches the end; only zero means the end

        var read = _reader.Read( _buffer, _end, _capacity - _end );

        IsCompleted = read == 0;
        _end += read;
    }

    public void Release()
    {
        if ( _buffer != null )
            ArrayPool<char>.Shared.Return( _buffer );

        this = default;
    }

    private void Grow()
    {
        _capacity = checked(_capacity * 2);

        var buffer = ArrayPool<char>.Shared.Rent( _capacity );
        _buffer.AsSpan( 0, _end ).CopyTo( buffer );

        ArrayPool<char>.Shared.Return( _buffer );
        _buffer = buffer;
    }
}
