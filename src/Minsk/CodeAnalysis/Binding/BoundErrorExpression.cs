using Minsk.CodeAnalysis.Symbols;
using Minsk.CodeAnalysis.Syntax;

// 文件说明: 本文件定义了BoundErrorExpression，属于语义绑定模块，负责根据语法树和作用域生成带有类型信息的绑定树。
// 关键信息: 绑定节点附带符号与类型信息，是控制流降低与后端发射的输入。

namespace Minsk.CodeAnalysis.Binding
{
    // TODO: 是否需要让错误表达式接收一组绑定节点，以免在错误恢复时丢失绑定树的部分信息？

    internal sealed class BoundErrorExpression : BoundExpression
    {
        public BoundErrorExpression(SyntaxNode syntax)
            : base(syntax)
        {
        }

        public override BoundNodeKind Kind => BoundNodeKind.ErrorExpression;
        public override TypeSymbol Type => TypeSymbol.Error;
    }
}
