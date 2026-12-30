using System.Collections.Generic;
using Hyperbee.Collections;
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Text;

[TestClass]
public class TemplateParserLinkedDictionaryTests
{
    [TestMethod]
    public void Should_resolve_conditional_nested_tokens_with_custom_source()
    {
        // arrange

        const string template = "hello {{name}}.";

        var source = new LinkedDictionary<string, string>();

        source.Push( new Dictionary<string, string>
        {
            ["name"] = "{{first}} {{last_condition}}",
            ["first"] = "not-hari",
            ["last"] = "seldon",
            ["last_upper"] = "{{x=>x.last.ToUpper()}}",
        } );

        source.Push( new Dictionary<string, string>
        {
            ["first"] = "hari", // new scope masks definition
            ["last_condition"] = "{{if upper}}{{last_upper}}{{else}}{{last}}{{/if}}",
            ["upper"] = "True"
        } );

        var options = new TemplateOptions( source );

        // act

        var result = Template.Render( template, options );

        // assert

        var expected = template.Replace( "{{name}}", "hari SELDON" );

        Assert.AreEqual( expected, result );
    }

    [TestMethod]
    public void Should_render_same_result_from_copied_source()
    {
        // arrange

        const string template = "{{address}} {{log}}";

        var source = new LinkedDictionary<string, string>();

        source.Push( "defaults", new Dictionary<string, string>
        {
            ["address"] = "{{host}}:5432",
            ["host"] = "localhost",
            ["log"] = "info"
        } );

        source.Push( "production", new Dictionary<string, string>
        {
            ["host"] = "db.internal"
        } );

        source.Push( "machine", new Dictionary<string, string>
        {
            ["log"] = "debug"
        } );

        var copy = new LinkedDictionary<string, string>( source );

        // act

        var sourceResult = Template.Render( template, new TemplateOptions( source ) );
        var copyResult = Template.Render( template, new TemplateOptions( copy ) );

        // assert

        Assert.AreEqual( "db.internal:5432 debug", sourceResult );
        Assert.AreEqual( sourceResult, copyResult );
    }
}
