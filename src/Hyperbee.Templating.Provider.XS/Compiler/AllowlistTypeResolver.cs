using System.Linq.Expressions;
using System.Reflection;
using Hyperbee.Templating.Compiler;
using Hyperbee.XS.Core;

namespace Hyperbee.Templating.Provider.XS.Compiler;

// Hides the types that an allowlist does not allow. Everything else is left to the inner resolver.

internal sealed class AllowlistTypeResolver( TypeResolver inner, ExpressionAllowlist allowlist ) : TypeResolver( inner.ReferenceManager )
{
    // The first type that was hidden. A name can also be a variable, so hiding one is not an error by itself.
    public ExpressionNotAllowedException Refusal { get; private set; }

    public override Type ResolveType( string typeName )
    {
        var type = inner.ResolveType( typeName );

        if ( type == null )
            return null;

        try
        {
            allowlist.Check( type );
            return type;
        }
        catch ( ExpressionNotAllowedException ex )
        {
            Refusal ??= ex;
            return null;
        }
    }

    public override MethodInfo ResolveMethod( Type type, string methodName, IReadOnlyList<Type> typeArgs, IReadOnlyList<Expression> args ) =>
        inner.ResolveMethod( type, methodName, typeArgs, args );

    public override MemberInfo ResolveMember( Type type, string memberName ) =>
        inner.ResolveMember( type, memberName );

    public override Expression RewriteIndexerExpression( Expression targetExpression, IReadOnlyList<Expression> indexes ) =>
        inner.RewriteIndexerExpression( targetExpression, indexes );

    public override Expression RewriteMemberExpression( Expression targetExpression, string name, IReadOnlyList<Type> typeArgs, IReadOnlyList<Expression> args ) =>
        inner.RewriteMemberExpression( targetExpression, name, typeArgs, args );
}
