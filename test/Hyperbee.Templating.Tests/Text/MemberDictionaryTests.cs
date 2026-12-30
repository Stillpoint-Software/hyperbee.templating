using System;
using System.Collections.Generic;
using System.Linq;
using Hyperbee.Templating.Compiler;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Text;

[TestClass]
public class MemberDictionaryTests
{
    [TestMethod]
    public void Should_add_and_remove_values()
    {
        // arrange
        var members = new MemberDictionary();

        // act
        members.Add( "first", "1" );
        members.Add( new KeyValuePair<string, string>( "second", "2" ) );
        members["third"] = "3";

        // assert
        Assert.AreEqual( 3, members.Count );
        Assert.AreEqual( "1", members["FIRST"] );
        Assert.IsTrue( members.ContainsKey( "second" ) );
        Assert.IsTrue( members.TryGetValue( "third", out var third ) );
        Assert.AreEqual( "3", third );

        Assert.IsTrue( members.Remove( "second" ) );
        Assert.IsFalse( members.Remove( "second" ) );
        CollectionAssert.AreEquivalent( new[] { "first", "third" }, members.Keys.ToArray() );
        CollectionAssert.AreEquivalent( new[] { "1", "3" }, members.Values.ToArray() );
    }

    [TestMethod]
    public void Should_skip_null_values_and_blank_names_when_adding_a_collection()
    {
        // arrange
        var members = new MemberDictionary();

        // act
        members.Add( new Dictionary<string, string>
        {
            ["name"] = "me",
            ["empty"] = null,
            [" "] = "blank"
        } );

        // assert
        Assert.AreEqual( "name", members.Single().Key );
    }

    [TestMethod]
    [DataRow( "" )]
    [DataRow( "1st" )]
    [DataRow( "a-b" )]
    [DataRow( "a.b" )]
    [DataRow( "a[" )]
    [DataRow( "a[x]" )]
    [DataRow( "a[1" )]
    [DataRow( "a[1]b" )]
    public void Should_reject_invalid_names( string name )
    {
        Assert.ThrowsExactly<ArgumentException>( () => new MemberDictionary().Add( name, "value" ) );
        Assert.ThrowsExactly<ArgumentException>( () => new MemberDictionary( new Dictionary<string, string> { [name] = "value" } ) );
    }

    [TestMethod]
    [DataRow( "a" )]
    [DataRow( "a_1" )]
    [DataRow( "a[0]" )]
    [DataRow( "a[12]" )]
    public void Should_accept_valid_names( string name )
    {
        var members = new MemberDictionary( new Dictionary<string, string> { [name] = "value" } );

        Assert.AreEqual( "value", members[name] );
    }

    [TestMethod]
    public void Should_convert_values()
    {
        var members = new MemberDictionary( new Dictionary<string, string> { ["number"] = "42", ["flag"] = "true" } );

        Assert.AreEqual( 42, members.GetValueAs<int>( "number" ) );
        Assert.IsTrue( members.GetValueAs<bool>( "flag" ) );
        Assert.ThrowsExactly<KeyNotFoundException>( () => members.GetValueAs<int>( "missing" ) );
    }

    [TestMethod]
    public void Should_invoke_methods()
    {
        // arrange
        var methods = new Dictionary<string, IMethodInvoker>
        {
            ["Join"] = new MethodInvoker( args => string.Join( "-", args ) )
        };

        var members = new MemberDictionary( new Dictionary<string, string>(), methods );

        // act & assert
        Assert.AreEqual( "a-b", members.Invoke( "Join", "a", "b" ) );
        Assert.ThrowsExactly<MissingMethodException>( () => members.Invoke( "Missing" ) );
    }
}
