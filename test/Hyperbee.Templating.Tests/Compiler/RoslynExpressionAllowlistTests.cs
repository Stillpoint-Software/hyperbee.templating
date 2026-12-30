using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Hyperbee.Templating.Compiler;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Compiler;

[TestClass]
public class RoslynExpressionAllowlistTests
{
    private static readonly ExpressionAllowlist Allowlist = new( typeof( Math ), typeof( DateTime ), typeof( Enumerable ), typeof( List<> ), typeof( StringBuilder ) );

    private static MemberDictionary CreateMembers() => new(
        new Dictionary<string, string> { ["name"] = "base", ["count"] = "3", ["list"] = "b,a,c" },
        new Dictionary<string, IMethodInvoker>
        {
            ["shout"] = new MethodInvoker( args => $"{args[0]}!" ),
            ["now"] = new MethodInvoker( _ => "later" ),
            ["thing"] = new MethodInvoker( _ => new Version( 1, 2 ) )
        } );

    [TestMethod]
    // Built in
    [DataRow( "x => x.name.ToUpper()", "BASE" )]
    [DataRow( "x => x[\"name\"] + x.count + 1 + 'c'", "base31c" )]
    [DataRow( "x => x.name + '-' + x.count", "base-3" )]
    [DataRow( "x => $\"{x.name}:{x.count<int>:000}:{1.5}\"", "base:003:1.5" )]
    [DataRow( "x => x.count<int> + 1 > 3 ? \"many\" : \"few\"", "many" )]
    [DataRow( "x => x.shout( x.name )", "base!" )]
    [DataRow( "x => x.now()", "later" )]
    [DataRow( "x => { var y = x; return y.name; }", "base" )]
    [DataRow( "x => { var text = \"\"; foreach ( var part in x.list.Split( ',' ) ) text += part; return text; }", "bac" )]
    [DataRow( "x => { foreach ( var pair in x ) if ( pair.Key == \"name\" ) return pair.Value; return null; }", "base" )]
    [DataRow( "x => string.Join( \"|\", x.name, x.count, x.list, x.name, x.count )", "base|3|b,a,c|base|3" )]
    [DataRow( "x => x.name switch { \"base\" => 1, \"other\" => 2, \"third\" => 3 }", "1" )]
    [DataRow( "x => x.name[1..3] + x.name[^1]", "ase" )]
    [DataRow( "x => { int? n = x.count<int>; return n.HasValue ? n.Value : 0; }", "3" )]
    [DataRow( "x => { var (a, b) = (x.name, 2); return a + b; }", "base2" )]
    [DataRow( "x => { string Twice( string s ) => s + s; return Twice( x.name ); }", "basebase" )]
    [DataRow( "x => { var numbers = new[] { 1, 2, 3, 4 }; var n = 0; foreach ( var i in numbers ) n += i; return n; }", "10" )]
    // On the list
    [DataRow( "x => Math.Max( x.count<int>, 10 )", "10" )]
    [DataRow( "x => new DateTime( 2026, 12, 30 ).AddDays( 1 ).Day", "31" )]
    [DataRow( "x => string.Join( \"\", x.list.Split( ',' ).Where( p => p != \"a\" ).Select( p => new { p } ).Select( p => p.p ) )", "bc" )]
    [DataRow( "x => { var n = 0; foreach ( var i in new List<int> { 1, 2 } ) n += i; return n; }", "3" )]
    [DataRow( "x => new StringBuilder().Append( x.name ).Append( 1 ).ToString()", "base1" )]
    public void Should_run_allowed_expressions( string expression, string expected )
    {
        // arrange
        var compiler = new RoslynTokenExpressionProvider();
        var members = CreateMembers();

        // act
        var result = compiler.GetTokenExpression( expression, members, Allowlist )( members );

        // assert
        Assert.AreEqual( expected, FormattableString.Invariant( $"{result}" ) );
    }

