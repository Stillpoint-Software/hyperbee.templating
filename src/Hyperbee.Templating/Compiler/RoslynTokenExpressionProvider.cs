using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Hyperbee.Templating.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CSharp.RuntimeBinder;

namespace Hyperbee.Templating.Compiler;

internal sealed class RoslynTokenExpressionProvider : ITokenExpressionProvider
{
    private static readonly ImmutableArray<MetadataReference> MetadataReferences =
    [
        MetadataReference.CreateFromFile( typeof( object ).Assembly.Location ),
        MetadataReference.CreateFromFile( typeof( RuntimeBinderException ).Assembly.Location ),
        MetadataReference.CreateFromFile( typeof( DynamicAttribute ).Assembly.Location ),
        MetadataReference.CreateFromFile( typeof( RoslynTokenExpressionProvider ).Assembly.Location ),
        MetadataReference.CreateFromFile( typeof( Regex ).Assembly.Location ),
        MetadataReference.CreateFromFile( typeof( Enumerable ).Assembly.Location ),
        MetadataReference.CreateFromFile( typeof( System.Linq.Expressions.Expression ).Assembly.Location ),

        MetadataReference.CreateFromFile( typeof( object ).Assembly.Location.Replace( "System.Private.CoreLib", "System.Runtime" ) ),
#if NETSTANDARD
        // The netstandard2.1 build of this assembly is compiled against netstandard.dll, so
        // the types it exposes to the expression (IReadOnlyDictionary<,> under
        // IReadOnlyMemberDictionary, for one) resolve through the runtime's netstandard facade.
        MetadataReference.CreateFromFile( typeof( object ).Assembly.Location.Replace( "System.Private.CoreLib", "netstandard" ) ),
#endif
        MetadataReference.CreateFromFile( typeof( IList ).Assembly.Location.Replace( "System.Private.CoreLib", "System.Collections" ) )
    ];

    private static readonly ConcurrentDictionary<string, MetadataReference> AllowlistReferences = new();

    private sealed class RuntimeContext( ImmutableArray<MetadataReference> metadataReferences )
    {
        public ConcurrentDictionary<string, TokenExpression> TokenExpressions { get; } = new();

        // An allowlist keeps its own expressions, and takes them along when it goes away
        public ConditionalWeakTable<ExpressionAllowlist, RuntimeContext> AllowlistContexts { get; } = new();

#if NETSTANDARD
        // Unused on netstandard2.1, which has no AssemblyLoadContext; see Compile.
        public ImmutableArray<MetadataReference> MetadataReferences { get; } = metadataReferences;
#else
        public DynamicAssemblyLoadContext AssemblyLoadContext { get; } = new( metadataReferences );
#endif
    }

    private static volatile RuntimeContext __runtimeContext = new( MetadataReferences );
    private static int __counter;

    private static readonly CSharpCompilationOptions CompilationOptions =
        new( OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release );

    // An allowlist needs calls to bind to the ordinary overloads. From C# 13, a call such as
    // string.Join( ",", a, b ) takes a span, and the compiler builds it with unsafe helpers.
    private static readonly CSharpParseOptions AllowlistParseOptions = new( LanguageVersion.CSharp12 );

    public TokenExpression GetTokenExpression( string codeExpression, MemberDictionary members ) =>
        GetTokenExpression( codeExpression, members, allowlist: null );

    public TokenExpression GetTokenExpression( string codeExpression, MemberDictionary members, ExpressionAllowlist allowlist )
    {
        var context = __runtimeContext;

        if ( allowlist != null )
            context = context.AllowlistContexts.GetValue( allowlist, static _ => new RuntimeContext( MetadataReferences ) );

        return context.TokenExpressions.GetOrAdd(
            codeExpression,
            static ( code, args ) => Compile( code, args.allowlist, args.members, args.context ),
            (allowlist, members, context) );
    }

    public static void Reset()
    {
        Interlocked.Exchange( ref __runtimeContext, new RuntimeContext( MetadataReferences ) );
    }

