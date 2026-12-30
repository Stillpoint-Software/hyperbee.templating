using System.ComponentModel;
using System.Reflection;
using Hyperbee.Templating.Compiler;
using Hyperbee.Templating.Core;
using Hyperbee.Templating.Internal;
using Hyperbee.Templating.Text;
using Hyperbee.Templating.Text.Runtime;

namespace Hyperbee.Templating.Configure;

/// <summary>Configuration options for template rendering, including variables, methods, and expression providers.</summary>
public class TemplateOptions
{
    /// <summary>Creates a new <see cref="TemplateOptions"/> instance.</summary>
    /// <returns>A new default options instance.</returns>
    public static TemplateOptions Create() => new();

    public IDictionary<string, IMethodInvoker> Methods { get; }
    public IDictionary<string, string> Variables { get; init; }

    public TokenStyle TokenStyle { get; set; } = TokenStyle.Default;
    public KeyValidator Validator { get; set; } = KeyHelper.ValidateKey;

    public bool IgnoreMissingTokens { get; set; }
    public bool SubstituteEnvironmentVariables { get; set; }
    public int MaxTokenDepth { get; set; } = 20;

    public ITokenExpressionProvider TokenExpressionProvider { get; set; } = new RoslynTokenExpressionProvider();
    public ExpressionAllowlist ExpressionAllowlist { get; set; }
    public Action<TemplateParser, TemplateEventArgs> TokenHandler { get; set; } = null;

    public TemplateOptions()
        : this( null )
    {
    }

    public TemplateOptions( IDictionary<string, string> variables )
    {
        Methods = new Dictionary<string, IMethodInvoker>( StringComparer.OrdinalIgnoreCase );
        Variables = variables ?? new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
    }

    public TemplateOptions AddVariable( string key, string value )
    {
        Variables[key] = value;
        return this;
    }

    public TemplateOptions AddVariables( IEnumerable<KeyValuePair<string, string>> variables )
    {
        foreach ( var (key, value) in variables )
        {
            if ( string.IsNullOrWhiteSpace( key ) || value == null )
                continue;

            Variables.Add( key, value );
        }

        return this;
    }

    public TemplateOptions AddVariables( object variableObject )
    {
        const BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.InvokeMethod | BindingFlags.IgnoreCase;

        ThrowIf.Null( variableObject );

        var type = variableObject.GetType();

        foreach ( var member in type.GetMembers( bindingFlags ) )
        {
            object value;

            switch ( member.MemberType )
            {
                case MemberTypes.Property:
                    value = ((PropertyInfo) member).GetValue( variableObject, null );
                    break;
                case MemberTypes.Field:
                    value = ((FieldInfo) member).GetValue( variableObject );
                    break;
                default:
                    continue;
            }

            var valueType = value?.GetType();

            if ( valueType != null && (valueType.IsPrimitive || valueType == typeof( string )) )
                AddVariable( member.Name, value.ToString() );
        }

        return this;
    }

    public MethodBuilder AddMethod( string name ) => new( name, this );

    /// <summary>Limits template expressions to the built-in types and the given ones.</summary>
    /// <remarks>
    /// Only the C# keyword types, the template's variables, and the registered methods are built in.
    /// An expression that uses anything else, or that does not compile, stops the render with a
    /// <see cref="TemplateException"/>, also when missing tokens are ignored.
    /// </remarks>
    /// <param name="allowedTypes">The other types that expressions may use, such as <c>typeof( Math )</c>.</param>
    /// <returns>These options.</returns>
    public TemplateOptions RestrictExpressions( params Type[] allowedTypes )
    {
        ExpressionAllowlist = ExpressionAllowlist.Create( allowedTypes );
        return this;
    }

    /// <summary>Limits template expressions to the built-in types and those that a callback allows.</summary>
    /// <remarks>Use the same callback for every render. See <see cref="Compiler.ExpressionAllowlist.Create(Func{Type, bool})"/>.</remarks>
    /// <param name="isAllowed">Returns whether expressions may use a type. It is asked once for each type.</param>
    /// <returns>These options.</returns>
    public TemplateOptions RestrictExpressions( Func<Type, bool> isAllowed )
    {
        ExpressionAllowlist = ExpressionAllowlist.Create( isAllowed );
        return this;
    }

    public TemplateOptions SetIgnoreMissingTokens( bool ignoreMissingTokens )
    {
        IgnoreMissingTokens = ignoreMissingTokens;
        return this;
    }

    public TemplateOptions SetMaxTokenDepth( int maxTokenDepth )
    {
        MaxTokenDepth = maxTokenDepth;
        return this;
    }

    public TemplateOptions SetSubstituteEnvironmentVariables( bool substituteEnvironmentVariables )
    {
        SubstituteEnvironmentVariables = substituteEnvironmentVariables;
        return this;
    }

    public TemplateOptions SetTokenExpressionProvider( ITokenExpressionProvider expressionProvider )
    {
        TokenExpressionProvider = expressionProvider;
        return this;
    }

    public TemplateOptions SetTokenHandler( Action<TemplateParser, TemplateEventArgs> tokenHandler )
    {
        TokenHandler = tokenHandler;
        return this;
    }

    public TemplateOptions SetTokenStyle( TokenStyle tokenStyle )
    {
        TokenStyle = tokenStyle;
        return this;
    }

    public TemplateOptions SetValidator( KeyValidator validator )
    {
        Validator = validator;
        return this;
    }

    public (string TokenLeft, string TokenRight) TokenDelimiters()
    {
        string tokenLeft;
        string tokenRight;

        switch ( TokenStyle )
        {
            case TokenStyle.Default:
            case TokenStyle.DoubleBrace:
                tokenLeft = "{{";
                tokenRight = "}}";
                break;
            case TokenStyle.SingleBrace:
                tokenLeft = "{";
                tokenRight = "}";
                break;
            case TokenStyle.PoundBrace:
                tokenLeft = "#{";
                tokenRight = "}";
                break;
            case TokenStyle.DollarBrace:
                tokenLeft = "${";
                tokenRight = "}";
                break;
            default:
                throw new InvalidEnumArgumentException( nameof( TokenStyle ), (int) TokenStyle, typeof( TokenStyle ) );
        }

        return (tokenLeft, tokenRight);
    }
}
