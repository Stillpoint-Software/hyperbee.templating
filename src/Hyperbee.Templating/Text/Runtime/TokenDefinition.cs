namespace Hyperbee.Templating.Text.Runtime;

internal readonly record struct TokenDefinition(
    int Id,
    TokenType TokenType,
    TokenEvaluation TokenEvaluation = TokenEvaluation.None,
    string Name = "",
    string TokenExpression = ""
);