    private static TokenExpression Compile( string codeExpression, ExpressionAllowlist allowlist, MemberDictionary members, RuntimeContext context )
    {
        // Create a shim to compile the expression

        var allowlistUsings = string.Concat( (allowlist?.Namespaces ?? []).Select( name => $"using {name};" ) );

        var codeShim =
            $$"""
               using System;
               using System.Linq;
               using System.Text.RegularExpressions;
               using System.Collections;
               using System.Collections.Generic;
               using System.Globalization;
               using System.Text;
               using System.Linq.Expressions;
               using System.ComponentModel;
               using Hyperbee.Templating.Text;
               using Hyperbee.Templating.Compiler;
               {{allowlistUsings}}
               
               // Explicitly define the delegate type to prevent CS8917 errors
               public delegate object TokenExpression(IReadOnlyMemberDictionary members);
               
               public static class TokenExpressionInvoker
               {
                   public static object Invoke( {{nameof( IReadOnlyMemberDictionary )}} members ) 
                   {
                       TokenExpression expr = {{codeExpression}};
                       return expr( members );
                   }
               }
               """;

        // Parse the code expression
        var parseOptions = allowlist == null ? CSharpParseOptions.Default : AllowlistParseOptions;
        var syntaxTree = CSharpSyntaxTree.ParseText( codeShim, parseOptions );
        var root = syntaxTree.GetRoot();

        // Locate the TokenExpression lambda and get the parameter name
        var lambdaExpression = root.DescendantNodes()
            .OfType<LambdaExpressionSyntax>()
            .FirstOrDefault() ?? throw new InvalidOperationException( "Could not locate the token lambda expression in code." );

        // Text after the lambda could close the shim and declare types of its own
        if ( allowlist != null && lambdaExpression.ToString() != codeExpression.Trim() )
            throw new ExpressionNotAllowedException( "The expression has to be a single lambda expression." );

        var parameterName = lambdaExpression switch
        {
            SimpleLambdaExpressionSyntax simpleLambda => simpleLambda.Parameter.Identifier.Text,
            ParenthesizedLambdaExpressionSyntax parenthesizedLambda => parenthesizedLambda.ParameterList.Parameters.First().Identifier.Text,
            _ => throw new InvalidOperationException( "Unsupported lambda expression type." )
        };

        // Rewrite the lambda expression to use the dictionary lookup
        var rewriter = new TokenExpressionRewriter( parameterName, members );
        var rewrittenSyntaxTree = rewriter.Visit( root );

        //var rewrittenCode = rewrittenSyntaxTree.ToFullString(); // Keep for debugging

        // Compile the rewritten code
        var counter = Interlocked.Increment( ref __counter );

        var compilation = CSharpCompilation.Create(
            assemblyName: $"TokenExpressionInvoker_{counter}",
            syntaxTrees: [CSharpSyntaxTree.Create( (CSharpSyntaxNode) rewrittenSyntaxTree, parseOptions )],
            references: allowlist == null ? MetadataReferences : [.. MetadataReferences, .. GetReferences( allowlist )],
            options: CompilationOptions );

        using var peStream = new MemoryStream( 4096 ); // size based on average expression size
        var result = compilation.Emit( peStream );

        if ( !result.Success )
        {
            var failures = result.Diagnostics.Where( diagnostic =>
                diagnostic.IsWarningAsError ||
                diagnostic.Severity == DiagnosticSeverity.Error ).ToArray();

            throw new TokenExpressionProviderException( "Compilation failed: " + failures[0]?.GetMessage(), failures );
        }

        if ( allowlist != null )
        {
            peStream.Seek( 0, SeekOrigin.Begin );
            AssemblyVerifier.Verify( peStream, allowlist );
        }

#if NETSTANDARD
        // AssemblyLoadContext is not in the netstandard2.1 contract. Assembly.Load(byte[])
        // gives each compiled expression its own non-collectible context on .NET, whose
        // references resolve through the default context, which is what
        // DynamicAssemblyLoadContext.Load does on the other targets. The one difference is
        // that Reset cannot unload these assemblies. Nothing calls Reset today, so the
        // collectible context is never unloaded on any target either.
        var assembly = Assembly.Load( peStream.ToArray() );
#else
        peStream.Seek( 0, SeekOrigin.Begin );
        var assembly = context.AssemblyLoadContext.LoadFromStream( peStream );
#endif

        // The non-generic overload: CreateDelegate<T>() is .NET 5+ and absent from netstandard2.1.
        var methodDelegate = (TokenExpression) assembly!
            .GetType( "TokenExpressionInvoker" )!
            .GetMethod( "Invoke", BindingFlags.Public | BindingFlags.Static )!
            .CreateDelegate( typeof( TokenExpression ) );

        return methodDelegate;
    }

    // Includes the assemblies that an allowlist's own assemblies reference, because the compiler needs
    // the types that their members mention. A reference lets an expression name a type, not use it.

    private static IEnumerable<MetadataReference> GetReferences( ExpressionAllowlist allowlist )
    {
        return allowlist.Assemblies
            .SelectMany( assembly => assembly.GetReferencedAssemblies().Select( TryLoad ).Append( assembly ) )
            .Select( assembly => assembly?.Location )
            .Where( location => !string.IsNullOrEmpty( location ) )
            .Distinct()
            .Select( location => AllowlistReferences.GetOrAdd( location, path => MetadataReference.CreateFromFile( path ) ) );

        static Assembly TryLoad( AssemblyName name )
        {
            try
            {
                return Assembly.Load( name );
            }
            catch ( IOException )
            {
                return null; // An app can run without an assembly that it never uses
            }
        }
    }
}

[Serializable]
internal class TokenExpressionProviderException : Exception
{
    public Diagnostic[] Diagnostic { get; }
    public string Id => Diagnostic != null && Diagnostic.Length > 0 ? Diagnostic[0].Id : string.Empty;

    public TokenExpressionProviderException( string message, Diagnostic[] diagnostic )
    : base( message )
    {
        Diagnostic = diagnostic;
    }

    public TokenExpressionProviderException( string message, Diagnostic[] diagnostic, Exception innerException )
        : base( message, innerException )
    {
        Diagnostic = diagnostic;
    }

}

