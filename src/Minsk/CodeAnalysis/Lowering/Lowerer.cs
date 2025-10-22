using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Minsk.CodeAnalysis.Binding;
using Minsk.CodeAnalysis.Symbols;
using static Minsk.CodeAnalysis.Binding.BoundNodeFactory;

// 文件说明: 本文件定义了Lowerer，属于控制流降低模块，负责将高级语法结构展开为显式跳转和基础语句。
// 关键信息: 降低后的形式便于控制流分析和后端生成。

namespace Minsk.CodeAnalysis.Lowering
{
    // Lowerer 负责将绑定树转换成更基础的控制流形式，为后续求值或发射阶段做准备。
    // 它通过生成标签和显式的跳转语句，消除高级语法结构中的隐式控制流。
    internal sealed class Lowerer : BoundTreeRewriter
    {
        private int _labelCount;

        private Lowerer()
        {
        }

        private BoundLabel GenerateLabel()
        {
            var name = $"Label{++_labelCount}";
            return new BoundLabel(name);
        }

        public static BoundBlockStatement Lower(FunctionSymbol function, BoundStatement statement)
        {
            var lowerer = new Lowerer();
            var result = lowerer.RewriteStatement(statement);
            return RemoveDeadCode(Flatten(function, result));
        }

        private static BoundBlockStatement Flatten(FunctionSymbol function, BoundStatement statement)
        {
            var builder = ImmutableArray.CreateBuilder<BoundStatement>();
            var stack = new Stack<BoundStatement>();
            stack.Push(statement);

            while (stack.Count > 0)
            {
                var current = stack.Pop();

                if (current is BoundBlockStatement block)
                {
                    foreach (var s in block.Statements.Reverse())
                        stack.Push(s);
                }
                else
                {
                    builder.Add(current);
                }
            }

            if (function.Type == TypeSymbol.Void)
            {
                if (builder.Count == 0 || CanFallThrough(builder.Last()))
                {
                    builder.Add(new BoundReturnStatement(statement.Syntax, null));
                }
            }

            return new BoundBlockStatement(statement.Syntax, builder.ToImmutable());
        }

        private static bool CanFallThrough(BoundStatement boundStatement)
        {
            return boundStatement.Kind != BoundNodeKind.ReturnStatement &&
                   boundStatement.Kind != BoundNodeKind.GotoStatement;
        }

        private static BoundBlockStatement RemoveDeadCode(BoundBlockStatement node)
        {
            var controlFlow = ControlFlowGraph.Create(node);
            var reachableStatements = new HashSet<BoundStatement>(
                controlFlow.Blocks.SelectMany(b => b.Statements));

            var builder = node.Statements.ToBuilder();
            for (int i = builder.Count - 1; i >= 0; i--)
            {
                if (!reachableStatements.Contains(builder[i]))
                    builder.RemoveAt(i);
            }

            return new BoundBlockStatement(node.Syntax, builder.ToImmutable());
        }

        protected override BoundStatement RewriteIfStatement(BoundIfStatement node)
        {
            if (node.ElseStatement == null)
            {
                /*
                 * 原始形态:
                 * if <condition>（条件判断）
                 *      <then>（then 分支）
                 *
                 * 降级后:
                 * gotoFalse <condition> end（条件为假时跳到 end 标签）
                 * <then>（执行 then 分支）
                 * end:（结束标签）
                 */

                var endLabel = GenerateLabel();
                var result = Block(
                    node.Syntax,
                    GotoFalse(node.Syntax, endLabel, node.Condition),
                    node.ThenStatement,
                    Label(node.Syntax, endLabel)
                );

                return RewriteStatement(result);
            }
            else
            {
                /*
                 * 原始形态:
                 * if <condition>（条件判断）
                 *      <then>（then 分支）
                 * else
                 *      <else>（else 分支）
                 *
                 * 降级后:
                 * gotoFalse <condition> else（条件为假跳到 else 标签）
                 * <then>（执行 then 分支）
                 * goto end（then 分支结束后跳到 end）
                 * else:
                 * <else>（执行 else 分支）
                 * end:
                 */

                var elseLabel = GenerateLabel();
                var endLabel = GenerateLabel();
                var result = Block(
                    node.Syntax,
                    GotoFalse(node.Syntax, elseLabel, node.Condition),
                    node.ThenStatement,
                    Goto(node.Syntax, endLabel),
                    Label(node.Syntax, elseLabel),
                    node.ElseStatement,
                    Label(node.Syntax, endLabel)
                );

                return RewriteStatement(result);
            }
        }

