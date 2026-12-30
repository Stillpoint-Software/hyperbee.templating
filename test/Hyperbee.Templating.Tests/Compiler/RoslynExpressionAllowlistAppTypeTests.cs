using System;
using System.Collections.Generic;
using Hyperbee.Templating.Compiler;
using Hyperbee.Templating.Tests.TestSupport.App;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Compiler;

[TestClass]
public class RoslynExpressionAllowlistAppTypeTests
{
    private static readonly ExpressionAllowlist Allowlist = new( typeof( Money ), typeof( MoneyExtensions ), typeof( Box<> ) );

    // The app's types that are not on the list, to show that a refused expression is otherwise valid
    private static readonly ExpressionAllowlist WiderAllowlist = new(
        typeof( Money ), typeof( MoneyBase ), typeof( MoneyExtensions ), typeof( Vault ), typeof( VaultExtensions ), typeof( Box<> ),
        typeof( object ), typeof( Type ), typeof( System.Diagnostics.Process ), typeof( System.IO.FileInfo ), typeof( System.IO.FileSystemInfo ), typeof( System.Text.Json.JsonElement ),
        typeof( System.Reflection.Assembly ) );

    private static MemberDictionary CreateMembers() => new( new Dictionary<string, string> { ["price"] = "3" } );

    [TestMethod]
    [DataRow( "x => Money.Parse( x.price ).Amount", "3" )]
    [DataRow( "x => Hyperbee.Templating.Tests.TestSupport.App.Money.Parse( x.price )", "$3" )]
    [DataRow( "x => new Money( 2 ) + 5", "$7" )]
    [DataRow( "x => Money.Parse( x.price ).Twice()", "$6" )]
    [DataRow( "x => Money.Rates.Tax + (int) Money.Rounding.Down", "8" )]
    [DataRow( "x => new Box<Money>( 4 ).Value", "$4" )]
    // A result can be shown, but not used
    [DataRow( "x => new Money( 1 ).Vault", "vault" )]
    [DataRow( "x => new Money( 1 ).Json", "1" )]
    public void Should_run_expressions_with_allowed_app_types( string expression, string expected )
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
    // Other types of the app
    [DataRow( "x => new Vault().Open()", "App.Vault" )]
    [DataRow( "x => new Money( 1 ).Vault.Open()", "App.Vault" )]
    [DataRow( "x => new Money( 1 ).Crack()", "App.VaultExtensions" )]
    [DataRow( "x => ((Vault) new Money( 1 )).Open()", "App.Vault" )]
    // Inherited members belong to the type that declares them
    [DataRow( "x => new Money( 1 ).Secret()", "App.MoneyBase" )]
    [DataRow( "x => new Money( 1 ).GetType().Assembly", "System.Type|System.Object.GetType" )]
    // Type arguments
    [DataRow( "x => Money.Create<Vault>()", "App.Vault" )]
    [DataRow( "x => new Box<Vault>( null )", "App.Vault" )]
    [DataRow( "x => new Box<Box<Vault[]>>( null )", "App.Vault" )]
    // What the members of an allowed type return
    [DataRow( "x => new Money( 1 ).Process.Id", "System.Diagnostics.Process" )]
    [DataRow( "x => Money.Ledger.FullName", "System.IO.FileSystemInfo" )]
    [DataRow( "x => new Money( 1 ).Json.GetRawText()", "System.Text.Json.JsonElement" )]
    public void Should_refuse_what_an_app_type_leads_to( string expression, string expected )
    {
        // arrange
        var compiler = new RoslynTokenExpressionProvider();
        var members = CreateMembers();

        // act
        var wider = compiler.GetTokenExpression( expression, members, WiderAllowlist );

        // assert
        Assert.IsNotNull( wider );
        var ex = Assert.ThrowsExactly<ExpressionNotAllowedException>( () => compiler.GetTokenExpression( expression, members, Allowlist ) );
        Assert.MatchesRegex( expected, ex.Message );
    }

    [TestMethod]
    public void Should_not_reach_app_types_without_an_allowlist()
    {
        // arrange
        var compiler = new RoslynTokenExpressionProvider();

        // act and assert
        Assert.ThrowsExactly<TokenExpressionProviderException>( () =>
            compiler.GetTokenExpression( "x => Hyperbee.Templating.Tests.TestSupport.App.Money.Parse( x.price )", CreateMembers() ) );
    }
}
