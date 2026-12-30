using System.Collections;
using System.Globalization;
using Hyperbee.Templating.Compiler;
using Hyperbee.Templating.Configure;
using Hyperbee.Templating.Core;

namespace Hyperbee.Templating.Text.Runtime;

internal class TokenProcessor
{
    private readonly Action<TemplateParser, TemplateEventArgs> _tokenHandler;
    private readonly ITokenExpressionProvider _tokenExpressionProvider;
    private readonly ExpressionAllowlist _expressionAllowlist;
    private readonly bool _ignoreMissingTokens;
    private readonly bool _substituteEnvironmentVariables;
    private readonly string _tokenLeft;
    private readonly string _tokenRight;
    private readonly MemberDictionary _members;

    public TokenProcessor( TemplateOptions options )
    {
        if ( options.Methods == null )
            throw new ArgumentNullException( nameof( options ), $"{nameof( options.Methods )} cannot be null." );

        if ( options.TokenExpressionProvider == null )
            throw new ArgumentNullException( nameof( options ), $"{nameof( options.TokenExpressionProvider )} cannot be null." );

        _tokenExpressionProvider = options.TokenExpressionProvider;
        _expressionAllowlist = options.ExpressionAllowlist;
        _tokenHandler = options.TokenHandler;
        _ignoreMissingTokens = options.IgnoreMissingTokens;
        _substituteEnvironmentVariables = options.SubstituteEnvironmentVariables;

        _members = new MemberDictionary(
            options.Validator,
            options.Variables,
            (IReadOnlyDictionary<string, IMethodInvoker>) options.Methods
        );

        (_tokenLeft, _tokenRight) = options.TokenDelimiters();
    }

    public TokenAction ProcessToken( TokenDefinition token, TemplateState state, out string value )
    {
        value = default;
        var frames = state.Frames;

        // Inside a suppressed block, track the nesting but evaluate nothing.

        switch ( token.TokenType )
        {
            case TokenType.Value:
                return frames.IsTruthy ? ProcessValueToken( token, out value ) : TokenAction.Ignore;

            case TokenType.Define:
                if ( frames.IsTruthy )
                    ProcessDefineToken( token );

                return TokenAction.Ignore;

            case TokenType.If:
            case TokenType.While:
                frames.Push( token, frames.IsTruthy && EvaluateCondition( token ), startPos: state.CurrentPos );
                return TokenAction.Ignore;

            case TokenType.Each:
                ProcessEachToken( token, state );
                return TokenAction.Ignore;

            case TokenType.Else:
                ThrowIfNotInBlock( frames.IsTokenType( TokenType.If ), token, "else", "if" );
                frames.PushElse( token );
                return TokenAction.Ignore;

            case TokenType.Endif:
                ThrowIfNotInBlock( frames.IsTokenType( TokenType.If ) || frames.IsTokenType( TokenType.Else ), token, "/if", "if" );
                frames.Pop();
                return TokenAction.Ignore;

            case TokenType.EndWhile:
                ThrowIfNotInBlock( frames.IsTokenType( TokenType.While ), token, "/while", "while" );
                return ProcessLoopEnd( frames, frames.IsTruthy && EvaluateCondition( frames.Peek().Token ) );

            case TokenType.EndEach:
                ThrowIfNotInBlock( frames.IsTokenType( TokenType.Each ), token, "/each", "each" );
                return ProcessLoopEnd( frames, frames.IsTruthy && MoveNext( frames.Peek() ) );

            default:
                throw new NotSupportedException( $"{nameof( ProcessToken )}: Invalid {nameof( TokenType )} {token.TokenType}." );
        }
    }

    private static void ThrowIfNotInBlock( bool isInBlock, TokenDefinition token, string keyword, string blockKeyword )
    {
        if ( !isInBlock )
            throw new TemplateException( $"Syntax error. Invalid `{keyword}` without matching `{blockKeyword}`.", token.Id.ToString() );
    }

    private TokenAction ProcessValueToken( TokenDefinition token, out string value )
    {
        string error = null;
        bool defined;

        if ( token.TokenEvaluation == TokenEvaluation.Expression )
        {
            defined = TryInvokeTokenExpression( token, out var result, out error );
            value = defined ? Convert.ToString( result, CultureInfo.InvariantCulture ) : default;
        }
        else
        {
            defined = _members.TryGetValue( token.Name, out value );

            if ( !defined && _substituteEnvironmentVariables )
                value = Environment.GetEnvironmentVariable( token.Name );
        }

        var tokenAction = defined ? TokenAction.Replace : _ignoreMissingTokens ? TokenAction.Ignore : TokenAction.Error;

        if ( _tokenHandler != null )
            tokenAction = InvokeTokenHandler( token, defined, tokenAction, ref value );

        if ( tokenAction == TokenAction.Error && !defined )
            value = FormatError( token, error ?? token.Name );

        return tokenAction;
    }

