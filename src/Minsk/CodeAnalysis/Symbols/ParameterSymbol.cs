// 文件说明: 本文件定义了ParameterSymbol，属于符号系统模块，负责描述函数、变量、类型等编译期实体。
// 关键信息: 符号对象在绑定阶段产生，并在整个编译流程中共享。

namespace Minsk.CodeAnalysis.Symbols
{
    public sealed class ParameterSymbol : LocalVariableSymbol
    {
        internal ParameterSymbol(string name, TypeSymbol type, int ordinal)
            : base(name, isReadOnly: true, type, null)
        {
            Ordinal = ordinal;
        }

        public override SymbolKind Kind => SymbolKind.Parameter;
        public int Ordinal { get; }
    }
}