        protected override BoundStatement RewriteWhileStatement(BoundWhileStatement node)
        {
            /*
             * 原始形态:
             * while <condition>（循环条件）
             *      <body>（循环体）
             *
             * 降级后:
             * goto continue（先跳到条件检查）
             * body:
             * <body>（执行循环体）
             * continue:
             * gotoTrue <condition> body（条件为真时回到循环体）
             * break:
             */

            var bodyLabel = GenerateLabel();
            var result = Block(
                node.Syntax,
                Goto(node.Syntax, node.ContinueLabel),
                Label(node.Syntax, bodyLabel),
                node.Body,
                Label(node.Syntax, node.ContinueLabel),
                GotoTrue(node.Syntax, bodyLabel, node.Condition),
                Label(node.Syntax, node.BreakLabel)
            );

            return RewriteStatement(result);
        }

        protected override BoundStatement RewriteDoWhileStatement(BoundDoWhileStatement node)
        {
            /*
             * 原始形态:
             * do
             *      <body>（循环体）
             * while <condition>（循环条件）
             *
             * 降级后:
             * body:
             * <body>（先执行一次循环体）
             * continue:
             * gotoTrue <condition> body（条件满足则继续循环）
             * break:
             */

            var bodyLabel = GenerateLabel();
            var result = Block(
                node.Syntax,
                Label(node.Syntax, bodyLabel),
                node.Body,
                Label(node.Syntax, node.ContinueLabel),
                GotoTrue(node.Syntax, bodyLabel, node.Condition),
                Label(node.Syntax, node.BreakLabel)
            );

            return RewriteStatement(result);
        }

        protected override BoundStatement RewriteForStatement(BoundForStatement node)
        {
            /*
             * 原始形态:
             * for <var> = <lower> to <upper>（以步长 1 遍历区间的 for 循环）
             *      <body>（循环体）
             *
             * 降级后:
             * {
             *      var <var> = <lower>（初始化循环变量）
             *      let upperBound = <upper>（缓存上界值）
             *      while (<var> <= upperBound)（使用 while 实现循环条件）
             *      {
             *          <body>（执行循环体）
             *          continue:
             *          <var> = <var> + 1（循环变量向上递增）
             *      }
             * }
             */

            var lowerBound = VariableDeclaration(node.Syntax, node.Variable, node.LowerBound);
            var upperBound = ConstantDeclaration(node.Syntax, "upperBound", node.UpperBound);
            var result = Block(
                node.Syntax,
                lowerBound,
                upperBound,
                While(node.Syntax,
                    LessOrEqual(
                        node.Syntax,
                        Variable(node.Syntax, lowerBound),
                        Variable(node.Syntax, upperBound)
                    ),
                    Block(
                        node.Syntax,
                        node.Body,
                        Label(node.Syntax, node.ContinueLabel),
                        Increment(
                            node.Syntax,
                            Variable(node.Syntax, lowerBound)
                    )
                ),
                node.BreakLabel,
                continueLabel: GenerateLabel())
            );


            return RewriteStatement(result);
        }

        protected override BoundStatement RewriteConditionalGotoStatement(BoundConditionalGotoStatement node)
        {
            if (node.Condition.ConstantValue != null)
            {
                var condition = (bool)node.Condition.ConstantValue.Value;
                condition = node.JumpIfTrue ? condition : !condition;
                if (condition)
                    return RewriteStatement(Goto(node.Syntax, node.Label));
                else
                    return RewriteStatement(Nop(node.Syntax));
            }

            return base.RewriteConditionalGotoStatement(node);
        }

        protected override BoundExpression RewriteCompoundAssignmentExpression(BoundCompoundAssignmentExpression node)
        {
            var newNode = (BoundCompoundAssignmentExpression) base.RewriteCompoundAssignmentExpression(node);

            /*
             * 原始形态:
             * a <op>= b
             *
             * 降级后:
             * a = (a <op> b)
             */

            var result = Assignment(
                newNode.Syntax,
                newNode.Variable,
                Binary(
                    newNode.Syntax,
                    Variable(newNode.Syntax, newNode.Variable),
                    newNode.Op,
                    newNode.Expression
                )
            );

            return result;
        }
    }
}