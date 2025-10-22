using System.IO;

// 文件说明: 本文件定义了Symbol，属于符号系统模块，负责描述函数、变量、类型等编译期实体。
// 关键信息: 符号对象在绑定阶段产生，并在整个编译流程中共享。

namespace Minsk.CodeAnalysis.Symbols
{
    public abstract class Symbol
    {
        private protected Symbol(string name)
        {
            Name = name;
        }

        public abstract SymbolKind Kind { get; }
        public string Name { get; }

        public void WriteTo(TextWriter writer)
        {
            SymbolPrinter.WriteTo(this, writer);
        }

        public override string ToString()
        {
            using (var writer = new StringWriter())
            {
                WriteTo(writer);
                return writer.ToString();
            }
        }
    }
}