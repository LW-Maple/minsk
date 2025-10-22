using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using Minsk.CodeAnalysis.Binding;
using Minsk.CodeAnalysis.Emit;
using Minsk.CodeAnalysis.Symbols;
using Minsk.CodeAnalysis.Syntax;

// 文件说明: 本文件定义了Compilation，属于核心编译管线，负责协调词法、语法、语义以及执行/发射等阶段。
// 关键信息: 这些类型提供诊断收集、求值或编译入口等通用能力。

namespace Minsk.CodeAnalysis
{
    // Compilation 表示一次完整的编译上下文，负责串联语法树、绑定结果与最终的执行/发射流程。
    // 对脚本模式提供增量编译支持，并缓存绑定后的全局作用域以便重复使用。
    public sealed class Compilation
    {
        private BoundGlobalScope? _globalScope;

        private Compilation(bool isScript, Compilation? previous, params SyntaxTree[] syntaxTrees)
        {
            IsScript = isScript;
            Previous = previous;
            SyntaxTrees = syntaxTrees.ToImmutableArray();
        }

        public static Compilation Create(params SyntaxTree[] syntaxTrees)
        {
            return new Compilation(isScript: false, previous: null, syntaxTrees);
        }

        public static Compilation CreateScript(Compilation? previous, params SyntaxTree[] syntaxTrees)
        {
            return new Compilation(isScript: true, previous, syntaxTrees);
        }

        public bool IsScript { get; }
        public Compilation? Previous { get; }
        public ImmutableArray<SyntaxTree> SyntaxTrees { get; }
        public FunctionSymbol? MainFunction => GlobalScope.MainFunction;
        public ImmutableArray<FunctionSymbol> Functions => GlobalScope.Functions;
        public ImmutableArray<VariableSymbol> Variables => GlobalScope.Variables;

        internal BoundGlobalScope GlobalScope
        {
            get
            {
                if (_globalScope == null)
                {
                    var globalScope = Binder.BindGlobalScope(IsScript, Previous?.GlobalScope, SyntaxTrees);
                    Interlocked.CompareExchange(ref _globalScope, globalScope, null);
                }

                return _globalScope;
            }
        }

        // 枚举当前编译上下文可见的所有符号，包括历史脚本与内置符号，并确保名称唯一。
        public IEnumerable<Symbol> GetSymbols()
        {
            var submission = this;
            var seenSymbolNames = new HashSet<string>();

            var builtinFunctions = BuiltinFunctions.GetAll().ToList();

            while (submission != null)
            {
                foreach (var function in submission.Functions)
                    if (seenSymbolNames.Add(function.Name))
                        yield return function;

                foreach (var variable in submission.Variables)
                    if (seenSymbolNames.Add(variable.Name))
                        yield return variable;

                foreach (var builtin in builtinFunctions)
                    if (seenSymbolNames.Add(builtin.Name))
                        yield return builtin;

                submission = submission.Previous;
            }
        }

        // 绑定程序入口，构建可执行的中间表示。脚本模式下会关联前一个提交产生的程序。
        private BoundProgram GetProgram()
        {
            var previous = Previous == null ? null : Previous.GetProgram();
            return Binder.BindProgram(IsScript, previous, GlobalScope);
        }

        // 对绑定结果进行求值：若存在诊断则立即返回，否则交由 Evaluator 执行并给出结果。
        public EvaluationResult Evaluate(Dictionary<VariableSymbol, object> variables)
        {
            if (GlobalScope.Diagnostics.Any())
                return new EvaluationResult(GlobalScope.Diagnostics, null);

            var program = GetProgram();

            /* 控制流图导出示例：
             * var appPath = Environment.GetCommandLineArgs()[0];
             * var appDirectory = Path.GetDirectoryName(appPath);
             * var cfgPath = Path.Combine(appDirectory, "cfg.dot");
             * var cfgStatement = !program.Statement.Statements.Any() && program.Functions.Any()
             *                       ? program.Functions.Last().Value
             *                       : program.Statement;
             * var cfg = ControlFlowGraph.Create(cfgStatement);
             * using (var streamWriter = new StreamWriter(cfgPath))
             *     cfg.WriteTo(streamWriter);
             */

            if (program.Diagnostics.HasErrors())
                return new EvaluationResult(program.Diagnostics, null);

            var evaluator = new Evaluator(program, variables);
            var value = evaluator.Evaluate();

            return new EvaluationResult(program.Diagnostics, value);
        }

        // 将语法树或函数体以调试形式输出，便于观察绑定和降低后的结构。
        public void EmitTree(TextWriter writer)
        {
            if (GlobalScope.MainFunction != null)
                EmitTree(GlobalScope.MainFunction, writer);
            else if (GlobalScope.ScriptFunction != null)
                EmitTree(GlobalScope.ScriptFunction, writer);
        }

        // 指定函数符号后写出其绑定结果，包含函数签名与对应的语句树。
        public void EmitTree(FunctionSymbol symbol, TextWriter writer)
        {
            var program = GetProgram();
            symbol.WriteTo(writer);
            writer.WriteLine();
            if (!program.Functions.TryGetValue(symbol, out var body))
                return;
            body.WriteTo(writer);
        }

        // TODO: 后续应将引用程序集作为 Compilation 的组成部分，而不是 Emit 方法的参数。
        public ImmutableArray<Diagnostic> Emit(string moduleName, string[] references, string outputPath)
        {
            var parseDiagnostics = SyntaxTrees.SelectMany(st => st.Diagnostics);

            var diagnostics = parseDiagnostics.Concat(GlobalScope.Diagnostics).ToImmutableArray();
            if (diagnostics.HasErrors())
                return diagnostics;

            var program = GetProgram();
            return Emitter.Emit(program, moduleName, references, outputPath);
        }
    }
}
