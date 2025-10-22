using System.Collections.Immutable;
using Minsk.CodeAnalysis.Syntax;

// 文件说明: 本文件定义了FunctionSymbol，属于符号系统模块，负责描述函数、变量、类型等编译期实体。
// 关键信息: 符号对象在绑定阶段产生，并在整个编译流程中共享。

namespace Minsk.CodeAnalysis.Symbols
{
    public sealed class FunctionSymbol : Symbol
    {
        internal FunctionSymbol(string name, ImmutableArray<ParameterSymbol> parameters, TypeSymbol type, FunctionDeclarationSyntax? declaration = null)
            : base(name)
        {
            Parameters = parameters;
            Type = type;
            Declaration = declaration;
        }

        public override SymbolKind Kind => SymbolKind.Function;
        public FunctionDeclarationSyntax? Declaration { get; }
        public ImmutableArray<ParameterSymbol> Parameters { get; }
        public TypeSymbol Type { get; }
    }
}