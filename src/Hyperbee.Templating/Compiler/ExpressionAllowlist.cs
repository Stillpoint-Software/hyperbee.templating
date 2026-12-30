using System.Collections;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Hyperbee.Templating.Internal;
using Hyperbee.Templating.Text;

namespace Hyperbee.Templating.Compiler;

/// <summary>The types that template expressions may use, in addition to the built-in ones.</summary>
/// <remarks>
/// An expression can always use the C# keyword types, such as <c>string</c> and <c>int</c>, enums, and the
/// template's variables and registered methods. Every other type has to be on the list, or be
/// allowed by the callback. Types that could get around the allowlist, such as reflection, are
/// always refused.
/// The list limits what an expression can call. It does not limit time or memory.
/// </remarks>
public sealed class ExpressionAllowlist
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

    // Members of types that are not allowed as a whole. object.GetType, for one, leads to reflection.
    private static readonly Dictionary<Type, HashSet<string>> BuiltInMembers = new()
    {
        [typeof( object )] = [".ctor", nameof( Equals ), nameof( GetHashCode ), nameof( ReferenceEquals ), nameof( ToString )],
        [typeof( Array )] = [nameof( Array.Empty ), "get_Length", nameof( Array.Length )],
        [typeof( RuntimeHelpers )] = [nameof( RuntimeHelpers.GetSubArray ), nameof( RuntimeHelpers.InitializeArray )]
    };

    // Types that can use other types without naming them, so no allowlist could hold with them

    private static readonly HashSet<Type> RefusedTypes =
    [
        typeof( object ), typeof( Activator ), typeof( AppDomain ), typeof( Delegate ), typeof( MulticastDelegate ),
        typeof( RuntimeTypeHandle ), typeof( RuntimeMethodHandle ), typeof( RuntimeFieldHandle ), typeof( TypeDescriptor )
    ];

    private static readonly string[] RefusedNamespaces =
    [
        "System.Reflection", "System.Dynamic", "System.Linq.Expressions", "Microsoft.CSharp", "Microsoft.CodeAnalysis",
        "System.Runtime.CompilerServices", "System.Runtime.InteropServices", "System.Runtime.Loader",
        "Hyperbee.XS", "Hyperbee.Templating.Provider.XS"
    ];

    // Each list and each callback has one allowlist, so that options created for every render share
    // what was compiled before. The allowlist of a callback goes away with the callback.

    private static readonly ConcurrentDictionary<HashSet<Type>, ExpressionAllowlist> ListAllowlists = new( HashSet<Type>.CreateSetComparer() );
    private static readonly ConditionalWeakTable<Func<Type, bool>, ExpressionAllowlist> CallbackAllowlists = new();

    private readonly Func<Type, bool> _isAllowed;
    private readonly ConcurrentDictionary<Type, bool> _answers = new();

    // The assemblies whose types an expression can name
    internal IReadOnlyCollection<Assembly> Assemblies { get; }

    // The namespaces whose types an expression can use by their short names
    internal IReadOnlyCollection<string> Namespaces { get; }

    private ExpressionAllowlist( Func<Type, bool> isAllowed, IEnumerable<Assembly> assemblies, IEnumerable<string> namespaces )
    {
        _isAllowed = isAllowed;
        Assemblies = [.. assemblies.Distinct()];
        Namespaces = [.. namespaces.Where( name => !string.IsNullOrEmpty( name ) ).Distinct()];
    }

    /// <summary>Gets the allowlist for a list of types.</summary>
    /// <param name="types">The types to allow. An open generic type, such as <c>typeof( List&lt;&gt; )</c>, allows every form of it.</param>
    /// <returns>The allowlist. The same types always give the same one.</returns>
    /// <exception cref="ArgumentException">A type could get around the allowlist.</exception>
    public static ExpressionAllowlist Create( params Type[] types )
    {
        var definitions = types.Select( GetDefinition ).ToHashSet();

        if ( definitions.FirstOrDefault( IsRefused ) is { } refused )
            throw new ArgumentException( $"{refused} cannot be allowed, because it could be used to get around the allowlist.", nameof( types ) );

        return ListAllowlists.GetOrAdd( definitions, static set => new ExpressionAllowlist(
            type => Includes( set, type ),
            set.Select( type => type.Assembly ),
            set.Select( type => type.Namespace ) ) );
    }

    /// <summary>Gets the allowlist for a callback.</summary>
    /// <remarks>
    /// The callback is asked once for each type, and the answer is kept. Renders that run at the same
    /// time can ask about the same type at once, and share the first answer. It gets the definition of
    /// a generic type, and is not asked about types that are always allowed or always refused.
    /// Use the same callback for every render, because each new one compiles its expressions again.
    /// A C# expression can name the types of the callback's assembly and of those that it references.
    /// </remarks>
    /// <param name="isAllowed">Returns whether expressions may use a type. A type is refused when it throws.</param>
    /// <returns>The allowlist. The same callback always gives the same one.</returns>
    public static ExpressionAllowlist Create( Func<Type, bool> isAllowed )
    {
        ThrowIf.Null( isAllowed );

        return CallbackAllowlists.GetValue( isAllowed, static callback => new ExpressionAllowlist( callback, [callback.Method.Module.Assembly], [] ) );
    }

    /// <summary>Checks that an expression may use a type.</summary>
    /// <param name="type">The type. The element type of an array and the arguments of a generic type are checked too.</param>
    /// <exception cref="ExpressionNotAllowedException">The type is not allowed.</exception>
    public void Check( Type type )
    {
        if ( type.HasElementType )
        {
            Check( type.GetElementType()! );
            return;
        }

        if ( type.IsGenericParameter )
            return;

        if ( !BuiltInMembers.ContainsKey( type ) && !IsAllowed( type ) )
            throw new ExpressionNotAllowedException( $"The expression uses {type}, which is not an allowed type." );

        foreach ( var argument in type.GetGenericArguments() )
            Check( argument );
    }

    /// <summary>Checks that an expression may use a member of a type.</summary>
    /// <param name="type">The type that declares the member.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <exception cref="ExpressionNotAllowedException">The type or the member is not allowed.</exception>
    public void Check( Type type, string memberName )
    {
        if ( BuiltInMembers.TryGetValue( type, out var members ) && members.Contains( memberName ) )
            return;

        if ( !type.HasElementType && !IsAllowed( type ) )
            throw new ExpressionNotAllowedException( $"The expression uses {type}.{memberName}, but {type} is not an allowed type." );

        Check( type );
    }

    private bool IsAllowed( Type type )
    {
        type = GetDefinition( type );

        // An enum is only a number
        if ( type.IsEnum || Includes( BuiltInTypes, type ) )
            return true;

        return !IsRefused( type ) && _answers.GetOrAdd( type, Ask );
    }

    private bool Ask( Type type )
    {
        try
        {
            return _isAllowed( type );
        }
        catch ( Exception ex )
        {
            throw new ExpressionNotAllowedException( $"The expression uses {type}, and the check whether it is allowed failed.", ex );
        }
    }

    private static bool IsRefused( Type type ) =>
        Includes( RefusedTypes, type ) ||
        typeof( MemberInfo ).IsAssignableFrom( type ) || // Type is one, and so is the internal type behind typeof
        type.Assembly == typeof( ExpressionAllowlist ).Assembly ||
        type.Namespace is { } name && RefusedNamespaces.Any( refused => name == refused || name.StartsWith( $"{refused}.", StringComparison.Ordinal ) );

    // A type brings the types nested in it, such as the enumerator of a list
    private static bool Includes( HashSet<Type> types, Type type )
    {
        for ( var current = type; current != null; current = current.DeclaringType )
        {
            if ( types.Contains( current ) )
                return true;
        }

        return false;
    }

    // Finds a type that the netstandard2.1 contract does not have. It is null on a runtime without it.
    private static Type GetCompilerType( string name ) => typeof( object ).Assembly.GetType( $"System.Runtime.CompilerServices.{name}" );

    private static Type GetDefinition( Type type ) => type.IsGenericType ? type.GetGenericTypeDefinition() : type;
}

/// <summary>The exception for an expression that uses something the <see cref="ExpressionAllowlist"/> does not allow.</summary>
public sealed class ExpressionNotAllowedException( string message, Exception innerException = null ) : Exception( message, innerException );