// This rewriter will transform the lambda expression to use dictionary lookup
// for property access, method invocation, and 'generic' property casting.
//
// we want to transform these syntactic-sugar patterns:
//
// 1. x => x.someProp to x["someProp"]
// 2. x => x.someProp<T> to x.GetValueAs<T>("someProp")
// 3. x => x.someMethod(..) to x.Invoke("someMethod", ..)

internal class TokenExpressionRewriter( string parameterName, MemberDictionary members ) : CSharpSyntaxRewriter
{
    private readonly HashSet<string> _aliases = [parameterName];

    public override SyntaxNode VisitVariableDeclarator( VariableDeclaratorSyntax node )
    {
        // Check if the variable is being assigned to the parameter name (or an alias)
        if ( node.Initializer?.Value is IdentifierNameSyntax identifier &&
             _aliases.Contains( identifier.Identifier.Text ) )
        {
            // Add this variable name as an alias for the parameter
            _aliases.Add( node.Identifier.Text );
        }

        return base.VisitVariableDeclarator( node );
    }

    public override SyntaxNode VisitInvocationExpression( InvocationExpressionSyntax node )
    {
        if ( node.Expression is MemberAccessExpressionSyntax memberAccess &&
             memberAccess.Expression is IdentifierNameSyntax identifier &&
             _aliases.Contains( identifier.Identifier.Text ) )
        {
            // Handle method invocation rewrite

            if ( members.Methods.ContainsKey( memberAccess.Name.Identifier.Text ) )
                return RewriteMethodInvocation( memberAccess, node );

            return node.Update( node.Expression, (ArgumentListSyntax) VisitArgumentList( node.ArgumentList )! );
            //return RewriteMethodInvocation( memberAccess, node ); //BF this rewrite causes the error. we need to disambiguate calls to template lambdas methods
        }

        return base.VisitInvocationExpression( node );
    }

    public override SyntaxNode VisitMemberAccessExpression( MemberAccessExpressionSyntax node )
    {
        if ( node.Expression is not IdentifierNameSyntax identifier || !_aliases.Contains( identifier.Identifier.Text ) )
        {
            return base.VisitMemberAccessExpression( node );
        }

        if ( node.Name is GenericNameSyntax genericName )
        {
            // Handle generic property access like x.someProp<int>
            return RewriteGenericProperty( node, genericName );
        }

        // Handle simple property access like x.someProp
        return RewriteSimpleProperty( node );

    }

    private static ElementAccessExpressionSyntax RewriteSimpleProperty( MemberAccessExpressionSyntax node )
    {
        // Rewrites x.someProp to x["someProp"]
        var propertyName = node.Name.Identifier.Text;
        var propertyAccess = SyntaxFactory.ElementAccessExpression(
            node.Expression,
            SyntaxFactory.BracketedArgumentList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Argument( SyntaxFactory.LiteralExpression( SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal( propertyName ) ) )
                )
            )
        );

        return propertyAccess;
    }

    private static InvocationExpressionSyntax RewriteGenericProperty( MemberAccessExpressionSyntax node, GenericNameSyntax genericName )
    {
        var typeArgument = genericName.TypeArgumentList.Arguments.First();

        // Rewrite x.someProp<T> to x.GetValueAs<T>("someProp")
        var propertyName = genericName.Identifier.Text;

        var valueInvocation = SyntaxFactory.InvocationExpression(
            SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                node.Expression, // This is `x`
                SyntaxFactory.GenericName( "GetValueAs" )
                    .WithTypeArgumentList( SyntaxFactory.TypeArgumentList( SyntaxFactory.SingletonSeparatedList( typeArgument ) ) )
            ),
            SyntaxFactory.ArgumentList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Argument(
                        SyntaxFactory.LiteralExpression( SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal( propertyName ) )
                    )
                )
            )
        );

        return valueInvocation;
    }

    private InvocationExpressionSyntax RewriteMethodInvocation( MemberAccessExpressionSyntax memberAccess, InvocationExpressionSyntax node )
    {
        var methodName = memberAccess.Name.Identifier.Text;

        // Create the method name argument for the InvokeMethod call
        var methodNameArgument = SyntaxFactory.LiteralExpression(
            SyntaxKind.StringLiteralExpression,
            SyntaxFactory.Literal( methodName )
        );

        // Rewrite the arguments to be passed to the InvokeMethod call
        var rewrittenArguments = node.ArgumentList.Arguments
            .Select( arg => (ExpressionSyntax) Visit( arg.Expression ) )
            .ToArray();

        // Create the InvokeMethod call: x.Invoke("MethodName", arg1, arg2, ...)
        var invokeMethodCall = SyntaxFactory.InvocationExpression(
            SyntaxFactory.MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                memberAccess.Expression, // This is `x`
                SyntaxFactory.IdentifierName( "Invoke" )
            ),
            SyntaxFactory.ArgumentList(
                SyntaxFactory.SeparatedList(
                    new[] { SyntaxFactory.Argument( methodNameArgument ) }
                        .Concat( rewrittenArguments.Select( SyntaxFactory.Argument ) )
                )
            )
        );

        return invokeMethodCall;
    }
}