    private TokenAction InvokeTokenHandler( TokenDefinition token, bool defined, TokenAction tokenAction, ref string value )
    {
        var eventArgs = new TemplateEventArgs
        {
            Id = token.Id.ToString(),
            Name = token.Name,
            Value = value,
            Action = tokenAction,
            UnknownToken = !defined
        };

        _tokenHandler.Invoke( null, eventArgs );

        value = eventArgs.Value;
        return eventArgs.Action;
    }

    private void ProcessDefineToken( TokenDefinition token )
    {
        if ( token.TokenEvaluation != TokenEvaluation.Expression )
        {
            _members[token.Name] = token.TokenExpression;
            return;
        }

        if ( !TryInvokeTokenExpression( token, out var result, out var error ) )
            throw new TemplateException( $"Error evaluating define expression for {token.Name}: {error}" );

        _members[token.Name] = Convert.ToString( result, CultureInfo.InvariantCulture );
    }

    private void ProcessEachToken( TokenDefinition token, TemplateState state )
    {
        if ( state.Frames.IsFalsy )
        {
            state.Frames.Push( token, false );
            return;
        }

        if ( token.TokenEvaluation != TokenEvaluation.Expression )
            throw new TemplateException( "Invalid token expression for each. Are you missing a fat arrow?" );

        if ( !TryInvokeTokenExpression( token, out var result, out var error ) )
            throw new TemplateException( FormatError( token, error ) );

        var enumerator = new EnumeratorAdapter( (IEnumerable) result );
        var hasItem = enumerator.MoveNext();

        if ( hasItem )
            _members[token.Name] = enumerator.Current;

        state.Frames.Push( token, hasItem, enumerator, state.CurrentPos );
    }

    private bool MoveNext( Frame frame )
    {
        var hasItem = frame.Enumerator.MoveNext();
        _members[frame.Token.Name] = hasItem ? frame.Enumerator.Current : default;

        return hasItem;
    }

    private static TokenAction ProcessLoopEnd( FrameStack frames, bool continueLoop )
    {
        if ( continueLoop )
            return TokenAction.ContinueLoop;

        frames.Pop();
        return TokenAction.Ignore;
    }

    private bool EvaluateCondition( TokenDefinition token )
    {
        if ( token.TokenEvaluation == TokenEvaluation.Expression )
        {
            if ( !TryInvokeTokenExpression( token, out var result, out var error ) )
                throw new TemplateException( FormatError( token, error ) );

            return Convert.ToBoolean( result );
        }

        var isTruthy = _members.TryGetValue( token.Name, out var value ) && Truthy( value );
        return token.TokenEvaluation == TokenEvaluation.Falsy ? !isTruthy : isTruthy;
    }

    private string FormatError( TokenDefinition token, string error ) => $"{_tokenLeft}Error ({token.Id}):{error}{_tokenRight}";

    private bool TryInvokeTokenExpression( TokenDefinition token, out object result, out string error )
    {
        var tokenExpression = _expressionAllowlist == null ? null : GetAllowedExpression( token );

        try
        {
            tokenExpression ??= _tokenExpressionProvider.GetTokenExpression( token.TokenExpression, _members );
            result = tokenExpression( _members );
            error = null;
            return true;
        }
        catch ( Exception ex )
        {
            result = null;
            error = GetErrorMessage( ex );
            return false;
        }
    }

    // With an allowlist, an expression that cannot be compiled and checked always stops the render, so
    // that a template which breaks the rules is not missed. An unknown type is only a compiler error.

    private TokenExpression GetAllowedExpression( TokenDefinition token )
    {
        try
        {
            return _tokenExpressionProvider.GetTokenExpression( token.TokenExpression, _members, _expressionAllowlist );
        }
        catch ( Exception ex )
        {
            throw new TemplateException( FormatError( token, GetErrorMessage( ex ) ), ex );
        }
    }

    private static string GetErrorMessage( Exception ex )
    {
        if ( ex is not TokenExpressionProviderException { Id: "CS1061" } providerException )
            return ex.Message;

        var location = providerException.Diagnostic[0].Location;
        var sourceSpan = location.SourceSpan;
        var methodName = location.SourceTree?.ToString().Substring( sourceSpan.Start, sourceSpan.Length );

        return $"Method '{methodName ?? "<unknown>"}' not found.";
    }

    private static bool Truthy( ReadOnlySpan<char> value )
    {
        var trimmed = value.Trim();

        return !(trimmed.IsEmpty
            || trimmed.Equals( "False", StringComparison.OrdinalIgnoreCase )
            || trimmed.Equals( "No", StringComparison.OrdinalIgnoreCase )
            || trimmed.Equals( "Off", StringComparison.OrdinalIgnoreCase )
            || trimmed.Equals( "0", StringComparison.Ordinal ));
    }
}
