using System.Linq.Expressions;
using System.Reflection;
using Hyperbee.Templating.Compiler;
using Hyperbee.XS.Core;

namespace Hyperbee.Templating.Provider.XS.Compiler;

// Checks every member that an expression tree uses against an allowlist.
//
// Custom nodes are replaced by what they reduce to, so the tree that comes back, and that is
// compiled, holds only nodes that were checked.

internal sealed class AllowlistVisitor( ExpressionAllowlist allowlist ) : ExpressionVisitor
{
    protected override Expression VisitExtension( Expression node ) =>
        node.CanReduce
            ? Visit( node.ReduceAndCheck() )
            : throw new ExpressionNotAllowedException( $"The expression uses {node.GetType()}, which cannot be checked." );

    protected override Expression VisitDynamic( DynamicExpression node ) =>
        throw new ExpressionNotAllowedException( "The expression uses a dynamic call, which is not allowed." );

    protected override Expression VisitConstant( ConstantExpression node )
    {
        allowlist.Check( node.Value?.GetType() ?? node.Type );
        return node;
    }

    protected override Expression VisitMethodCall( MethodCallExpression node )
    {
        Check( node.Method );
        return base.VisitMethodCall( node );
    }

    protected override Expression VisitMember( MemberExpression node )
    {
        Check( node.Member );
        return base.VisitMember( node );
    }

    protected override Expression VisitIndex( IndexExpression node )
    {
        Check( node.Indexer );
        return base.VisitIndex( node );
    }

    protected override Expression VisitNew( NewExpression node )
    {
        allowlist.Check( node.Type );
        Check( node.Constructor );
        return base.VisitNew( node );
    }

    protected override Expression VisitUnary( UnaryExpression node )
    {
        Check( node.Method );
        return base.VisitUnary( node );
    }

    protected override Expression VisitBinary( BinaryExpression node )
    {
        Check( node.Method );
        return base.VisitBinary( node );
    }

    protected override Expression VisitSwitch( SwitchExpression node )
    {
        Check( node.Comparison );
        return base.VisitSwitch( node );
    }

    protected override ElementInit VisitElementInit( ElementInit node )
    {
        Check( node.AddMethod );
        return base.VisitElementInit( node );
    }

    protected override MemberBinding VisitMemberBinding( MemberBinding node )
    {
        Check( node.Member );
        return base.VisitMemberBinding( node );
    }

    private void Check( MemberInfo member )
    {
        // XS compiles the ** operator to a method of Power
        if ( member == null || member.DeclaringType == typeof( Power ) )
            return;

        allowlist.Check( member.DeclaringType!, member.Name );

        if ( member is not MethodInfo { IsGenericMethod: true } method )
            return;

        foreach ( var argument in method.GetGenericArguments() )
            allowlist.Check( argument );
    }
}
