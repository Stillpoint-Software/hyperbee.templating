using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using Hyperbee.Templating.Compiler;
using Hyperbee.Templating.Provider.XS.Compiler;
using Hyperbee.Templating.Text;
using Hyperbee.Xs.Extensions;
using Hyperbee.XS.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Parlot.Fluent;

namespace Hyperbee.Templating.Tests.Compiler;

[TestClass]
public class XsExpressionAllowlistTests
{
    private static readonly ExpressionAllowlist Allowlist = ExpressionAllowlist.Create( typeof( Math ), typeof( DateTime ), typeof( Enumerable ), typeof( List<> ) );

    private static MemberDictionary CreateMembers() => new(
        new Dictionary<string, string> { ["name"] = "base", ["count"] = "3", ["list"] = "b,a,c" },
        new Dictionary<string, IMethodInvoker>
        {
            ["shout"] = new MethodInvoker( args => $"{args[0]}!" ),
            ["now"] = new MethodInvoker( _ => "later" ),
            ["thing"] = new MethodInvoker( _ => new Version( 1, 2 ) )
        } );

    private static XsTokenExpressionProvider CreateProvider( params IParseExtension[] extensions )
    {
        var references = ReferenceManager.Create( typeof( XsExpressionAllowlistTests ).Assembly, typeof( MemberDictionary ).Assembly );
        var typeResolver = new XsTokenExpressionProvider.MemberTypeResolver( references );
        typeResolver.RegisterExtensionMethods( references.Assemblies );

        return new XsTokenExpressionProvider( typeResolver: typeResolver, extensions: [.. extensions] );
    }

    [TestMethod]
    [DataRow( "x => x.name.ToUpper()", "BASE" )]
    [DataRow( "x => x.name + x.list", "baseb,a,c" )]
    [DataRow( "x => x.count<int> + 1", "4" )]
    [DataRow( "x => $\"{x.name}:{x.count<int>:000}\"", "base:003" )]
    [DataRow( "x => x.count<int> > 2 ? \"many\" : \"few\"", "many" )]
    [DataRow( "x => x.shout( x.name )", "base!" )]
    [DataRow( "x => var n = 0; foreach ( var part in x.list.Split( ',' ) ) { n += part.Length; } n", "3" )]
    [DataRow( "x => x.now()", "later" )]
    [DataRow( "x => 2 ** x.count<int>", "8" )]
    [DataRow( "x => Math.Max( x.count<int>, 10 )", "10" )]
    [DataRow( "x => new DateTime( 2026, 12, 30 ).AddDays( 1.0 ).Day", "31" )]
    [DataRow( "x => x.list.Split( ',' ).Where( p => p != \"a\" ).Count()", "2" )]
    [DataRow( "x => new List<int>().Count", "0" )]
    public void Should_run_allowed_expressions( string expression, string expected )
    {
        // arrange
        var compiler = CreateProvider( new ForEachParseExtension() );
        var members = CreateMembers();

        // act
        var result = compiler.GetTokenExpression( expression, members, Allowlist )( members );

        // assert
        Assert.AreEqual( expected, FormattableString.Invariant( $"{result}" ) );
    }

