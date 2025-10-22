// 文件说明: 本文件定义了TextLocation，属于文本处理模块，负责封装源代码文本与位置。
// 关键信息: 支持词法分析和诊断定位所需的切片、行列信息。

namespace Minsk.CodeAnalysis.Text
{
    public struct TextLocation
    {
        public TextLocation(SourceText text, TextSpan span)
        {
            Text = text;
            Span = span;
        }

        public SourceText Text { get; }
        public TextSpan Span { get; }

        public string FileName => Text.FileName;
        public int StartLine => Text.GetLineIndex(Span.Start);
        public int StartCharacter => Span.Start - Text.Lines[StartLine].Start;
        public int EndLine => Text.GetLineIndex(Span.End);
        public int EndCharacter => Span.End - Text.Lines[EndLine].Start;
    }
}