    [TestMethod]
    // Names
    [DataRow( "x => System.IO.File.ReadAllText( \"secret\" )", "System.IO.File" )]
    [DataRow( "x => global::System.IO.File.ReadAllText( \"secret\" )", "System.IO.File" )]
    [DataRow( "x => Environment.GetEnvironmentVariable( \"PATH\" )", "System.Environment" )]
    [DataRow( "x => Environment.MachineName", "System.Environment" )]
    [DataRow( "x => string.Empty + Environment.NewLine", "System.Environment" )]
    // Reflection
    [DataRow( "x => typeof( string ).Assembly", "System.Type" )]
    [DataRow( "x => typeof( System.IO.File )", "System.Type" )]
    [DataRow( "x => x.name.GetType()", "System.Object.GetType" )]
    [DataRow( "x => 5.GetType()", "System.Object.GetType" )]
    [DataRow( "x => new { x }.GetType()", "System.Object.GetType" )]
    [DataRow( "x => ((object) x)?.GetType().Assembly", "System.Object.GetType" )]
    [DataRow( "x => Type.GetType( \"System.IO.File\" )", "System.Type" )]
    [DataRow( "x => Activator.CreateInstance( typeof( Random ) )", "System.Type" )]
    [DataRow( "x => { Func<string> f = x.name.ToUpper; return f.Method; }", "Delegate" )]
    [DataRow( "x => { Func<string> f = x.name.ToUpper; return f.DynamicInvoke( null ); }", "Delegate" )]
    [DataRow( "x => __reftype( __makeref( x ) )", "System.Type" )]
    [DataRow( "x => { Expression<Func<int>> e = () => 1; return e.Compile()(); }", "System.Type" )]
    // Dynamic
    [DataRow( "x => { dynamic d = x.name; return d.GetType(); }", "System.Type" )]
    [DataRow( "x => { dynamic d = x.name; return d.Length; }", "System.Type" )]
    // Delegates and method groups
    [DataRow( "x => { Func<string, string> read = System.IO.File.ReadAllText; return read( \"secret\" ); }", "System.IO.File" )]
    [DataRow( "x => x.list.Split( ',' ).Select( System.IO.File.ReadAllText ).First()", "System.IO.File" )]
    [DataRow( "x => x.list.Split( ',' ).Select( p => System.IO.File.ReadAllText( p ) ).First()", "System.IO.File" )]
    [DataRow( "x => (Func<string, string>) Environment.GetEnvironmentVariable", "System.Environment" )]
    // Extension methods, operators, and conversions
    [DataRow( "x => x.name.AsSpan().Length", "System.MemoryExtensions" )]
    [DataRow( "x => new DateTime( 2026, 1, 2 ) - new DateTime( 2026, 1, 1 ) + TimeSpan.FromDays( 1 )", "System.TimeSpan" )]
    [DataRow( "x => { DateTimeOffset d = new DateTime( 2026, 1, 1 ); return 1; }", "System.DateTimeOffset" )]
    // Constructors, fields, and initializers
    [DataRow( "x => new Random()", "System.Random" )]
    [DataRow( "x => new System.IO.FileInfo( \"secret\" ) { IsReadOnly = true }", "System.IO.FileInfo" )]
    [DataRow( "x => new System.Threading.Thread( () => { } )", "System.Threading" )]
    [DataRow( "x => Guid.Empty", "System.Guid" )]
    [DataRow( "x => throw new Exception()", "System.Exception" )]
    // Generic type arguments
    [DataRow( "x => new List<System.IO.FileInfo>()", "System.IO.FileInfo" )]
    [DataRow( "x => new List<List<System.IO.FileInfo[]>>()", "System.IO.FileInfo" )]
    [DataRow( "x => Enumerable.Empty<System.IO.FileInfo>()", "System.IO.FileInfo" )]
    [DataRow( "x => { T Make<T>() where T : new() => new T(); return Make<Random>(); }", "System.Random|System.Activator" )]
    // Calls the compiler makes
    [DataRow( "x => { lock ( x ) { return 1; } }", "System.Threading.Monitor" )]
    [DataRow( "x => { using ( new System.IO.MemoryStream() ) { return 1; } }", "System.IO.MemoryStream" )]
    [DataRow( "x => { async System.Threading.Tasks.Task F() { await System.Threading.Tasks.Task.Delay( 1 ); } F(); return 1; }", "System.Runtime.CompilerServices|System.Threading.Tasks" )]
    [DataRow( "x => { try { return 1 / (x.count<int> - 3); } catch ( Exception e ) { return e.StackTrace; } }", "System.Exception" )]
    // Results of registered methods
    [DataRow( "x => ((Version) x.thing()).Major", "System.Version" )]
    [DataRow( "x => x.thing().GetType()", "System.Object.GetType" )]
    // The dictionary behind the template
    [DataRow( "x => { ((MemberDictionary) x).Add( \"name\", \"changed\" ); return 1; }", "Hyperbee.Templating.Text.MemberDictionary" )]
    // Native code and private members
    [DataRow( "x => { [System.Runtime.InteropServices.DllImport( \"kernel32\" )] static extern int GetCurrentProcessId(); return GetCurrentProcessId(); }", "native code" )]
    [DataRow( "x => { [System.Runtime.CompilerServices.UnsafeAccessor( System.Runtime.CompilerServices.UnsafeAccessorKind.Method, Name = \"get_Methods\" )] static extern object Get( MemberDictionary m ); return Get( null ); }", "UnsafeAccessorAttribute" )]
    [DataRow( "x => System.Runtime.CompilerServices.Unsafe.As<string>( x )", "Unsafe" )]
    [DataRow( "x => System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject( null )", "GetUninitializedObject" )]
    // Text that leaves the lambda expression
    [DataRow( "x => 1; System.IO.File.Delete( \"secret\" )", "single lambda" )]
    [DataRow( "x => 1, other = y => 2", "single lambda" )]
    [DataRow( "x => 1; return expr( members ); } } [System.Runtime.InteropServices.StructLayout( System.Runtime.InteropServices.LayoutKind.Explicit )] struct Overlap { [System.Runtime.InteropServices.FieldOffset( 0 )] public string A; [System.Runtime.InteropServices.FieldOffset( 0 )] public int[] B; } static class Rest { static object Invoke( IReadOnlyMemberDictionary members ) { TokenExpression expr = x => 2", "single lambda" )]
    public void Should_refuse_expressions_that_leave_the_allowlist( string expression, string expected )
    {
        // arrange
        var compiler = new RoslynTokenExpressionProvider();
        var members = CreateMembers();

        // act: it compiles, and is cached, without an allowlist
        var unrestricted = compiler.GetTokenExpression( expression, members );

        // assert
        Assert.IsNotNull( unrestricted );
        var ex = Assert.ThrowsExactly<ExpressionNotAllowedException>( () => compiler.GetTokenExpression( expression, members, Allowlist ) );
        Assert.MatchesRegex( expected, ex.Message );
    }

