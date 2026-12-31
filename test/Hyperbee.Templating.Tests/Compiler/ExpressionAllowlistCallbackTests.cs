using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Hyperbee.Templating.Compiler;
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Provider.XS.Compiler;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Compiler;

[TestClass]
public class ExpressionAllowlistCallbackTests
{
    private static ITokenExpressionProvider CreateProvider( bool useXs ) =>
        useXs ? new XsTokenExpressionProvider() : new RoslynTokenExpressionProvider();

    private static MemberDictionary CreateMembers() => new(
        new Dictionary<string, string> { ["name"] = "base", ["list"] = "b,a,c" } );

    [TestMethod]
    [DataRow( false )]
    [DataRow( true )]
    public void Should_ask_once_for_each_type( bool useXs )
    {
        // arrange
        var asked = new ConcurrentQueue<Type>();
        var provider = CreateProvider( useXs );
        var members = CreateMembers();
        var allowlist = ExpressionAllowlist.Create( type =>
        {
            asked.Enqueue( type );
            return type == typeof( Math ) || type == typeof( List<> );
        } );

        // act
        provider.GetTokenExpression( "x => Math.Max( 1, 2 )", members, allowlist );
        provider.GetTokenExpression( "x => Math.Min( 1, 2 )", members, allowlist );
        provider.GetTokenExpression( "x => new List<int>().Count + x.name.Length", members, allowlist );
        provider.GetTokenExpression( "x => new List<string>().Count", members, allowlist );

        for ( var i = 0; i < 2; i++ )
            Assert.ThrowsExactly<ExpressionNotAllowedException>( () => provider.GetTokenExpression( "x => Environment.MachineName", members, allowlist ) );

        // assert
        CollectionAssert.AreEquivalent( new[] { typeof( Math ), typeof( List<> ), typeof( Environment ) }, asked.ToArray() );
    }

    [TestMethod]
    public void Should_name_types_of_the_callbacks_assembly()
    {
        // arrange
        var members = CreateMembers();
        var allowlist = ExpressionAllowlist.Create( type => type.Name == "Money" );

        // act
        var result = new RoslynTokenExpressionProvider().GetTokenExpression(
            "x => Hyperbee.Templating.Tests.TestSupport.App.Money.Parse( \"3\" )", members, allowlist )( members );

        // assert
        Assert.AreEqual( "$3", $"{result}" );
    }

    [TestMethod]
    [DataRow( false )]
    [DataRow( true )]
    public void Should_refuse_a_type_when_the_callback_throws( bool useXs )
    {
        // arrange
        var fails = true;
        var provider = CreateProvider( useXs );
        var members = CreateMembers();
        var allowlist = ExpressionAllowlist.Create( _ => fails ? throw new InvalidOperationException( "broken" ) : true );

        // act and assert
        var ex = Assert.ThrowsExactly<ExpressionNotAllowedException>( () => provider.GetTokenExpression( "x => Math.Max( 1, 2 )", members, allowlist ) );
        Assert.IsInstanceOfType<InvalidOperationException>( ex.InnerException );

        // a failure is not an answer, so the next render asks again
        fails = false;
        Assert.AreEqual( 2, provider.GetTokenExpression( "x => Math.Max( 1, 2 )", members, allowlist )( members ) );
    }

    [TestMethod]
    // Reflection
    [DataRow( false, "x => typeof( string ).Assembly" )]
    [DataRow( false, "x => x.name.GetType()" )]
    [DataRow( false, "x => Type.GetType( \"System.IO.File\" )" )]
    [DataRow( false, "x => Activator.CreateInstance<Random>()" )]
    [DataRow( false, "x => AppDomain.CurrentDomain" )]
    [DataRow( false, "x => { Func<string> f = x.name.ToUpper; return f.Method; }" )]
    [DataRow( false, "x => { Func<string> f = x.name.ToUpper; return f.DynamicInvoke( null ); }" )]
    [DataRow( false, "x => TypeDescriptor.GetProperties( x.name ).Count" )]
    // Dynamic code
    [DataRow( false, "x => { dynamic d = x.name; return d.Length; }" )]
    [DataRow( false, "x => { Expression<Func<int>> e = () => 1; return e.Compile()(); }" )]
    // Native code and unchecked casts
    [DataRow( false, "x => { [System.Runtime.InteropServices.DllImport( \"kernel32\" )] static extern int GetCurrentProcessId(); return GetCurrentProcessId(); }" )]
    [DataRow( false, "x => { [System.Runtime.CompilerServices.UnsafeAccessor( System.Runtime.CompilerServices.UnsafeAccessorKind.Method, Name = \"get_Methods\" )] static extern object Get( MemberDictionary m ); return Get( null ); }" )]
    [DataRow( false, "x => System.Runtime.CompilerServices.Unsafe.As<string>( x )" )]
    [DataRow( false, "x => System.Runtime.InteropServices.Marshal.AllocHGlobal( 1 )" )]
    // A template inside the template, without an allowlist
    [DataRow( false, "x => Template.Render( \"{{y => 1}}\", new Hyperbee.Templating.Configure.TemplateOptions() )" )]
    // XS
    [DataRow( true, "x => typeof( string )" )]
    [DataRow( true, "x => x.name.GetType()" )]
    [DataRow( true, "x => Type.GetType( \"System.IO.File\" )" )]
    [DataRow( true, "x => Activator.CreateInstance( typeof( Random ) )" )]
    [DataRow( true, "x => AppDomain.CurrentDomain" )]
    public void Should_refuse_ways_around_the_allowlist_whatever_the_callback_returns( bool useXs, string expression )
    {
        // arrange
        var provider = CreateProvider( useXs );
        var members = CreateMembers();
        var allowlist = ExpressionAllowlist.Create( _ => true );

        // act and assert: anything else is allowed
        Assert.AreEqual( Environment.MachineName, provider.GetTokenExpression( "x => Environment.MachineName", members, allowlist )( members ) );
        Assert.ThrowsExactly<ExpressionNotAllowedException>( () => provider.GetTokenExpression( expression, members, allowlist ) );
    }

