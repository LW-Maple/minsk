using Minsk.CodeAnalysis.Text;

// 文件说明: 本文件定义了Diagnostic，属于核心编译管线，负责协调词法、语法、语义以及执行/发射等阶段。
// 关键信息: 这些类型提供诊断收集、求值或编译入口等通用能力。

namespace Minsk.CodeAnalysis
{
    public sealed class Diagnostic
    {
        private Diagnostic(bool isError, TextLocation location, string message)
        {
            IsError = isError;
            Location = location;
            Message = message;
            IsWarning = !IsError;
        }

        public bool IsError { get; }
        public TextLocation Location { get; }
        public string Message { get; }
        public bool IsWarning { get; }

        public override string ToString() => Message;

        public static Diagnostic Error(TextLocation location, string message)
        {
            return new Diagnostic(isError: true, location, message);
        }

        public static Diagnostic Warning(TextLocation location, string message)
        {
            return new Diagnostic(isError: false, location, message);
        }
    }
}