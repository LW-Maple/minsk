using System;
using Minsk.CodeAnalysis.Binding;

// 文件说明: 本文件定义了VariableSymbol，属于符号系统模块，负责描述函数、变量、类型等编译期实体。
// 关键信息: 符号对象在绑定阶段产生，并在整个编译流程中共享。

namespace Minsk.CodeAnalysis.Symbols
{
    public abstract class VariableSymbol : Symbol
    {
        internal VariableSymbol(string name, bool isReadOnly, TypeSymbol type, BoundConstant? constant)
            : base(name)
        {
            IsReadOnly = isReadOnly;
            Type = type;
            Constant = isReadOnly ? constant : null;
        }

        public bool IsReadOnly { get; }
        public TypeSymbol Type { get; }
        internal BoundConstant? Constant { get; }
    }
}