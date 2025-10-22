using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

// 文件说明: 本文件定义了DiagnosticExtensions，属于核心编译管线，负责协调词法、语法、语义以及执行/发射等阶段。
// 关键信息: 这些类型提供诊断收集、求值或编译入口等通用能力。

namespace Minsk.CodeAnalysis
{
    public static class DiagnosticExtensions
    {
        public static bool HasErrors(this ImmutableArray<Diagnostic> diagnostics)
        {
            return diagnostics.Any(d => d.IsError);
        }

        public static bool HasErrors(this IEnumerable<Diagnostic> diagnostics)
        {
            return diagnostics.Any(d => d.IsError);
        }
    }
}