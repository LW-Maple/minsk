using System;
using System.CodeDom.Compiler;

// 文件说明: 本文件定义了CurlyIndenter，属于源码生成器模块，负责利用 Roslyn Source Generator 自动生成语法节点辅助代码。
// 关键信息: 通过分析语法节点类型，产生 GetChildren 等辅助方法，减轻手写维护成本。

namespace Minsk.Generators
{
    /// <summary>用于在代码生成过程中自动写入成对的大括号。</summary>
    internal class CurlyIndenter : IDisposable
    {
        private IndentedTextWriter _indentedTextWriter;

        /// <summary>默认构造函数，可在写入左花括号前输出一行内容。</summary>
        /// <param name="indentedTextWriter">用于输出的 <see cref="IndentedTextWriter"/> 实例。</param>
        /// <param name="openingLine">写在左花括号之前的可选文本。</param>
        public CurlyIndenter(IndentedTextWriter indentedTextWriter, string openingLine = "")
        {
            _indentedTextWriter = indentedTextWriter;
            if (!string.IsNullOrWhiteSpace(openingLine)) 
                indentedTextWriter.WriteLine(openingLine);
            indentedTextWriter.WriteLine("{");
            indentedTextWriter.Indent++;
        }

        /// <summary>当实例离开作用域时写出右花括号并恢复缩进。</summary>
        public void Dispose()
        {
            _indentedTextWriter.Indent--;
            _indentedTextWriter.WriteLine("}");
        }
    }
}