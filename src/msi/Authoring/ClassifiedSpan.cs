using Minsk.CodeAnalysis.Text;

// 文件说明: 本文件定义了ClassifiedSpan，属于交互式解释器，负责提供 Read-Eval-Print 循环，支持即时执行 Minsk 代码。
// 关键信息: 包含语法高亮、历史记录等扩展能力，方便调试语言特性。

namespace Minsk.CodeAnalysis.Authoring
{
    public sealed class ClassifiedSpan
    {
        public ClassifiedSpan(TextSpan span, Classification classification)
        {
            Span = span;
            Classification = classification;
        }

        public TextSpan Span { get; }
        public Classification Classification { get; }
    }
}
