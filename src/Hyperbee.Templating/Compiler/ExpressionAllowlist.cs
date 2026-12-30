using System.Collections;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Hyperbee.Templating.Text;

namespace Hyperbee.Templating.Compiler;

/// <summary>The types that template expressions may use, in addition to the built-in ones.</summary>
/// <remarks>
/// An expression can always use the C# keyword types, such as <c>string</c> and <c>int</c>, enums, and the
/// template's variables and registered methods. Every other type has to be on the list.
/// The list limits what an expression can call. It does not limit time or memory.
/// </remarks>
public sealed class ExpressionAllowlist : IEquatable<ExpressionAllowlist>
{
    private static readonly HashSet<Type> BuiltInTypes =
    [
        // The C# keyword types. Members of object are limited by BuiltInMembers.
        typeof( bool ), typeof( char ), typeof( string ),
        typeof( sbyte ), typeof( byte ), typeof( short ), typeof( ushort ),
        typeof( int ), typeof( uint ), typeof( long ), typeof( ulong ),
        typeof( float ), typeof( double ), typeof( decimal ),

        // Variables and registered methods
        typeof( IReadOnlyMemberDictionary ), typeof( IReadOnlyDictionary<,> ), typeof( IReadOnlyCollection<> ), typeof( KeyValuePair<,> ),

        // foreach
        typeof( IEnumerable ), typeof( IEnumerable<> ), typeof( IEnumerator ), typeof( IEnumerator<> ), typeof( IDisposable ),

        // Nullable values, tuples, and lambdas
        typeof( Nullable<> ),
        typeof( ValueTuple<,> ), typeof( ValueTuple<,,> ), typeof( ValueTuple<,,,> ),
        typeof( Action ), typeof( Action<> ), typeof( Action<,> ),
        typeof( Func<> ), typeof( Func<,> ), typeof( Func<,,> ), typeof( Func<,,,> ),

        // Types that the C# compiler uses for text, ranges, anonymous types, and switch expressions
        GetCompilerType( "DefaultInterpolatedStringHandler" ), typeof( ReadOnlySpan<> ),
        typeof( Index ), typeof( Range ), typeof( EqualityComparer<> ), typeof( SwitchExpressionException ),

        // Attributes that the C# compiler adds to the types it generates
        typeof( CompilerGeneratedAttribute ), typeof( TupleElementNamesAttribute ),
        GetCompilerType( "NullableAttribute" ), GetCompilerType( "NullableContextAttribute" ),
        typeof( DebuggerBrowsableAttribute ), typeof( DebuggerDisplayAttribute ), typeof( DebuggerHiddenAttribute )
    ];

    // Types with members that lead out of the list, such as object.GetType
    private static readonly Dictionary<Type, HashSet<string>> BuiltInMembers = new()
    {
        [typeof( object )] = [".ctor", nameof( Equals ), nameof( GetHashCode ), nameof( ReferenceEquals ), nameof( ToString )],
        [typeof( Array )] = [nameof( Array.Empty ), "get_Length", nameof( Array.Length )],
        [typeof( RuntimeHelpers )] = [nameof( RuntimeHelpers.GetSubArray ), nameof( RuntimeHelpers.InitializeArray )]
    };

    private readonly HashSet<Type> _types;
    private readonly int _hashCode;

    // The types that were added to the built-in ones
    internal IReadOnlyCollection<Type> Types => _types;

    /// <summary>Creates an allowlist.</summary>
    /// <param name="types">The types to allow. An open generic type, such as <c>typeof( List&lt;&gt; )</c>, allows every form of it.</param>
    public ExpressionAllowlist( params Type[] types )
    {
        _types = [.. types.Select( GetDefinition )];
        _hashCode = _types.Aggregate( 0, ( hash, type ) => hash ^ type.GetHashCode() );
    }

    /// <summary>Checks that an expression may use a type.</summary>
    /// <param name="type">The type. The element type of an array and the arguments of a generic type are checked too.</param>
    /// <exception cref="ExpressionNotAllowedException">The type is not on the list.</exception>
    public void Check( Type type )
    {
        if ( type.HasElementType )
        {
            Check( type.GetElementType()! );
            return;
        }

        if ( type.IsGenericParameter )
            return;

        if ( !IsListed( type ) && !BuiltInMembers.ContainsKey( type ) )
            throw new ExpressionNotAllowedException( $"The expression uses {type}, which is not an allowed type." );

        foreach ( var argument in type.GetGenericArguments() )
            Check( argument );
    }

    /// <summary>Checks that an expression may use a member of a type.</summary>
    /// <param name="type">The type that declares the member.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <exception cref="ExpressionNotAllowedException">The type or the member is not on the list.</exception>
    public void Check( Type type, string memberName )
    {
        if ( BuiltInMembers.TryGetValue( type, out var members ) && !IsListed( type ) )
        {
            if ( !members.Contains( memberName ) )
                throw new ExpressionNotAllowedException( $"The expression uses {type}.{memberName}, which is not allowed." );

            return;
        }

        if ( !type.HasElementType && !IsListed( type ) )
            throw new ExpressionNotAllowedException( $"The expression uses {type}.{memberName}, but {type} is not an allowed type." );

        Check( type );
    }

    private bool IsListed( Type type )
    {
        // An enum is only a number
        if ( type.IsEnum )
            return true;

        // An allowed type brings the types nested in it, such as the enumerator of a list
        for ( var current = GetDefinition( type ); current != null; current = current.DeclaringType )
        {
            if ( BuiltInTypes.Contains( current ) || _types.Contains( current ) )
                return true;
        }

        return false;
    }

    // Finds a type that the netstandard2.1 contract does not have. It is null on a runtime without it.
    private static Type GetCompilerType( string name ) => typeof( object ).Assembly.GetType( $"System.Runtime.CompilerServices.{name}" );

    private static Type GetDefinition( Type type ) => type.IsGenericType ? type.GetGenericTypeDefinition() : type;

    /// <inheritdoc />
    public bool Equals( ExpressionAllowlist other ) => other != null && _types.SetEquals( other._types );

    /// <inheritdoc />
    public override bool Equals( object obj ) => Equals( obj as ExpressionAllowlist );

    /// <inheritdoc />
    public override int GetHashCode() => _hashCode;
}

/// <summary>The exception for an expression that uses something the <see cref="ExpressionAllowlist"/> does not allow.</summary>
public sealed class ExpressionNotAllowedException( string message ) : Exception( message );
