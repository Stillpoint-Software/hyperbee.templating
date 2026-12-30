using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Hyperbee.Templating.Compiler;
using Hyperbee.Templating.Text;
using Hyperbee.XS;
using Hyperbee.XS.Core;
using static System.Linq.Expressions.Expression;

namespace Hyperbee.Templating.Provider.XS.Compiler;

public delegate TokenExpression CompileLambda( Expression<TokenExpression> lambda );

public sealed class XsTokenExpressionProvider : ITokenExpressionProvider
{
    private readonly ConcurrentDictionary<string, TokenExpression> TokenExpressions = new();
    private readonly ConditionalWeakTable<ExpressionAllowlist, ConcurrentDictionary<string, TokenExpression>> AllowlistExpressions = new();
    private readonly CompileLambda _compile;
    private readonly TypeResolver _typeResolver;
    private readonly List<IParseExtension> _extensions;
    private readonly XsParser _xsParser;

    public XsTokenExpressionProvider(
        CompileLambda compile = null,
        TypeResolver typeResolver = null,
        List<IParseExtension> extensions = null )
    {
        _compile = compile ?? (lambda => lambda.Compile());
        _typeResolver = typeResolver ?? new MemberTypeResolver( ReferenceManager.Create() );
        _extensions = extensions ?? [];
        _xsParser = CreateParser( _typeResolver );
    }

    public TokenExpression GetTokenExpression( string codeExpression, MemberDictionary members )
    {
        return TokenExpressions.GetOrAdd(
            codeExpression,
            static ( code, provider ) => provider._compile( ParseLambda( provider._xsParser, code ) ),
            this );
    }

    public TokenExpression GetTokenExpression( string codeExpression, MemberDictionary members, ExpressionAllowlist allowlist )
    {
        return AllowlistExpressions.GetOrCreateValue( allowlist ).GetOrAdd(
            codeExpression,
            static ( code, args ) => args.provider.CompileAllowed( code, args.allowlist ),
            (provider: this, allowlist) );
    }

    [MethodImpl( MethodImplOptions.AggressiveInlining )]
    public void Reset()
    {
        TokenExpressions.Clear();
        AllowlistExpressions.Clear();
    }

    private XsParser CreateParser( TypeResolver typeResolver ) =>
        new( new XsConfig( typeResolver ) { Extensions = _extensions } );

    // Checks the expression twice. The resolver refuses type names while parsing, because XS already
    // evaluates constants then. The visitor checks every member in the parsed tree, including those
    // that the expression uses without naming their type.

    private TokenExpression CompileAllowed( string codeExpression, ExpressionAllowlist allowlist )
    {
        if ( _extensions.Exists( extension => extension.Type.HasFlag( ExtensionType.Directive ) ) )
            throw new NotSupportedException( "An expression allowlist cannot be used with XS directive extensions, because they run while an expression is parsed." );

        var typeResolver = new AllowlistTypeResolver( _typeResolver, allowlist );

        try
        {
            var lambda = ParseLambda( CreateParser( typeResolver ), codeExpression );
            return _compile( (Expression<TokenExpression>) new AllowlistVisitor( allowlist ).Visit( lambda ) );
        }
        catch ( SyntaxException ) when ( typeResolver.Refusal != null )
        {
            throw typeResolver.Refusal;
        }
    }

    private static Expression<TokenExpression> ParseLambda( XsParser parser, ReadOnlySpan<char> codeExpression )
    {
        var start = codeExpression.IndexOf( "=>" );
        var argument = codeExpression[..start].Trim().ToString();
        var body = codeExpression[(start + 2)..].Trim().ToString();

        var codeParameter = Parameter( typeof( IReadOnlyMemberDictionary ), argument );

        var expression = ParseBody( parser, body, codeParameter );
        var expressionBody = expression as BlockExpression;

        var lambdaParameter = Parameter( typeof( IReadOnlyMemberDictionary ) );

        // create a new block expression assigning the parameter to the argument
        var expressions = new List<Expression> { Assign( codeParameter, lambdaParameter ) };
        if ( expressionBody == null )
            expressions.Add( expression );
        else
            expressions.AddRange( expressionBody.Expressions );

        return Lambda<TokenExpression>(
            Convert(
                Block(
                    expressionBody?.Variables,
                    expressions
                ),
                typeof( object )
            ),
            lambdaParameter );
    }

    // XS ends a statement with ';'. A template expression such as {{ x => x.name }} may leave it out,
    // so a body that does not parse is tried again with one added. The new line keeps the ';' out of
    // a trailing comment. When neither parses, the error is the one for the body as it was written.

    private static Expression ParseBody( XsParser parser, string body, ParameterExpression codeParameter )
    {
        try
        {
            return Parse( parser, body, codeParameter );
        }
        catch ( SyntaxException )
        {
            try
            {
                return Parse( parser, body + "\n;", codeParameter );
            }
            catch ( SyntaxException )
            {
                // report the first error
            }

            throw;
        }
    }

    private static Expression Parse( XsParser parser, string body, ParameterExpression codeParameter )
    {
        var scope = new ParseScope();
        scope.EnterScope( FrameType.Method );

        try
        {
            scope.Variables.Add( codeParameter.Name, codeParameter );

            return parser.Parse( body, scope: scope );
        }
        finally
        {
            scope.ExitScope();
        }
    }

    public class MemberTypeResolver : TypeResolver
    {
        private static readonly MethodInfo MemberInvoke = typeof( IReadOnlyMemberDictionary )
            .GetMethod( nameof( IReadOnlyMemberDictionary.Invoke ), [typeof( string ), typeof( object[] )] )!;

        private static readonly MethodInfo MemberGetValueAs = typeof( IReadOnlyMemberDictionary )
            .GetMethod( nameof( IReadOnlyMemberDictionary.GetValueAs ), [typeof( string )] )!;

        private static readonly PropertyInfo MemberIndexer = typeof( IReadOnlyDictionary<string, string> )
            .GetProperty( "Item" )!;

        public MemberTypeResolver( ReferenceManager referenceManager ) : base( referenceManager ) { }

        // Resolves a member expression for the given target expression.
        // 
        // 1. x => x.someProp to x["someProp"]
        // 2. x => x.someProp<T> to x.GetValueAs<T>("someProp")
        // 3. x => x.someMethod(..) to x.Invoke("someMethod", ..)

        public override Expression RewriteMemberExpression( Expression targetExpression, string name, IReadOnlyList<Type> typeArgs, IReadOnlyList<Expression> args )
        {
            if ( targetExpression.Type != typeof( IReadOnlyMemberDictionary ) )
                return base.RewriteMemberExpression( targetExpression, name, typeArgs, args );

            if ( args != null )
            {
                return Call(
                    targetExpression,
                    MemberInvoke,
                    Constant( name ),
                    NewArrayInit( typeof( object ), args )
                );
            }

            if ( typeArgs != null )
            {
                return Call(
                    targetExpression,
                    MemberGetValueAs
                        .MakeGenericMethod( typeArgs[0] ),
                    Constant( name ) );
            }

            return Property( targetExpression, MemberIndexer, Constant( name ) );
        }
    }
}
