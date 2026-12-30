using System.Buffers;
using System.Runtime.CompilerServices;
using Hyperbee.Templating.Internal;

namespace Hyperbee.Templating.Core;

// Supplies template text either from a fixed span, or from a reader through one buffer.
//
// The buffer normally slides: text that was already processed is dropped to make room for the
// next read. A loop must be able to go back to its start, so while a loop is open (SetGrow) nothing
// is dropped, positions stay valid, and the buffer grows when it is full.

internal ref struct BufferManager
{
    private readonly ReadOnlySpan<char> _fixedSpan;
    private readonly int _bufferSize;

    private char[] _buffer;
    private int _capacity;
    private int _end; // end of the text in the buffer
    private int _position;
    private bool _grow;

    public BufferManager( int bufferSize )
    {
        _bufferSize = bufferSize;
    }

    public BufferManager( ReadOnlySpan<char> span )
    {
        _fixedSpan = span;
        IsFixed = true;
        IsCompleted = true;
    }

    public readonly bool IsFixed { get; }

    // True when there is no more text to read. The current span then holds all that remains.
    public bool IsCompleted { get; private set; }

    public readonly int CurrentPosition => _position;

    [MethodImpl( MethodImplOptions.AggressiveInlining )]
    public void AdvanceCurrentSpan( int advanceBy ) => _position += advanceBy;

    [MethodImpl( MethodImplOptions.AggressiveInlining )]
    public readonly ReadOnlySpan<char> GetCurrentSpan()
    {
        return IsFixed ? _fixedSpan[_position..] : _buffer.AsSpan( _position, _end - _position );
    }

    [MethodImpl( MethodImplOptions.AggressiveInlining )]
    public ReadOnlySpan<char> GetCurrentSpan( int advanceBy )
    {
        AdvanceCurrentSpan( advanceBy );
        return GetCurrentSpan();
    }

    public void SetGrow( bool grow )
    {
        if ( IsFixed )
            throw new InvalidOperationException( "Cannot set grow on a fixed span." );

        _grow = grow;
    }

    // Reads more text and returns everything from the current position.

    public ReadOnlySpan<char> ReadSpan( TextReader reader )
    {
        if ( IsCompleted )
            return GetCurrentSpan();

        if ( _buffer == null )
        {
            _capacity = _bufferSize;
            _buffer = ArrayPool<char>.Shared.Rent( _capacity );
        }

        if ( !_grow && _position > 0 )
        {
            _buffer.AsSpan( _position, _end - _position ).CopyTo( _buffer );
            _end -= _position;
            _position = 0;
        }

        if ( _end == _capacity )
            Grow();

        // a reader can return less than requested before it reaches the end; only zero means the end

        var read = reader.Read( _buffer.AsSpan( _end, _capacity - _end ) );

        if ( read == 0 )
            IsCompleted = true;

        _end += read;

        return GetCurrentSpan();
    }

    public void Position( int position )
    {
        ThrowIf.Negative( position, nameof( position ) );

        _position = position;
    }

    public void ReleaseBuffers()
    {
        if ( _buffer == null )
            return;

        ArrayPool<char>.Shared.Return( _buffer );

        _buffer = null;
        _position = 0;
        _end = 0;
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