    [TestMethod]
    [DataRow( "x => { dynamic d = x.name; return d.Length; }", "Microsoft.CSharp.RuntimeBinder" )]
    [DataRow( "x => { Expression<Func<int>> e = () => 1; return e.Compile()(); }", "System.Linq.Expressions" )]
    public void Should_refuse_dynamic_and_expression_trees_when_type_is_allowed( string expression, string expected )
    {
        // arrange
        var compiler = new RoslynTokenExpressionProvider();
        var allowlist = new ExpressionAllowlist( typeof( Type ) );

        // act
        var ex = Assert.ThrowsExactly<ExpressionNotAllowedException>( () => compiler.GetTokenExpression( expression, CreateMembers(), allowlist ) );

        // assert
        Assert.MatchesRegex( expected, ex.Message );
    }

    [TestMethod]
    public void Should_name_what_is_not_allowed()
    {
        // arrange
        var compiler = new RoslynTokenExpressionProvider();

        // act
        var ex = Assert.ThrowsExactly<ExpressionNotAllowedException>( () =>
            compiler.GetTokenExpression( "x => System.IO.File.ReadAllText( \"secret\" )", CreateMembers(), Allowlist ) );

        // assert
        Assert.AreEqual( "The expression uses System.IO.File.ReadAllText, but System.IO.File is not an allowed type.", ex.Message );
    }

    [TestMethod]
    public void Should_not_share_cached_expressions_between_allowlists()
    {
        // arrange
        const string expression = "x => Math.Max( 1, 2 )";

        var compiler = new RoslynTokenExpressionProvider();
        var members = CreateMembers();

        // act
        var allowed = compiler.GetTokenExpression( expression, members, new ExpressionAllowlist( typeof( Math ) ) );
        var allowedAgain = compiler.GetTokenExpression( expression, members, new ExpressionAllowlist( typeof( Math ) ) );

        // assert
        Assert.AreSame( allowed, allowedAgain );
        Assert.ThrowsExactly<ExpressionNotAllowedException>( () => compiler.GetTokenExpression( expression, members, new ExpressionAllowlist() ) );
    }
}
