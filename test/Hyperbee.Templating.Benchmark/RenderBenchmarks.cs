using BenchmarkDotNet.Attributes;
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Text;

namespace Hyperbee.Templating.Benchmark;

// Rendering cost of each template feature. Options are built once, and every expression is compiled
// during setup, so the results show the parsing engine alone.

public class RenderBenchmarks
{
    private const int Repeat = 100;

    private TemplateOptions _options = null!;
    private TemplateOptions _manyVariables = null!;

    private string _text = null!;
    private string _values = null!;
    private string _conditions = null!;
    private string _expressions = null!;
    private string _nestedValues = null!;
    private string _loop = null!;

    [GlobalSetup]
    public void Setup()
    {
        _options = new TemplateOptions()
            .AddVariable( "first", "hari" )
            .AddVariable( "last", "seldon" )
            .AddVariable( "full", "{{first}} {{last}}" )
            .AddVariable( "enabled", "true" )
            .AddVariable( "disabled", "false" )
            .AddVariable( "list", string.Join( ',', Enumerable.Range( 1, Repeat ) ) );

        _manyVariables = new TemplateOptions();

        for ( var i = 0; i < 500; i++ )
            _manyVariables.AddVariable( $"variable_{i}", "value" );

        _text = RepeatLine( "A line of plain text that has no tokens in it at all." ) + "{{first}}";
        _values = RepeatLine( "Dear {{first}} {{last}}, welcome to the foundation." );
        _conditions = RepeatLine( "{{if enabled}}shown{{else}}hidden{{/if}} {{if !disabled}}shown{{/if}}" );
        _expressions = RepeatLine( "Dear {{x => x.first.ToUpper()}}, welcome to the foundation." );
        _nestedValues = RepeatLine( "Dear {{full}}, welcome to the foundation." );
        _loop = "{{each n:x => x.list.Split( \",\" )}}Item {{n}} belongs to {{first}}.\n{{/each}}";

        Expressions();
        Loop();
    }

    [Benchmark]
    public string Text() => Template.Render( _text, _options );

    [Benchmark]
    public string TextFromReader() => Template.Render( new StringReader( _text ), _options );

    [Benchmark]
    public string Values() => Template.Render( _values, _options );

    [Benchmark]
    public string Conditions() => Template.Render( _conditions, _options );

    [Benchmark]
    public string Expressions() => Template.Render( _expressions, _options );

    [Benchmark]
    public string NestedValues() => Template.Render( _nestedValues, _options );

    [Benchmark]
    public string Loop() => Template.Render( _loop, _options );

    [Benchmark]
    public string ManyVariables() => Template.Render( "{{variable_1}}", _manyVariables );

    private static string RepeatLine( string line ) => string.Concat( Enumerable.Repeat( line + "\n", Repeat ) );
}
