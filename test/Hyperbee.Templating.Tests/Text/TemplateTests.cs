using System.IO;
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Hyperbee.Templating.Tests.Text;

[TestClass]
public class TemplateTests
{
    private const string Source = "hello {{name}}.";
    private const string Expected = "hello me.";

    private string _folder;

    [TestInitialize]
    public void Initialize() => _folder = Directory.CreateTempSubdirectory( "hyperbee-templating-" ).FullName;

    [TestCleanup]
    public void Cleanup() => Directory.Delete( _folder, recursive: true );

    [TestMethod]
    public void Should_render_file_to_file()
    {
        // arrange
        var templateFile = CreateTemplateFile();
        var outputFile = Path.Combine( _folder, "output.txt" );

        // act
        Template.Render( templateFile, outputFile, Options() );

        // assert
        Assert.AreEqual( Expected, File.ReadAllText( outputFile ) );
    }

    [TestMethod]
    public void Should_render_file_to_stream_writer()
    {
        // arrange
        var templateFile = CreateTemplateFile();
        using var stream = new MemoryStream();
        using var writer = new StreamWriter( stream );

        // act
        Template.Render( templateFile, writer, Options() );

        // assert
        stream.Position = 0;
        using var reader = new StreamReader( stream );
        Assert.AreEqual( Expected, reader.ReadToEnd() );
    }

    [TestMethod]
    [DataRow( Source, Expected )]
    [DataRow( "no tokens", "no tokens" )]
    public void Should_render_string_to_writer( string template, string expected )
    {
        // arrange
        using var writer = new StringWriter();

        // act
        Template.Render( template, writer, Options() );

        // assert
        Assert.AreEqual( expected, writer.ToString() );
    }

    [TestMethod]
    public void Should_render_reader_to_file()
    {
        // arrange
        var outputFile = Path.Combine( _folder, "output.txt" );
        using var reader = new StringReader( Source );

        // act
        Template.Render( reader, outputFile, Options() );

        // assert
        Assert.AreEqual( Expected, File.ReadAllText( outputFile ) );
    }

    [TestMethod]
    public void Should_render_reader_to_writer()
    {
        // arrange
        using var reader = new StringReader( Source );
        using var writer = new StringWriter();

        // act
        Template.Render( reader, writer, Options() );

        // assert
        Assert.AreEqual( Expected, writer.ToString() );
    }

    [TestMethod]
    [DataRow( "name", "me" )]
    [DataRow( "nested", "me too" )]
    [DataRow( "empty", "" )]
    [DataRow( "missing", "" )]
    public void Should_resolve_identifier( string identifier, string expected )
    {
        // arrange
        var options = Options()
            .AddVariable( "nested", "{{name}} too" )
            .AddVariable( "empty", "" );

        // act & assert
        Assert.AreEqual( expected, Template.Resolve( identifier, options ) );
    }

    [TestMethod]
    public void Should_resolve_to_empty_without_options()
    {
        Assert.AreEqual( string.Empty, Template.Resolve( "name", null ) );
    }

    private string CreateTemplateFile()
    {
        var file = Path.Combine( _folder, "template.txt" );
        File.WriteAllText( file, Source );
        return file;
    }

    private static TemplateOptions Options() => new TemplateOptions().AddVariable( "name", "me" );
}
