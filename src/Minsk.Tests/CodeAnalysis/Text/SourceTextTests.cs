using Minsk.CodeAnalysis.Text;
using Xunit;

// 文件说明: 本文件定义了SourceTextTests，属于测试模块，负责验证编译器各阶段的行为与回归情况。
// 关键信息: 包含针对语法、绑定、执行等方面的单元测试与辅助工具。

namespace Minsk.Tests.CodeAnalysis.Text
{
    public class SourceTextTests
    {
        [Theory]
        [InlineData(".", 1)]
        [InlineData(".\r\n", 2)]
        [InlineData(".\r\n\r\n", 3)]
        public void SourceText_IncludesLastLine(string text, int expectedLineCount)
        {
            var sourceText = SourceText.From(text);
            Assert.Equal(expectedLineCount, sourceText.Lines.Length);
        }
    }
}
