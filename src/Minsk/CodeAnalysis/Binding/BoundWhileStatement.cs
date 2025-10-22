using Minsk.CodeAnalysis.Syntax;

// 文件说明: 本文件定义了BoundWhileStatement，属于语义绑定模块，负责根据语法树和作用域生成带有类型信息的绑定树。
// 关键信息: 绑定节点附带符号与类型信息，是控制流降低与后端发射的输入。

namespace Minsk.CodeAnalysis.Binding
{
    internal sealed class BoundWhileStatement : BoundLoopStatement
    {
        public BoundWhileStatement(SyntaxNode syntax, BoundExpression condition, BoundStatement body, BoundLabel breakLabel, BoundLabel continueLabel)
            : base(syntax, breakLabel, continueLabel)
        {
            Condition = condition;
            Body = body;
        }

        public override BoundNodeKind Kind => BoundNodeKind.WhileStatement;
        public BoundExpression Condition { get; }
        public BoundStatement Body { get; }
    }
}
