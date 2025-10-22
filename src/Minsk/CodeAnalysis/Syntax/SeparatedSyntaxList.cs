using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;

// 文件说明: 本文件定义了SeparatedSyntaxList，属于语法分析模块，负责执行词法/语法分析并构建语法相关结构。
// 关键信息: 涵盖词法分析器、解析器以及各种语法节点，用于描述源代码的语法形态。

namespace Minsk.CodeAnalysis.Syntax
{
    public abstract class SeparatedSyntaxList
    {
        private protected SeparatedSyntaxList()
        {
        }

        public abstract ImmutableArray<SyntaxNode> GetWithSeparators();
    }

    public sealed class SeparatedSyntaxList<T> : SeparatedSyntaxList, IEnumerable<T>
        where T: SyntaxNode
    {
        private readonly ImmutableArray<SyntaxNode> _nodesAndSeparators;

        internal SeparatedSyntaxList(ImmutableArray<SyntaxNode> nodesAndSeparators)
        {
            _nodesAndSeparators = nodesAndSeparators;
        }

        public int Count => (_nodesAndSeparators.Length + 1) / 2;

        public T this[int index] => (T) _nodesAndSeparators[index * 2];

        public SyntaxToken GetSeparator(int index)
        {
            if (index < 0 || index >= Count - 1)
                throw new ArgumentOutOfRangeException(nameof(index));

            return (SyntaxToken) _nodesAndSeparators[index * 2 + 1];
        }

        public override ImmutableArray<SyntaxNode> GetWithSeparators() => _nodesAndSeparators;

        public IEnumerator<T> GetEnumerator()
        {
            for (var i = 0; i < Count; i++)
                yield return this[i];
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}