    [TestMethod]
    [DataRow( typeof( Type ) )]
    [DataRow( typeof( object ) )]
    [DataRow( typeof( Activator ) )]
    [DataRow( typeof( System.ComponentModel.TypeDescriptor ) )]
    [DataRow( typeof( System.Reflection.MethodInfo ) )]
    [DataRow( typeof( TemplateOptions ) )]
    public void Should_refuse_to_list_a_type_that_gets_around_the_allowlist( Type type )
    {
        Assert.ThrowsExactly<ArgumentException>( () => ExpressionAllowlist.Create( typeof( Math ), type ) );
    }

    [TestMethod]
    [DataRow( false )]
    [DataRow( true )]
    public void Should_share_expressions_when_new_options_use_the_same_callback( bool useXs )
    {
        // arrange
        const string expression = "x => Math.Max( 1, 2 )";

        var provider = CreateProvider( useXs );
        var members = CreateMembers();

        // act
        var expressions = Enumerable.Range( 0, 3 )
            .Select( _ => new TemplateOptions().RestrictExpressions( type => type == typeof( Math ) ).ExpressionAllowlist )
            .Select( allowlist => provider.GetTokenExpression( expression, members, allowlist ) )
            .ToArray();

        // assert
        Assert.AreSame( expressions[0], expressions[1] );
        Assert.AreSame( expressions[0], expressions[2] );
    }

    [TestMethod]
    [DataRow( false )]
    [DataRow( true )]
    public void Should_release_the_expressions_of_a_callback_that_is_gone( bool useXs )
    {
        // arrange
        var provider = CreateProvider( useXs );

        // act: each render has a callback of its own
        var references = Enumerable.Range( 0, 5 ).SelectMany( i => RenderWithNewCallback( provider, i ) ).ToArray();

        for ( var i = 0; i < 20 && references.Any( reference => reference.IsAlive ); i++ )
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        // assert
        Assert.IsFalse( references.Any( reference => reference.IsAlive ) );
        GC.KeepAlive( provider );
    }

    [MethodImpl( MethodImplOptions.NoInlining )]
    private static WeakReference[] RenderWithNewCallback( ITokenExpressionProvider provider, int id )
    {
        var allowlist = ExpressionAllowlist.Create( type => type == typeof( Math ) && id >= 0 );
        var members = CreateMembers();
        var expression = provider.GetTokenExpression( "x => Math.Max( 1, 2 )", members, allowlist );

        Assert.AreEqual( 2, expression( members ) );

        return [new WeakReference( allowlist ), new WeakReference( expression )];
    }

    [TestMethod]
    [DataRow( false )]
    [DataRow( true )]
    public async Task Should_give_every_concurrent_render_the_same_answer( bool useXs )
    {
        // arrange: the callback changes its mind after the first answer
        const int count = 16;

        var calls = 0;
        var provider = CreateProvider( useXs );
        var allowlist = ExpressionAllowlist.Create( type => type == typeof( Math ) && Interlocked.Increment( ref calls ) == 1 );
        using var start = new Barrier( count );

        // act
        var tasks = Enumerable.Range( 0, count ).Select( i => Task.Factory.StartNew( () =>
        {
            var members = CreateMembers();
            start.SignalAndWait();

            try
            {
                return provider.GetTokenExpression( $"x => Math.Max( {i}, 0 )", members, allowlist )( members ) is int;
            }
            catch ( ExpressionNotAllowedException )
            {
                return false;
            }
        }, TaskCreationOptions.LongRunning ) );

        var results = await Task.WhenAll( tasks );

        // assert
        Assert.HasCount( 1, results.Distinct() );
    }
}
