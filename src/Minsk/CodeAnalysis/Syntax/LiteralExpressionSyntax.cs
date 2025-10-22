// 文件说明: 本文件定义了LiteralExpressionSyntax，属于语法分析模块，负责执行词法/语法分析并构建语法相关结构。
// 关键信息: 涵盖词法分析器、解析器以及各种语法节点，用于描述源代码的语法形态。

namespace Minsk.CodeAnalysis.Syntax
{
    public sealed partial class LiteralExpressionSyntax : ExpressionSyntax
    {
        internal LiteralExpressionSyntax(SyntaxTree syntaxTree, SyntaxToken literalToken)
            : this(syntaxTree, literalToken, literalToken.Value!)
        {
        }

        internal LiteralExpressionSyntax(SyntaxTree syntaxTree, SyntaxToken literalToken, object value)
            : base(syntaxTree)
        {
            LiteralToken = literalToken;
            Value = value;
        }

        public override SyntaxKind Kind => SyntaxKind.LiteralExpression;
        public SyntaxToken LiteralToken { get; }
        public object Value { get; }
    }
}