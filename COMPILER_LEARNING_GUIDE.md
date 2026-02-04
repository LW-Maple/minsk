# Minsk 编译器学习指南

> 一份面向编译原理初学者的详细教程

## 目录

- [1. 编译器简介](#1-编译器简介)
- [2. 词法分析 (Lexing)](#2-词法分析-lexing)
- [3. 语法分析 (Parsing)](#3-语法分析-parsing)
- [4. 语义分析 (Binding)](#4-语义分析-binding)
- [5. 中间代码降低 (Lowering)](#5-中间代码降低-lowering)
- [6. 执行与代码生成](#6-执行与代码生成)
- [7. 完整编译流程](#7-完整编译流程)
- [8. 工具与示例](#8-工具与示例)
- [9. 架构要点与扩展指南](#9-架构要点与扩展指南)
- [10. 学习路线建议](#10-学习路线建议)

---

## 1. 编译器简介

### 1.1 什么是编译器

编译器是一种特殊的程序,它的输入是用某种编程语言编写的源代码,输出是可以在计算机上执行的机器代码或字节码。简单来说,编译器就是"翻译官",将人类可读的代码翻译成计算机可执行的指令。

**编译器 vs 解释器:**

- **编译器**: 一次性翻译全部代码,生成可执行文件 (如 C、C++、Java 编译器)
- **解释器**: 逐行读取并立即执行代码 (如 Python、JavaScript 解释器)
- **混合模式**: 有些语言两者兼有 (如 Java 先编译成字节码,再由 JVM 解释执行)

### 1.2 Minsk 项目介绍

Minsk 是一个用 C# 编写的手写编译器,旨在教学编译原理的核心概念。它实现了一个简单但完整的编程语言,包含:

- **基本数据类型**: 整数(int)、字符串(string)、布尔值(bool)
- **控制结构**: if/else、while、for、do-while
- **函数**: 函数声明、调用、参数传递、返回值
- **变量**: 变量声明(let/var)、赋值、作用域
- **表达式**: 算术运算、逻辑运算、比较运算

**项目位置**: `/home/engine/project/src/Minsk/`

Minsk 既可以**解释执行**代码(通过 Evaluator),也可以**编译生成** .NET 可执行文件(通过 Emitter)。

### 1.3 编译器的典型阶段

一个完整的编译器通常包含以下阶段:

```
源代码
  ↓
[词法分析] → Token 流
  ↓
[语法分析] → 抽象语法树 (AST)
  ↓
[语义分析] → 带类型信息的绑定树
  ↓
[中间代码优化] → 简化的中间表示 (IR)
  ↓
[代码生成] → 目标代码 (机器码/字节码)
```

Minsk 完整实现了这些阶段,我们将逐一深入讲解。

---

## 2. 词法分析 (Lexing)

### 2.1 什么是词法分析

词法分析是编译的第一步,将源代码这个**字符流**拆分成有意义的**词法单元(Token)**。

**类比**: 就像阅读英文句子,我们首先识别出单词 "The"、"cat"、"runs",而不是一个个字母 't' 'h' 'e'。

**源代码示例:**
```
let x = 10 + 20
```

**Token 流:**
```
LetKeyword, IdentifierToken("x"), EqualsToken, NumberToken(10), PlusToken, NumberToken(20)
```

### 2.2 核心概念

#### **SyntaxKind** - Token 的类型枚举

**位置**: `src/Minsk/CodeAnalysis/Syntax/SyntaxKind.cs`

SyntaxKind 定义了所有可能的 Token 类型:

```csharp
public enum SyntaxKind
{
    // Tokens (词法标记)
    NumberToken,      // 数字: 123
    StringToken,      // 字符串: "hello"
    IdentifierToken,  // 标识符: x, myVariable
    PlusToken,        // 运算符: +
    EqualsToken,      // 赋值: =
    
    // Keywords (关键字)
    LetKeyword,       // let
    IfKeyword,        // if
    WhileKeyword,     // while
    FunctionKeyword,  // function
    
    // Trivia (附加信息)
    WhitespaceTrivia,        // 空格、制表符
    LineBreakTrivia,         // 换行
    SingleLineCommentTrivia, // 单行注释 //
    MultiLineCommentTrivia,  // 多行注释 /* */
    
    // ... 更多类型
}
```

#### **SyntaxToken** - 具体的 Token 对象

每个 Token 包含:
- **Kind**: Token 类型
- **Text**: 原始文本
- **Value**: 解析后的值 (如数字 Token 的整数值)
- **Position**: 在源代码中的位置
- **LeadingTrivia / TrailingTrivia**: 前后的空白和注释

#### **SyntaxTrivia** - 附加信息

Trivia 是对编译不重要但对格式化和错误提示有用的信息,如:
- 空格和制表符
- 换行符
- 注释

### 2.3 Lexer 类的工作原理

**位置**: `src/Minsk/CodeAnalysis/Syntax/Lexer.cs`

Lexer 逐字符扫描源代码,识别 Token:

```csharp
internal sealed class Lexer
{
    private readonly SourceText _text;  // 源代码
    private int _position;              // 当前位置
    
    // 主入口: 返回下一个 Token
    public SyntaxToken Lex()
    {
        ReadTrivia(leading: true);      // 读取前导 Trivia
        ReadToken();                     // 读取 Token 本体
        ReadTrivia(leading: false);     // 读取尾随 Trivia
        return new SyntaxToken(...);
    }
    
    private void ReadToken()
    {
        switch (Current)  // 根据当前字符决定 Token 类型
        {
            case '+': 
                _kind = SyntaxKind.PlusToken;
                _position++;
                break;
            case '0': case '1': ... case '9':
                ReadNumber();  // 读取数字
                break;
            case '"':
                ReadString();  // 读取字符串
                break;
            // ... 更多情况
        }
    }
}
```

**关键方法:**

1. **ReadNumber()**: 连续读取数字字符,解析为整数
2. **ReadString()**: 处理字符串字面量,支持 `""` 转义
3. **ReadIdentifierOrKeyword()**: 读取标识符,判断是否为关键字
4. **ReadTrivia()**: 跳过空白和注释

**错误处理示例:**
```csharp
// 遇到非法字符时报告错误
_diagnostics.ReportBadCharacter(location, Current);
```

---

## 3. 语法分析 (Parsing)

### 3.1 什么是语法分析

语法分析根据语言的**文法规则**,将 Token 流组织成**抽象语法树 (AST)**。

**类比**: 词法分析识别出单词,语法分析理解句子结构 — "The cat runs" 是 "主语-动词" 结构。

**Token 流:**
```
LetKeyword, IdentifierToken("x"), EqualsToken, NumberToken(10)
```

**AST:**
```
VariableDeclaration
  ├─ Identifier: "x"
  └─ Initializer: LiteralExpression(10)
```

### 3.2 递归下降解析器

**位置**: `src/Minsk/CodeAnalysis/Syntax/Parser.cs`

Minsk 使用**递归下降解析器**,为每个语法规则编写一个方法:

```csharp
internal sealed class Parser
{
    private readonly ImmutableArray<SyntaxToken> _tokens;
    private int _position;
    
    private SyntaxToken Current => Peek(0);
    
    // 解析语句
    private StatementSyntax ParseStatement()
    {
        switch (Current.Kind)
        {
            case SyntaxKind.OpenBraceToken:
                return ParseBlockStatement();
            case SyntaxKind.LetKeyword:
            case SyntaxKind.VarKeyword:
                return ParseVariableDeclaration();
            case SyntaxKind.IfKeyword:
                return ParseIfStatement();
            case SyntaxKind.WhileKeyword:
                return ParseWhileStatement();
            default:
                return ParseExpressionStatement();
        }
    }
    
    // 解析 if 语句
    private IfStatementSyntax ParseIfStatement()
    {
        var keyword = MatchToken(SyntaxKind.IfKeyword);
        var condition = ParseExpression();
        var statement = ParseStatement();
        var elseClause = ParseOptionalElseClause();
        return new IfStatementSyntax(keyword, condition, statement, elseClause);
    }
}
```

### 3.3 表达式优先级处理

表达式解析需要处理运算符优先级,Minsk 使用**运算符优先级攀升法**:

```csharp
// 解析二元表达式,考虑优先级
private ExpressionSyntax ParseBinaryExpression(int parentPrecedence = 0)
{
    var left = ParsePrimaryExpression();
    
    while (true)
    {
        var precedence = Current.Kind.GetBinaryOperatorPrecedence();
        if (precedence == 0 || precedence <= parentPrecedence)
            break;
            
        var operatorToken = NextToken();
        var right = ParseBinaryExpression(precedence);
        left = new BinaryExpressionSyntax(left, operatorToken, right);
    }
    
    return left;
}
```

**优先级示例:**
- `1 + 2 * 3` 解析为 `1 + (2 * 3)` 而非 `(1 + 2) * 3`
- 乘法 `*` 优先级高于加法 `+`

### 3.4 错误恢复

Parser 遇到错误时不会立即崩溃,而是尝试恢复:

```csharp
private SyntaxToken MatchToken(SyntaxKind kind)
{
    if (Current.Kind == kind)
        return NextToken();
    
    // 报告错误,但返回合成的占位 Token,继续解析
    _diagnostics.ReportUnexpectedToken(Current.Location, Current.Kind, kind);
    return new SyntaxToken(_syntaxTree, kind, Current.Position, null, null, ...);
}
```

这样即使代码有语法错误,编译器也能继续检查后续代码,一次性报告多个错误。

### 3.5 语法树节点类型

**位置**: `src/Minsk/CodeAnalysis/Syntax/` 目录

常见节点类型:
- **ExpressionSyntax**: 表达式基类
  - `LiteralExpressionSyntax`: 字面量 (数字、字符串、布尔值)
  - `BinaryExpressionSyntax`: 二元表达式 (a + b)
  - `UnaryExpressionSyntax`: 一元表达式 (-a, !b)
  - `CallExpressionSyntax`: 函数调用
- **StatementSyntax**: 语句基类
  - `BlockStatementSyntax`: 语句块 { ... }
  - `VariableDeclarationSyntax`: 变量声明
  - `IfStatementSyntax`: if 语句
  - `WhileStatementSyntax`: while 循环

---

## 4. 语义分析 (Binding)

### 4.1 什么是语义分析

语法分析只检查代码是否符合文法规则,语义分析则检查代码是否**有意义**:

- 变量是否声明后使用?
- 类型是否匹配? (如不能把字符串赋值给整数变量)
- 函数调用的参数个数和类型是否正确?
- 变量作用域是否正确?

**语义分析的输出**: 带有类型信息和符号绑定的**绑定树 (Bound Tree)**。

### 4.2 符号表 (Symbol Table)

**位置**: `src/Minsk/CodeAnalysis/Symbols/`

符号表记录所有声明的变量、函数等实体:

```csharp
// 符号基类
public abstract class Symbol
{
    public string Name { get; }
    public abstract SymbolKind Kind { get; }
}

// 变量符号
public sealed class VariableSymbol : Symbol
{
    public TypeSymbol Type { get; }     // 变量类型
    public bool IsReadOnly { get; }     // 是否只读 (let vs var)
}

// 函数符号
public sealed class FunctionSymbol : Symbol
{
    public ImmutableArray<ParameterSymbol> Parameters { get; }
    public TypeSymbol Type { get; }     // 返回类型
}

// 类型符号
public sealed class TypeSymbol : Symbol
{
    public static TypeSymbol Int { get; }     // int 类型
    public static TypeSymbol Bool { get; }    // bool 类型
    public static TypeSymbol String { get; }  // string 类型
    public static TypeSymbol Void { get; }    // void 类型
}
```

### 4.3 Binder 类 - 语义绑定的核心

**位置**: `src/Minsk/CodeAnalysis/Binding/Binder.cs`

Binder 遍历 AST,为每个节点附加类型信息和符号引用:

```csharp
internal sealed class Binder
{
    private BoundScope _scope;  // 当前作用域
    private readonly DiagnosticBag _diagnostics;
    
    // 绑定表达式
    private BoundExpression BindExpression(ExpressionSyntax syntax)
    {
        switch (syntax.Kind)
        {
            case SyntaxKind.LiteralExpression:
                return BindLiteralExpression((LiteralExpressionSyntax)syntax);
            case SyntaxKind.BinaryExpression:
                return BindBinaryExpression((BinaryExpressionSyntax)syntax);
            case SyntaxKind.NameExpression:
                return BindNameExpression((NameExpressionSyntax)syntax);
            // ...
        }
    }
    
    // 绑定变量引用
    private BoundExpression BindNameExpression(NameExpressionSyntax syntax)
    {
        var name = syntax.IdentifierToken.Text;
        
        // 在符号表中查找变量
        if (!_scope.TryLookupVariable(name, out var variable))
        {
            _diagnostics.ReportUndefinedName(syntax.IdentifierToken.Location, name);
            return new BoundErrorExpression();  // 返回错误表达式
        }
        
        return new BoundVariableExpression(variable);
    }
    
    // 绑定二元表达式 (类型检查)
    private BoundExpression BindBinaryExpression(BinaryExpressionSyntax syntax)
    {
        var boundLeft = BindExpression(syntax.Left);
        var boundRight = BindExpression(syntax.Right);
        var boundOperator = BoundBinaryOperator.Bind(syntax.OperatorToken.Kind, 
                                                      boundLeft.Type, 
                                                      boundRight.Type);
        
        if (boundOperator == null)
        {
            // 报告类型不匹配错误
            _diagnostics.ReportUndefinedBinaryOperator(
                syntax.OperatorToken.Location,
                syntax.OperatorToken.Text,
                boundLeft.Type,
                boundRight.Type);
            return new BoundErrorExpression();
        }
        
        return new BoundBinaryExpression(boundLeft, boundOperator, boundRight);
    }
}
```

### 4.4 作用域管理

BoundScope 形成一个链式结构,支持嵌套作用域:

```csharp
internal sealed class BoundScope
{
    private readonly BoundScope? _parent;  // 父作用域
    private readonly Dictionary<string, VariableSymbol> _variables;
    
    // 查找变量: 先查当前作用域,再查父作用域
    public bool TryLookupVariable(string name, out VariableSymbol variable)
    {
        if (_variables.TryGetValue(name, out variable))
            return true;
            
        if (_parent != null)
            return _parent.TryLookupVariable(name, out variable);
            
        return false;
    }
}
```

**示例:**
```javascript
let x = 10;         // 全局作用域
{
    let y = 20;     // 内层作用域
    print(x + y);   // 可以访问 x 和 y
}
print(y);           // 错误: y 不在作用域内
```

### 4.5 DiagnosticBag - 诊断系统

**位置**: `src/Minsk/CodeAnalysis/DiagnosticBag.cs`

编译器的所有错误和警告都记录在 DiagnosticBag 中:

```csharp
internal sealed class DiagnosticBag
{
    private readonly List<Diagnostic> _diagnostics = new List<Diagnostic>();
    
    public void ReportUndefinedName(TextLocation location, string name)
    {
        var message = $"Variable '{name}' doesn't exist.";
        Report(location, message);
    }
    
    public void ReportCannotConvert(TextLocation location, TypeSymbol fromType, TypeSymbol toType)
    {
        var message = $"Cannot convert type '{fromType}' to '{toType}'.";
        Report(location, message);
    }
}
```

每个 Diagnostic 包含:
- **Location**: 错误位置 (文件名、行号、列号)
- **Message**: 错误描述
- **IsError / IsWarning**: 错误级别

---

## 5. 中间代码降低 (Lowering)

### 5.1 什么是 Lowering

Lowering 将高级语法结构转换为更简单的、更接近机器执行的形式。

**主要目标:**
- 消除高级控制结构 (如 while、for)
- 使用显式的 goto 和 label 表达控制流
- 简化后续的代码生成和优化

**位置**: `src/Minsk/CodeAnalysis/Lowering/Lowerer.cs`

### 5.2 控制流展开示例

#### **While 循环转换**

**原始代码:**
```javascript
while (condition) {
    body
}
```

**降低后:**
```
Label_Check:
    if (!condition) goto Label_End
    body
    goto Label_Check
Label_End:
```

#### **For 循环转换**

**原始代码:**
```javascript
for (i = 1 to 10) {
    body
}
```

**降低后:**
```
i = 1
Label_Check:
    if (i > 10) goto Label_End
    body
    i = i + 1
    goto Label_Check
Label_End:
```

### 5.3 Lowerer 实现

```csharp
internal sealed class Lowerer : BoundTreeRewriter
{
    private int _labelCount;
    
    private BoundLabel GenerateLabel()
    {
        return new BoundLabel($"Label{++_labelCount}");
    }
    
    // 重写 while 语句
    protected override BoundStatement RewriteWhileStatement(BoundWhileStatement node)
    {
        // while <condition>
        //     <body>
        //
        // ---->
        //
        // Label_Check:
        //     gotoFalse <condition> Label_End
        //     <body>
        //     goto Label_Check
        // Label_End:
        
        var checkLabel = GenerateLabel();
        var endLabel = GenerateLabel();
        
        var gotoCheck = Goto(checkLabel);
        var checkLabelStatement = Label(checkLabel);
        var gotoFalse = GotoFalse(endLabel, node.Condition);
        var bodyStatement = node.Body;
        var endLabelStatement = Label(endLabel);
        
        return Block(
            gotoCheck,
            checkLabelStatement,
            gotoFalse,
            bodyStatement,
            gotoCheck,
            endLabelStatement
        );
    }
}
```

### 5.4 死代码消除

Lowerer 还会移除永远不会执行的代码:

```csharp
private static BoundBlockStatement RemoveDeadCode(BoundBlockStatement node)
{
    // 构建控制流图
    var controlFlow = ControlFlowGraph.Create(node);
    
    // 标记所有可达语句
    var reachableStatements = new HashSet<BoundStatement>(
        controlFlow.Blocks.SelectMany(b => b.Statements));
    
    // 移除不可达语句
    var builder = node.Statements.ToBuilder();
    for (int i = builder.Count - 1; i >= 0; i--)
    {
        if (!reachableStatements.Contains(builder[i]))
            builder.RemoveAt(i);
    }
    
    return new BoundBlockStatement(node.Syntax, builder.ToImmutable());
}
```

**示例:**
```javascript
function test() {
    return 1;
    print("unreachable");  // 死代码,将被移除
}
```

---

## 6. 执行与代码生成

Minsk 支持两种运行方式: **解释执行** 和 **编译为 .NET 程序集**。

### 6.1 解释执行 - Evaluator

**位置**: `src/Minsk/CodeAnalysis/Evaluator.cs`

Evaluator 直接遍历绑定树并计算结果,无需生成机器码:

```csharp
internal sealed class Evaluator
{
    private readonly BoundProgram _program;
    private readonly Dictionary<VariableSymbol, object> _globals;  // 全局变量
    private readonly Stack<Dictionary<VariableSymbol, object>> _locals;  // 局部变量栈
    
    // 执行入口
    public object? Evaluate()
    {
        var function = _program.MainFunction ?? _program.ScriptFunction;
        var body = _functions[function];
        return EvaluateStatement(body);
    }
    
    // 执行语句块
    private object? EvaluateStatement(BoundBlockStatement body)
    {
        // 建立 label 到索引的映射
        var labelToIndex = new Dictionary<BoundLabel, int>();
        for (var i = 0; i < body.Statements.Length; i++)
        {
            if (body.Statements[i] is BoundLabelStatement l)
                labelToIndex.Add(l.Label, i + 1);
        }
        
        var index = 0;
        while (index < body.Statements.Length)
        {
            var s = body.Statements[index];
            
            switch (s.Kind)
            {
                case BoundNodeKind.VariableDeclaration:
                    EvaluateVariableDeclaration((BoundVariableDeclaration)s);
                    index++;
                    break;
                case BoundNodeKind.GotoStatement:
                    var gs = (BoundGotoStatement)s;
                    index = labelToIndex[gs.Label];  // 跳转
                    break;
                case BoundNodeKind.ConditionalGotoStatement:
                    var cgs = (BoundConditionalGotoStatement)s;
                    var condition = (bool)EvaluateExpression(cgs.Condition);
                    if (condition == cgs.JumpIfTrue)
                        index = labelToIndex[cgs.Label];
                    else
                        index++;
                    break;
                case BoundNodeKind.ReturnStatement:
                    var rs = (BoundReturnStatement)s;
                    _lastValue = rs.Expression == null ? null : EvaluateExpression(rs.Expression);
                    return _lastValue;
                // ...
            }
        }
        
        return _lastValue;
    }
    
    // 计算表达式
    private object EvaluateExpression(BoundExpression node)
    {
        switch (node.Kind)
        {
            case BoundNodeKind.LiteralExpression:
                return ((BoundLiteralExpression)node).Value;
            case BoundNodeKind.VariableExpression:
                return EvaluateVariableExpression((BoundVariableExpression)node);
            case BoundNodeKind.BinaryExpression:
                return EvaluateBinaryExpression((BoundBinaryExpression)node);
            // ...
        }
    }
    
    // 计算二元表达式
    private object EvaluateBinaryExpression(BoundBinaryExpression b)
    {
        var left = EvaluateExpression(b.Left);
        var right = EvaluateExpression(b.Right);
        
        switch (b.Op.Kind)
        {
            case BoundBinaryOperatorKind.Addition:
                if (b.Type == TypeSymbol.Int)
                    return (int)left + (int)right;
                else
                    return (string)left + (string)right;
            case BoundBinaryOperatorKind.Subtraction:
                return (int)left - (int)right;
            case BoundBinaryOperatorKind.Multiplication:
                return (int)left * (int)right;
            // ...
        }
    }
}
```

**栈帧管理:**
- 函数调用时压入新的局部变量字典
- 函数返回时弹出

### 6.2 代码生成 - Emitter

**位置**: `src/Minsk/CodeAnalysis/Emit/Emitter.cs`

Emitter 使用 **Mono.Cecil** 库生成 .NET IL 代码:

```csharp
internal sealed class Emitter
{
    private readonly AssemblyDefinition _assemblyDefinition;
    private readonly Dictionary<FunctionSymbol, MethodDefinition> _methods;
    private readonly Dictionary<VariableSymbol, VariableDefinition> _locals;
    
    public static ImmutableArray<Diagnostic> Emit(BoundProgram program, 
                                                    string moduleName, 
                                                    string[] references, 
                                                    string outputPath)
    {
        var emitter = new Emitter(moduleName, references);
        return emitter.Emit(program, outputPath);
    }
    
    private ImmutableArray<Diagnostic> Emit(BoundProgram program, string outputPath)
    {
        // 创建类型定义
        _typeDefinition = new TypeDefinition("", "Program", 
            TypeAttributes.Abstract | TypeAttributes.Sealed,
            _knownTypes[TypeSymbol.Any]);
        _assemblyDefinition.MainModule.Types.Add(_typeDefinition);
        
        // 为每个函数生成方法
        foreach (var functionWithBody in program.Functions)
            EmitFunctionDeclaration(functionWithBody.Key);
        
        // 生成方法体
        foreach (var functionWithBody in program.Functions)
            EmitFunctionBody(functionWithBody.Key, functionWithBody.Value);
        
        // 设置入口点
        if (program.MainFunction != null)
            _assemblyDefinition.EntryPoint = _methods[program.MainFunction];
        
        // 写入文件
        _assemblyDefinition.Write(outputPath);
        
        return _diagnostics.ToImmutableArray();
    }
    
    private void EmitFunctionBody(FunctionSymbol function, BoundBlockStatement body)
    {
        var method = _methods[function];
        var ilProcessor = method.Body.GetILProcessor();
        
        // 为每条语句生成 IL 指令
        foreach (var statement in body.Statements)
            EmitStatement(ilProcessor, statement);
    }
    
    private void EmitStatement(ILProcessor ilProcessor, BoundStatement statement)
    {
        switch (statement.Kind)
        {
            case BoundNodeKind.VariableDeclaration:
                EmitVariableDeclaration(ilProcessor, (BoundVariableDeclaration)statement);
                break;
            case BoundNodeKind.GotoStatement:
                EmitGotoStatement(ilProcessor, (BoundGotoStatement)statement);
                break;
            // ...
        }
    }
    
    private void EmitExpression(ILProcessor ilProcessor, BoundExpression expression)
    {
        switch (expression.Kind)
        {
            case BoundNodeKind.LiteralExpression:
                EmitLiteralExpression(ilProcessor, (BoundLiteralExpression)expression);
                break;
            case BoundNodeKind.BinaryExpression:
                EmitBinaryExpression(ilProcessor, (BoundBinaryExpression)expression);
                break;
            // ...
        }
    }
    
    private void EmitBinaryExpression(ILProcessor ilProcessor, BoundBinaryExpression expression)
    {
        EmitExpression(ilProcessor, expression.Left);   // 计算左操作数
        EmitExpression(ilProcessor, expression.Right);  // 计算右操作数
        
        // 生成相应的 IL 指令
        if (expression.Op.Kind == BoundBinaryOperatorKind.Addition)
        {
            if (expression.Type == TypeSymbol.Int)
                ilProcessor.Emit(OpCodes.Add);  // 整数加法
            else
                ilProcessor.Emit(OpCodes.Call, _stringConcat2Reference);  // 字符串连接
        }
        else if (expression.Op.Kind == BoundBinaryOperatorKind.Subtraction)
            ilProcessor.Emit(OpCodes.Sub);
        // ...
    }
}
```

**Mono.Cecil 简介:**
- 一个用于读写 .NET 程序集的库
- 可以动态生成 IL 代码
- 类似于 .NET 的 Reflection.Emit,但功能更强大

---

## 7. 完整编译流程

### 7.1 Compilation 类 - 编译管线的入口

**位置**: `src/Minsk/CodeAnalysis/Compilation.cs`

Compilation 协调所有编译阶段:

```csharp
public sealed class Compilation
{
    public ImmutableArray<SyntaxTree> SyntaxTrees { get; }
    private BoundGlobalScope? _globalScope;
    
    // 创建编译实例
    public static Compilation Create(params SyntaxTree[] syntaxTrees)
    {
        return new Compilation(isScript: false, previous: null, syntaxTrees);
    }
    
    // 延迟绑定: 首次访问时才执行语义分析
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
    
    // 解释执行
    public EvaluationResult Evaluate(Dictionary<VariableSymbol, object> variables)
    {
        if (GlobalScope.Diagnostics.Any())
            return new EvaluationResult(GlobalScope.Diagnostics, null);
        
        var program = GetProgram();
        
        if (program.Diagnostics.HasErrors())
            return new EvaluationResult(program.Diagnostics, null);
        
        var evaluator = new Evaluator(program, variables);
        var value = evaluator.Evaluate();
        
        return new EvaluationResult(program.Diagnostics, value);
    }
    
    // 编译为程序集
    public ImmutableArray<Diagnostic> Emit(string moduleName, string[] references, string outputPath)
    {
        var diagnostics = SyntaxTrees.SelectMany(st => st.Diagnostics)
                                      .Concat(GlobalScope.Diagnostics)
                                      .ToImmutableArray();
        
        if (diagnostics.HasErrors())
            return diagnostics;
        
        var program = GetProgram();
        return Emitter.Emit(program, moduleName, references, outputPath);
    }
    
    private BoundProgram GetProgram()
    {
        var previous = Previous == null ? null : Previous.GetProgram();
        return Binder.BindProgram(IsScript, previous, GlobalScope);
    }
}
```

### 7.2 完整流程图

```
[源代码文件 (.ms)]
        ↓
    SourceText
        ↓
   ┌─────────────────┐
   │  Lexer (词法)   │  → Token 流
   └─────────────────┘
        ↓
   ┌─────────────────┐
   │ Parser (语法)   │  → SyntaxTree (AST)
   └─────────────────┘
        ↓
   ┌─────────────────┐
   │ Binder (语义)   │  → BoundTree + 符号表
   └─────────────────┘
        ↓
   ┌─────────────────┐
   │ Lowerer (降低)  │  → 简化的 BoundTree
   └─────────────────┘
        ↓
    ┌───────┴────────┐
    ↓                ↓
[Evaluator]    [Emitter]
 解释执行        生成 IL
    ↓                ↓
  结果值          .exe 文件
```

### 7.3 使用示例

```csharp
// 1. 解析源代码
var sourceText = SourceText.From(File.ReadAllText("program.ms"));
var syntaxTree = SyntaxTree.Parse(sourceText);

// 2. 创建编译实例
var compilation = Compilation.Create(syntaxTree);

// 3. 检查诊断
var diagnostics = compilation.GlobalScope.Diagnostics;
if (diagnostics.Any())
{
    foreach (var diagnostic in diagnostics)
        Console.WriteLine(diagnostic);
    return;
}

// 4a. 解释执行
var variables = new Dictionary<VariableSymbol, object>();
var result = compilation.Evaluate(variables);
Console.WriteLine(result.Value);

// 4b. 或者编译为可执行文件
var references = new[] { typeof(object).Assembly.Location };
compilation.Emit("MyProgram", references, "output.exe");
```

---

## 8. 工具与示例

### 8.1 msc - Minsk 编译器

**位置**: `src/msc/Program.cs`

msc 是命令行编译器,将 .ms 文件编译为 .NET 可执行文件:

**使用方法:**
```bash
./msc.sh hello.ms -o hello.exe
./hello.exe
```

**主要功能:**
- 读取多个源文件
- 解析命令行参数 (使用 Mono.Options)
- 调用 Compilation.Emit() 生成程序集
- 处理引用程序集 (-r 选项)

### 8.2 msi - Minsk 交互环境 (REPL)

**位置**: `src/msi/MinskRepl.cs`

msi 是交互式解释器,类似于 Python 的 REPL:

**启动方式:**
```bash
./msi.sh
```

**特性:**
- 逐行输入代码并立即执行
- 语法高亮显示
- 命令历史记录 (持久化到磁盘)
- 元命令:
  - `#showTree` - 显示语法树
  - `#showProgram` - 显示绑定树
  - `#cls` - 清屏
  - `#reset` - 重置环境

**实现原理:**
- 使用增量编译: 每次提交都基于上一次的 Compilation
- 支持多行输入 (检测语句是否完整)
- 错误后可以继续输入

**示例会话:**
```
» let x = 10
» let y = 20
» x + y
30
» function greet(name: string) { print("Hello " + name) }
» greet("World")
Hello World
```

### 8.3 hello.ms 示例分析

**位置**: `samples/hello/hello.ms`

```javascript
function main()
{
    print("What's your name?")
    let name = input()
    print("Hello " + name + "!")
}
```

**编译过程剖析:**

1. **词法分析生成的 Token 流:**
   ```
   FunctionKeyword, IdentifierToken("main"), OpenParenthesisToken, 
   CloseParenthesisToken, OpenBraceToken, 
   IdentifierToken("print"), OpenParenthesisToken, 
   StringToken("What's your name?"), CloseParenthesisToken, ...
   ```

2. **语法树 (简化):**
   ```
   CompilationUnit
     └─ FunctionDeclaration: main
         └─ BlockStatement
             ├─ ExpressionStatement
             │   └─ CallExpression: print("What's your name?")
             ├─ VariableDeclaration: name
             │   └─ CallExpression: input()
             └─ ExpressionStatement
                 └─ CallExpression: print(...)
   ```

3. **绑定后的符号:**
   - `main`: FunctionSymbol (返回类型 void)
   - `name`: VariableSymbol (类型 string, 只读)
   - `print`: BuiltinFunctionSymbol
   - `input`: BuiltinFunctionSymbol

4. **生成的 IL (伪代码):**
   ```il
   .method public static void Main()
   {
       ldstr "What's your name?"
       call void [mscorlib]System.Console::WriteLine(string)
       
       call string [mscorlib]System.Console::ReadLine()
       stloc.0  // 存储到局部变量 0 (name)
       
       ldstr "Hello "
       ldloc.0  // 加载 name
       ldstr "!"
       call string [mscorlib]System.String::Concat(string, string, string)
       call void [mscorlib]System.Console::WriteLine(string)
       
       ret
   }
   ```

---

## 9. 架构要点与扩展指南

### 9.1 关键设计模式

#### **访问者模式 (Visitor Pattern)**

所有语法树和绑定树节点都支持访问:

```csharp
public abstract class BoundNode
{
    public abstract BoundNodeKind Kind { get; }
}

// 访问者基类
internal abstract class BoundTreeRewriter
{
    public virtual BoundStatement RewriteStatement(BoundStatement node)
    {
        switch (node.Kind)
        {
            case BoundNodeKind.BlockStatement:
                return RewriteBlockStatement((BoundBlockStatement)node);
            case BoundNodeKind.VariableDeclaration:
                return RewriteVariableDeclaration((BoundVariableDeclaration)node);
            // ...
        }
    }
    
    protected virtual BoundStatement RewriteBlockStatement(BoundBlockStatement node)
    {
        // 默认实现: 重写所有子语句
        var builder = ImmutableArray.CreateBuilder<BoundStatement>();
        foreach (var statement in node.Statements)
        {
            var newStatement = RewriteStatement(statement);
            builder.Add(newStatement);
        }
        return new BoundBlockStatement(node.Syntax, builder.ToImmutable());
    }
}
```

**用途:**
- Lowerer 继承 BoundTreeRewriter 转换绑定树
- Evaluator 遍历绑定树执行
- Emitter 遍历绑定树生成代码

#### **不可变数据结构**

所有节点都是不可变的:

```csharp
public sealed class BoundBinaryExpression : BoundExpression
{
    public BoundBinaryExpression(BoundExpression left, 
                                  BoundBinaryOperator op, 
                                  BoundExpression right)
    {
        Left = left;
        Op = op;
        Right = right;
    }
    
    public BoundExpression Left { get; }  // 只读属性
    public BoundBinaryOperator Op { get; }
    public BoundExpression Right { get; }
}
```

**优势:**
- 线程安全
- 易于缓存和重用
- 便于推理程序行为

#### **诊断收集**

编译器不会在遇到第一个错误时停止,而是继续分析并收集所有错误:

```csharp
// 每个阶段都维护一个 DiagnosticBag
private readonly DiagnosticBag _diagnostics = new DiagnosticBag();

// 遇到错误时记录,而非抛出异常
_diagnostics.ReportUndefinedName(location, name);

// 最后统一报告
foreach (var diagnostic in compilation.GetDiagnostics())
    Console.WriteLine(diagnostic);
```

### 9.2 源代码生成器

**位置**: `src/Minsk.Generators/`

Minsk 使用 Roslyn 源代码生成器自动生成代码:

**SyntaxNodeGetChildrenGenerator**:
- 为每个语法节点自动生成 `GetChildren()` 方法
- 通过反射节点属性实现遍历

**好处:**
- 减少重复代码
- 编译时生成,无运行时开销

### 9.3 如何添加新特性

以添加 **数组支持** 为例:

#### **1. 扩展词法分析**

```csharp
// SyntaxKind.cs - 添加新 Token
OpenBracketToken,      // [
CloseBracketToken,     // ]

// Lexer.cs - 识别新字符
case '[':
    _kind = SyntaxKind.OpenBracketToken;
    _position++;
    break;
case ']':
    _kind = SyntaxKind.CloseBracketToken;
    _position++;
    break;
```

#### **2. 扩展语法分析**

```csharp
// SyntaxKind.cs - 添加新节点类型
ArrayLiteralExpression,
ArrayAccessExpression,

// 定义新语法节点
public sealed class ArrayLiteralExpressionSyntax : ExpressionSyntax
{
    public SyntaxToken OpenBracketToken { get; }
    public SeparatedSyntaxList<ExpressionSyntax> Elements { get; }
    public SyntaxToken CloseBracketToken { get; }
}

// Parser.cs - 解析数组字面量
private ExpressionSyntax ParseArrayLiteralExpression()
{
    var openBracket = MatchToken(SyntaxKind.OpenBracketToken);
    var elements = ParseSeparatedList(ParseExpression, SyntaxKind.CommaToken);
    var closeBracket = MatchToken(SyntaxKind.CloseBracketToken);
    return new ArrayLiteralExpressionSyntax(openBracket, elements, closeBracket);
}
```

#### **3. 扩展语义分析**

```csharp
// TypeSymbol.cs - 添加数组类型
public sealed class ArrayTypeSymbol : TypeSymbol
{
    public TypeSymbol ElementType { get; }
}

// Binder.cs - 绑定数组表达式
private BoundExpression BindArrayLiteralExpression(ArrayLiteralExpressionSyntax syntax)
{
    var boundElements = ImmutableArray.CreateBuilder<BoundExpression>();
    TypeSymbol? elementType = null;
    
    foreach (var element in syntax.Elements)
    {
        var boundElement = BindExpression(element);
        boundElements.Add(boundElement);
        
        if (elementType == null)
            elementType = boundElement.Type;
        else if (elementType != boundElement.Type)
            _diagnostics.ReportArrayElementTypeMismatch(element.Location, 
                                                         elementType, 
                                                         boundElement.Type);
    }
    
    var arrayType = new ArrayTypeSymbol(elementType ?? TypeSymbol.Error);
    return new BoundArrayLiteralExpression(arrayType, boundElements.ToImmutable());
}
```

#### **4. 扩展执行/生成**

```csharp
// Evaluator.cs - 解释执行数组
private object EvaluateArrayLiteralExpression(BoundArrayLiteralExpression node)
{
    var elements = new object[node.Elements.Length];
    for (int i = 0; i < elements.Length; i++)
        elements[i] = EvaluateExpression(node.Elements[i]);
    return elements;
}

// Emitter.cs - 生成数组的 IL
private void EmitArrayLiteralExpression(ILProcessor ilProcessor, 
                                         BoundArrayLiteralExpression expression)
{
    // ldc.i4 <length>
    ilProcessor.Emit(OpCodes.Ldc_I4, expression.Elements.Length);
    
    // newarr <elementType>
    var elementType = _knownTypes[expression.ElementType];
    ilProcessor.Emit(OpCodes.Newarr, elementType);
    
    // 初始化每个元素
    for (int i = 0; i < expression.Elements.Length; i++)
    {
        ilProcessor.Emit(OpCodes.Dup);        // 复制数组引用
        ilProcessor.Emit(OpCodes.Ldc_I4, i);  // 索引
        EmitExpression(ilProcessor, expression.Elements[i]);  // 元素值
        ilProcessor.Emit(OpCodes.Stelem_Ref); // 存储
    }
}
```

### 9.4 测试驱动开发

**位置**: `src/Minsk.Tests/`

Minsk 使用 xUnit 进行单元测试:

```csharp
public class EvaluatorTests
{
    [Theory]
    [InlineData("1 + 2", 3)]
    [InlineData("10 - 5", 5)]
    [InlineData("2 * 3", 6)]
    public void Evaluator_Computes_CorrectValues(string text, object expectedValue)
    {
        AssertValue(text, expectedValue);
    }
    
    private static void AssertValue(string text, object expectedValue)
    {
        var syntaxTree = SyntaxTree.Parse(text);
        var compilation = Compilation.Create(syntaxTree);
        var variables = new Dictionary<VariableSymbol, object>();
        var result = compilation.Evaluate(variables);
        
        Assert.Empty(result.Diagnostics);
        Assert.Equal(expectedValue, result.Value);
    }
}
```

**添加新特性时的步骤:**
1. 先编写失败的测试用例
2. 实现功能
3. 确保测试通过
4. 重构优化

---

## 10. 学习路线建议

### 10.1 入门路线 (1-2 周)

**第 1 步: 运行示例**
1. 编译项目: `./build.sh`
2. 运行 REPL: `./msi.sh`
3. 编译示例: `./msc.sh samples/hello/hello.ms -o hello.exe`

**第 2 步: 阅读核心类**
1. `SyntaxKind.cs` - 理解所有 Token 和节点类型
2. `Lexer.cs` - 理解词法分析流程
3. `Parser.cs` 的 `ParseStatement()` 和 `ParseExpression()` - 理解语法分析
4. `Binder.cs` 的 `BindExpression()` - 理解类型检查

**第 3 步: 调试代码**
1. 在 REPL 中输入 `let x = 10 + 20`
2. 在 Lexer、Parser、Binder 中设置断点
3. 逐步跟踪代码执行流程

### 10.2 进阶路线 (2-4 周)

**第 1 步: 深入理解编译流程**
1. 阅读 `Compilation.cs` - 理解管线协调
2. 阅读 `Lowerer.cs` - 理解控制流展开
3. 阅读 `Evaluator.cs` - 理解解释执行
4. 阅读 `Emitter.cs` - 理解 IL 生成

**第 2 步: 尝试修改**
1. 添加新的运算符 (如 `%` 取模)
2. 添加新的语句 (如 `switch`)
3. 添加新的类型 (如 `float`)

**第 3 步: 分析测试用例**
1. 阅读 `src/Minsk.Tests/` 下的测试
2. 理解各种边界情况
3. 为自己添加的功能编写测试

### 10.3 高级路线 (1-2 月)

**优化技术:**
1. 研究控制流图 (`ControlFlowGraph.cs`)
2. 实现常量折叠优化
3. 实现寄存器分配

**扩展功能:**
1. 添加类和对象支持
2. 添加泛型支持
3. 添加模块系统

**学习资源:**
1. [龙书] - 《编译原理》(经典教材)
2. [Crafting Interpreters] - 现代编译器教程
3. [Roslyn 源码] - 学习工业级编译器设计

### 10.4 推荐阅读顺序

**源代码文件阅读顺序:**
```
1. CodeAnalysis/Syntax/SyntaxKind.cs
2. CodeAnalysis/Syntax/Lexer.cs
3. CodeAnalysis/Syntax/Parser.cs
4. CodeAnalysis/Symbols/Symbol.cs
5. CodeAnalysis/Symbols/TypeSymbol.cs
6. CodeAnalysis/Symbols/VariableSymbol.cs
7. CodeAnalysis/Symbols/FunctionSymbol.cs
8. CodeAnalysis/Binding/BoundScope.cs
9. CodeAnalysis/Binding/Binder.cs
10. CodeAnalysis/Lowering/Lowerer.cs
11. CodeAnalysis/Evaluator.cs
12. CodeAnalysis/Emit/Emitter.cs
13. CodeAnalysis/Compilation.cs
```

### 10.5 学习小技巧

1. **画图理解**: 为每个阶段画出数据结构图
2. **写笔记**: 记录每个类的职责
3. **修改实验**: 故意引入错误,观察诊断信息
4. **对比学习**: 对比 Minsk 与其他编译器 (如 Roslyn、LLVM)
5. **提问思考**: 
   - 为什么需要 Trivia?
   - 为什么语法树是不可变的?
   - 为什么需要 Lowering 阶段?

### 10.6 常见困惑解答

**Q: 为什么需要 SyntaxTree 和 BoundTree 两棵树?**
A: SyntaxTree 保留原始代码的所有信息 (包括空格、注释),用于 IDE 功能 (语法高亮、格式化)。BoundTree 只保留语义信息,用于执行和代码生成。

**Q: 符号表在哪里存储?**
A: 符号表嵌入在 BoundScope 的层级结构中,每个作用域维护自己的符号表。

**Q: Lowering 是必须的吗?**
A: 不是必须,但它简化了后续阶段。Evaluator 和 Emitter 只需处理简单的 goto 和 label,而不用分别实现 while、for、if 等复杂结构。

**Q: Minsk 支持多文件编译吗?**
A: 支持,Compilation 接受多个 SyntaxTree。但有限制: 全局语句只能在一个文件中。

---

## 总结

Minsk 是学习编译原理的绝佳项目,它涵盖了:
- ✅ 词法分析 - 字符流到 Token 流
- ✅ 语法分析 - Token 流到语法树
- ✅ 语义分析 - 类型检查和符号绑定
- ✅ 中间代码 - 控制流降低和优化
- ✅ 代码生成 - 解释执行和 IL 生成

**核心思想:**
1. **分层设计**: 每个阶段职责单一,互不干扰
2. **不可变数据**: 便于推理和并发
3. **诊断优先**: 用户友好的错误提示
4. **增量编译**: 支持 REPL 交互式开发

通过学习 Minsk,你将掌握:
- 编译器的核心原理
- 工业级编译器的设计模式
- 如何从零开始实现一个编程语言

**下一步行动:**
1. 运行示例代码,体验编译流程
2. 设置断点调试,观察数据流转
3. 尝试添加新特性,巩固理解
4. 阅读测试用例,学习边界情况处理

祝你在编译原理的学习之路上收获满满! 🚀
