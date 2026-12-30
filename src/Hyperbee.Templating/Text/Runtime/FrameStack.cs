namespace Hyperbee.Templating.Text.Runtime;

// Minimal frame management for flow control

internal record EnumeratorDefinition( string Name, IEnumerator<string> Enumerator );

// Truthy is false when the block's own condition is false, or when any enclosing block is falsy.
internal record Frame( TokenDefinition Token, bool Truthy, EnumeratorDefinition EnumeratorDefinition = null, int StartPos = -1 );

internal sealed class FrameStack
{
    private readonly Stack<Frame> _stack = new();

    public void Push( TokenDefinition token, bool truthy, EnumeratorDefinition enumeratorDefinition = null, int startPos = -1 )
    {
        _stack.Push( new Frame( token, IsTruthy && truthy, enumeratorDefinition, startPos ) );
    }

    // Replaces the current `if` frame with its `else` frame
    public void PushElse( TokenDefinition token )
    {
        var ifFrame = _stack.Pop();
        Push( token, !ifFrame.Truthy );
    }

    public Frame Peek() => _stack.Peek();
    public void Pop() => _stack.Pop();
    public int Depth => _stack.Count;

    public bool IsTokenType( TokenType compare )
        => _stack.Count > 0 && _stack.Peek().Token.TokenType == compare;

    public bool HasLoop => _stack.Any( frame => frame.Token.TokenType.HasFlag( TokenType.LoopStart ) );

    public bool IsTruthy => _stack.Count == 0 || _stack.Peek().Truthy;

    public bool IsFalsy => !IsTruthy;
}
