// 文件说明: 本文件定义了BoundConstant，属于语义绑定模块，负责根据语法树和作用域生成带有类型信息的绑定树。
// 关键信息: 绑定节点附带符号与类型信息，是控制流降低与后端发射的输入。

namespace Minsk.CodeAnalysis.Binding
{
    internal sealed class BoundConstant
    {
        public BoundConstant(object value)
        {
            Value = value;
        }

        public object Value { get; }
    }
}
