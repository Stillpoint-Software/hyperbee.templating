using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace Hyperbee.Templating.Tests.TestSupport.App;

// Stands in for the types of an application that uses the library.

public class MoneyBase
{
    public string Secret() => "secret";
}

public class Money( decimal amount ) : MoneyBase
{
    public static readonly FileInfo Ledger = new( "ledger" );

    public decimal Amount { get; } = amount;
    public JsonElement Json => JsonSerializer.SerializeToElement( Amount );
    public Process Process => Process.GetCurrentProcess();
    public Vault Vault => new();

    public static Money Parse( string text ) => new( decimal.Parse( text ) );
    public static T Create<T>() where T : new() => new();
    public static implicit operator Money( int amount ) => new( amount );
    public static explicit operator Vault( Money money ) => new();
    public static Money operator +( Money left, Money right ) => new( left.Amount + right.Amount );

    public override string ToString() => $"${Amount}";

    public enum Rounding { Up, Down }

    public static class Rates
    {
        public static int Tax => 7;
    }
}

public class Vault
{
    public string Open() => "open";
    public override string ToString() => "vault";
}

public static class MoneyExtensions
{
    public static Money Twice( this Money money ) => money + money;
}

public static class VaultExtensions
{
    public static string Crack( this Money money ) => money.Vault.Open();
}

public class Box<T>( T value )
{
    public T Value { get; } = value;
}