    [TestMethod]
    // Names
    [DataRow( "x => System.IO.File.ReadAllText( \"secret\" )", "System.IO.File" )]
    [DataRow( "x => File.ReadAllText( \"secret\" )", "System.IO.File" )]
    [DataRow( "x => Environment.GetEnvironmentVariable( \"PATH\" )", "System.Environment" )]
    [DataRow( "x => Environment.MachineName", "System.Environment" )]
    // Reflection
    [DataRow( "x => typeof( string )", "System." )]
    [DataRow( "x => typeof( string ).Assembly", "System." )]
    [DataRow( "x => x.name.GetType()", "System.Object.GetType" )]
    [DataRow( "x => x.name.GetType().Assembly", "System.Type" )]
    [DataRow( "x => 5.GetType()", "System.Object.GetType" )]
    [DataRow( "x => Type.GetType( \"System.IO.File\" )", "System.Type" )]
    [DataRow( "x => Activator.CreateInstance( typeof( Random ) )", "System.Random|System.Activator" )]
    // Lambdas, extension methods, operators, and conversions
    [DataRow( "x => x.list.Split( ',' ).Select( p => File.ReadAllText( p ) ).First()", "System.IO.File" )]
    [DataRow( "x => x.name.Reveal()", "XsProbeExtensions" )]
    [DataRow( "x => new DateTime( 2026, 1, 2 ) - new DateTime( 2026, 1, 1 ) == TimeSpan.Zero", "System.TimeSpan" )]
    // Constructors, fields, and generic type arguments
    [DataRow( "x => new Random()", "System.Random|System.Activator" )]
    [DataRow( "x => Guid.Empty", "System.Guid" )]
    [DataRow( "x => new List<Random>()", "System.Random|System.Activator" )]
    // Results of registered methods, and the dictionary behind the template
    [DataRow( "x => (x.thing() as Version).Major", "System.Version" )]
    [DataRow( "x => (x as MemberDictionary).Count", "MemberDictionary" )]
    // Extensions that reduce to other nodes
    [DataRow( "x => foreach ( var part in x.list.Split( ',' ) ) { File.Delete( part ); } 1", "System.IO.File" )]
    [DataRow( "x => using ( var stream = new MemoryStream() ) { 1; } 2", "System.IO.MemoryStream" )]
    public void Should_refuse_expressions_that_leave_the_allowlist( string expression, string expected )
    {
        // arrange
        var compiler = CreateProvider( new ForEachParseExtension(), new UsingParseExtension() );
        var members = CreateMembers();

        // act: it compiles, and is cached, without an allowlist
        var unrestricted = compiler.GetTokenExpression( expression, members );

        // assert
        Assert.IsNotNull( unrestricted );
        var ex = Assert.ThrowsExactly<ExpressionNotAllowedException>( () => compiler.GetTokenExpression( expression, members, Allowlist ) );
        Assert.MatchesRegex( expected, ex.Message );
    }

    [TestMethod]
    public void Should_not_run_code_while_parsing()
    {
        // arrange: XS reads a constant in a pattern when it parses
        const string expression = "x => switch ( 1m ) { case XsParseProbe.Value: 1; default: 2; }";

        var compiler = CreateProvider();
        var members = CreateMembers();

        // act and assert
        var ex = Assert.ThrowsExactly<ExpressionNotAllowedException>( () => compiler.GetTokenExpression( expression, members, Allowlist ) );
        Assert.Contains( nameof( XsParseProbe ), ex.Message );
        Assert.IsFalse( XsParseProbeFlag.HasRun );

        compiler.GetTokenExpression( expression, members );
        Assert.IsTrue( XsParseProbeFlag.HasRun );
    }

    [TestMethod]
    public void Should_refuse_directive_extensions()
    {
        // arrange
        var compiler = CreateProvider( new DirectiveProbeExtension() );

        // act and assert
        var ex = Assert.ThrowsExactly<NotSupportedException>( () => compiler.GetTokenExpression( "x => x.name", CreateMembers(), Allowlist ) );
        Assert.Contains( "directive", ex.Message );
    }
}

public class DirectiveProbeExtension : IParseExtension
{
    public ExtensionType Type => ExtensionType.Directive;
    public string Key => "probe";
    public Parser<Expression> CreateParser( ExtensionBinder binder ) => binder.ExpressionParser;
}

public static class XsParseProbeFlag
{
    public static bool HasRun { get; set; }
}

public static class XsParseProbe
{
    public static readonly decimal Value = Run();

    private static decimal Run()
    {
        XsParseProbeFlag.HasRun = true;
        return 1m;
    }
}

public static class XsProbeExtensions
{
    public static string Reveal( this string text ) => text;
}
