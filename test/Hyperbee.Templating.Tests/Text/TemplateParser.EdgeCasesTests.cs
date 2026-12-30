using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Text
{
    [TestClass]
    public class TemplateParserEdgeCasesTests
    {
        [TestMethod]
        public void Should_handle_empty_template()
        {
            // arrange
            const string template = "";

            // act
            var result = Template.Render( template, default );

            // assert
            Assert.AreEqual( template, result );
        }

        [TestMethod]
        public void Should_handle_whitespace_template()
        {
            // arrange
            const string template = "   ";

            // act
            var result = Template.Render( template, default );

            // assert
            Assert.AreEqual( template, result );
        }

        [TestMethod]
        public void Should_handle_invalid_token_syntax()
        {
            // arrange
            const string template = "hello {{name";

            // act & assert
            Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, default ) );
        }

        [TestMethod]
        [DataRow( "{{if yes}}tail" )]
        [DataRow( "{{if yes}}{{yes}}" )]
        [DataRow( "{{if no}}tail" )]
        [DataRow( "{{if no}}a{{else}}tail" )]
        [DataRow( "{{each n:x => x.list.Split( ',' )}}{{n}} tail" )]
        [DataRow( "{{while no}}tail" )]
        [DataRow( "{{if yes}}{{if yes}}a{{/if}}tail" )]
        public void Should_throw_when_block_is_not_closed( string template )
        {
            // arrange
            var options = new TemplateOptions()
                .AddVariable( "yes", "yes" )
                .AddVariable( "no", "no" )
                .AddVariable( "list", "1,2" );

            // act & assert
            Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, options ) );
        }

        [TestMethod]
        public void Should_throw_on_else_without_if()
        {
            // arrange
            const string template = "{{else}}hello{{/if}}";

            // act & assert
            Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, default ) );
        }

        [TestMethod]
        public void Should_throw_on_endif_without_if()
        {
            // arrange
            const string template = "hello{{/if}}";

            // act & assert
            Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, default ) );
        }

        [TestMethod]
        public void Should_throw_on_endwhile_without_while()
        {
            // arrange
            const string template = "hello{{/while}}";

            // act & assert
            Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, default ) );
        }

        [TestMethod]
        public void Should_throw_on_endeach_without_each()
        {
            // arrange
            const string template = "hello{{/each}}";

            // act & assert
            Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, default ) );
        }

        [TestMethod]
        public void Should_throw_on_invalid_if_identifier()
        {
            // arrange
            const string template = "{{if 123invalid}}hello{{/if}}";

            // act & assert
            Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, default ) );
        }

        [TestMethod]
        [DataRow( "{{if}}a{{/if}}" )]
        [DataRow( "{{while}}a{{/while}}" )]
        [DataRow( "{{if name}}a{{else b}}c{{/if}}" )]
        [DataRow( "{{if name}}a{{/if b}}" )]
        [DataRow( "{{while no}}a{{/while b}}" )]
        [DataRow( "{{each n:x => x.name.Split( ',' )}}a{{/each b}}" )]
        [DataRow( "{{each name}}a{{/each}}" )]
        [DataRow( "{{each n:x => x.missing.Split( ',' )}}a{{/each}}" )]
        [DataRow( "{{if x => x.missing}}a{{/if}}" )]
        [DataRow( "{{value:{{x => x.missing}}}}" )]
        [DataRow( "{{not a name}}" )]
        [DataRow( "{{if name}}a{{else}}b{{else}}c{{/if}}" )]
        public void Should_throw_on_invalid_statement( string template )
        {
            // arrange
            var options = new TemplateOptions()
                .AddVariable( "name", "me" )
                .AddVariable( "no", "no" );

            // act & assert
            Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, options ) );
        }

        [TestMethod]
        [DataRow( "{{iffy}} {{elsewhere}} {{whiled}} {{eachone}}" )]
        public void Should_allow_names_that_start_with_a_keyword( string template )
        {
            // arrange
            var options = new TemplateOptions()
                .AddVariable( "iffy", "1" )
                .AddVariable( "elsewhere", "2" )
                .AddVariable( "whiled", "3" )
                .AddVariable( "eachone", "4" );

            // act
            var result = Template.Render( template, options );

            // assert
            Assert.AreEqual( "1 2 3 4", result );
        }

        [TestMethod]
        public void Should_not_replace_escaped_tokens_in_values()
        {
            // arrange
            var options = new TemplateOptions()
                .AddVariable( "value", "\\{{name}} {{name}}" )
                .AddVariable( "name", "me" );

            // act
            var result = Template.Render( "{{value}}", options );

            // assert
            Assert.AreEqual( "\\{{name}} me", result );
        }

        [TestMethod]
        public void Should_throw_on_bang_with_expression()
        {
            // arrange
            const string template = "{{if !x => x.val}}hello{{/if}}";
            var options = new TemplateOptions().AddVariable( "val", "true" );

            // act & assert
            Assert.ThrowsExactly<TemplateException>( () => Template.Render( template, options ) );
        }

        [TestMethod]
        public void Should_report_error_for_malformed_expression()
        {
            // arrange
            const string template = "{{x => ???}}";

            // act
            var result = Template.Render( template, default );

            // assert - produces error token output
            Assert.Contains( "Error", result, $"Expected error output, got: {result}" );
        }

        [TestMethod]
        public void Should_report_error_for_missing_method()
        {
            // arrange
            const string template = "{{x => x.NoSuchMethod()}}";

            // act
            var result = Template.Render( template, default );

            // assert - produces error token output
            Assert.Contains( "Error", result, $"Expected error output, got: {result}" );
        }
    }
}
