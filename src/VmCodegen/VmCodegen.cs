using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using VM;
using VM.Values;

namespace CodeGeneration;

public class VmCodegen : IAstVisitor
{
    private const int GlobalScopeDepth = 1;

    private readonly Dictionary<string, int> _functionEntries = [];
    private readonly List<(int Index, string Name)> _pendingCalls = [];
    private readonly Dictionary<ForLoopStatement, string> _loopBounds = [];
    private readonly Stack<List<(int Index, bool IsContinue)>> _loopJumps = new();
    private List<Instruction> _instructions = [];

    public List<Instruction> GenerateCode(ProgramNode program)
    {
        _instructions = [];
        _functionEntries.Clear();
        _pendingCalls.Clear();
        _loopBounds.Clear();
        program.Accept(this);

        foreach ((int index, string name) in _pendingCalls)
        {
            _instructions[index] = new Instruction(OpCodes.Call, _functionEntries[name]);
        }

        return _instructions;
    }

    public void Visit(ProgramNode node)
    {
        foreach (VariableDeclaration declaration in node.Declarations.OfType<VariableDeclaration>())
        {
            declaration.Accept(this);
        }

        DefineLoopBounds(node.Body);
        node.Body.Accept(this);
        List<FunctionDeclaration> functions = node.Declarations.OfType<FunctionDeclaration>().ToList();
        if (functions.Count == 0)
        {
            return;
        }

        _instructions.Add(new Instruction(OpCodes.Halt));
        foreach (FunctionDeclaration function in functions)
        {
            function.Accept(this);
        }
    }

    public void Visit(BlockStatement node)
    {
        foreach (Statement statement in node.Statements)
        {
            statement.Accept(this);
        }
    }

    public void Visit(WriteStatement node)
    {
        node.Value.Accept(this);
        _instructions.Add(node.AppendNewLine
            ? new Instruction(OpCodes.Writeln)
            : new Instruction(OpCodes.Write)
        );
    }

    public void Visit(LiteralExpression node)
    {
        _instructions.Add(new Instruction(OpCodes.Push, new Value(node.Value)));
    }

    public void Visit(UnaryOperationExpression node)
    {
        node.Operand.Accept(this);
        OpCodes operation = node.Operation switch
        {
            UnaryOperation.Negate => OpCodes.Neg,
            UnaryOperation.Not => OpCodes.Not,
            _ => throw new CodegenException($"Unknown operator '{node.Operation}'", node.Position),
        };

        _instructions.Add(new Instruction(operation));
    }

    public void Visit(BinaryOperationExpression node)
    {
        if (node.ResultType == DataType.Boolean)
        {
            switch (node.Operation)
            {
                case BinaryOperation.And:
                    {
                        GenerateAndShortCircuit(node);
                        return;
                    }

                case BinaryOperation.Or:
                    {
                        GenerateOrShortCircuit(node);
                        return;
                    }
            }
        }

        node.Left.Accept(this);
        node.Right.Accept(this);

        _instructions.Add(new Instruction(ToOpCode(node)));
    }

    public void Visit(FunctionCallExpression node)
    {
        foreach (Expression argument in node.Arguments)
        {
            argument.Accept(this);
        }

        if (node.Function is BuiltinFunctionDeclaration builtin)
        {
            OpCodes operation = builtin.Name switch
            {
                BuiltinFunctionNames.Read => OpCodes.Read,
                BuiltinFunctionNames.Readln => OpCodes.Readln,
                BuiltinFunctionNames.Abs => OpCodes.Abs,
                BuiltinFunctionNames.Min => OpCodes.Min,
                BuiltinFunctionNames.Max => OpCodes.Max,
                BuiltinFunctionNames.ReadReal => OpCodes.ReadReal,
                BuiltinFunctionNames.ReadlnReal => OpCodes.ReadlnReal,
                BuiltinFunctionNames.IntToReal => OpCodes.IntToReal,
                BuiltinFunctionNames.Trunc => OpCodes.Trunc,
                BuiltinFunctionNames.Round => OpCodes.Round,
                _ => throw new CodegenException($"Unknown built-in function '{builtin.Name}'", node.Position),
            };

            _instructions.Add(builtin.Signature.RepeatArguments
                ? new Instruction(operation, node.Arguments.Count)
                : new Instruction(operation)
            );
            return;
        }

        FunctionDeclaration function = (FunctionDeclaration)node.Function!;
        for (int i = node.Arguments.Count; i < function.Parameters.Count; i++)
        {
            VariableDeclaration parameter = function.Parameters[i];
            if (parameter.DefaultValue is null)
            {
                throw new CodegenException(
                    $"Missing argument for parameter '{parameter.Name}'",
                    node.Position);
            }

            parameter.DefaultValue.Accept(this);
        }

        _pendingCalls.Add((_instructions.Count, node.Name));
        _instructions.Add(new Instruction(OpCodes.Call));
    }

    public void Visit(VariableDeclaration node)
    {
        PushDefaultValue(node.DeclaredType);
        _instructions.Add(new Instruction(OpCodes.DefineVar, node.Name));
    }

    public void Visit(VariableAccessExpression node)
    {
        _instructions.Add(new Instruction(OpCodes.LoadVar, node.Name));
    }

    public void Visit(AssignmentStatement node)
    {
        node.Value.Accept(this);
        _instructions.Add(new Instruction(OpCodes.StoreVar, node.Name));
    }

    public void Visit(FunctionDeclaration node)
    {
        _functionEntries.Add(node.Name, _instructions.Count);
        _instructions.Add(new Instruction(OpCodes.PushVars, GlobalScopeDepth));
        for (int i = node.Parameters.Count - 1; i >= 0; i--)
        {
            VariableDeclaration parameter = node.Parameters[i];
            _instructions.Add(new Instruction(OpCodes.DefineVar, parameter.Name));
        }

        foreach (VariableDeclaration variable in node.LocalVariables)
        {
            variable.Accept(this);
        }

        DefineLoopBounds(node.Body);
        node.Body.Accept(this);
        if (node.ReturnType is DataType type)
        {
            PushDefaultValue(type);
        }

        _instructions.Add(new Instruction(OpCodes.Return));
    }

    public void Visit(CallStatement node)
    {
        node.Call.Accept(this);
    }

    public void Visit(ReturnStatement node)
    {
        node.Value?.Accept(this);
        _instructions.Add(new Instruction(OpCodes.Return));
    }

    public void Visit(IfElseStatement node)
    {
        node.Condition.Accept(this);
        int falseJumpIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.JumpIfFalse));
        node.ThenBranch.Accept(this);

        if (node.ElseBranch is null)
        {
            _instructions[falseJumpIndex] = new Instruction(OpCodes.JumpIfFalse, _instructions.Count);
            return;
        }

        int endJumpIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.Jump));
        _instructions[falseJumpIndex] = new Instruction(OpCodes.JumpIfFalse, _instructions.Count);
        node.ElseBranch.Accept(this);
        _instructions[endJumpIndex] = new Instruction(OpCodes.Jump, _instructions.Count);
    }

    public void Visit(WhileLoopStatement node)
    {
        int conditionIndex = _instructions.Count;
        node.Condition.Accept(this);
        int falseJumpIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.JumpIfFalse));
        List<(int Index, bool IsContinue)> jumps = GenerateLoopBody(node.LoopBody);
        _instructions.Add(new Instruction(OpCodes.Jump, conditionIndex));
        _instructions[falseJumpIndex] = new Instruction(OpCodes.JumpIfFalse, _instructions.Count);
        PatchLoopJumps(jumps, conditionIndex);
    }

    public void Visit(ForLoopStatement node)
    {
        string bound = _loopBounds[node];
        node.StartValue.Accept(this);
        _instructions.Add(new Instruction(OpCodes.StoreVar, node.CounterName));
        node.EndValue.Accept(this);
        _instructions.Add(new Instruction(OpCodes.StoreVar, bound));
        _instructions.Add(new Instruction(OpCodes.LoadVar, node.CounterName));
        _instructions.Add(new Instruction(OpCodes.LoadVar, bound));
        _instructions.Add(new Instruction(OpCodes.Le));
        int emptyJumpIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.JumpIfFalse));
        int bodyIndex = _instructions.Count;
        List<(int Index, bool IsContinue)> jumps = GenerateLoopBody(node.LoopBody);
        int checkBoundIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.LoadVar, node.CounterName));
        _instructions.Add(new Instruction(OpCodes.LoadVar, bound));
        _instructions.Add(new Instruction(OpCodes.Eq));
        int incrementJumpIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.JumpIfFalse));
        int endJumpIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.Jump));
        _instructions[incrementJumpIndex] = new Instruction(OpCodes.JumpIfFalse, _instructions.Count);
        _instructions.Add(new Instruction(OpCodes.LoadVar, node.CounterName));
        _instructions.Add(new Instruction(OpCodes.Push, 1));
        _instructions.Add(new Instruction(OpCodes.Add));
        _instructions.Add(new Instruction(OpCodes.StoreVar, node.CounterName));
        _instructions.Add(new Instruction(OpCodes.Jump, bodyIndex));
        _instructions[emptyJumpIndex] = new Instruction(OpCodes.JumpIfFalse, _instructions.Count);
        _instructions[endJumpIndex] = new Instruction(OpCodes.Jump, _instructions.Count);
        PatchLoopJumps(jumps, checkBoundIndex);
    }

    public void Visit(BreakStatement node)
    {
        EmitLoopJump(node, isContinue: false);
    }

    public void Visit(ContinueStatement node)
    {
        EmitLoopJump(node, isContinue: true);
    }

    private List<(int Index, bool IsContinue)> GenerateLoopBody(Statement body)
    {
        List<(int Index, bool IsContinue)> jumps = [];
        _loopJumps.Push(jumps);
        try
        {
            body.Accept(this);
        }
        finally
        {
            _loopJumps.Pop();
        }

        return jumps;
    }

    private void EmitLoopJump(Statement node, bool isContinue)
    {
        if (!_loopJumps.TryPeek(out List<(int Index, bool IsContinue)>? jumps))
        {
            throw new CodegenException("Loop jump must be inside a loop", node.Position);
        }

        jumps.Add((_instructions.Count, isContinue));
        _instructions.Add(new Instruction(OpCodes.Jump));
    }

    private void PatchLoopJumps(List<(int Index, bool IsContinue)> jumps, int continueTarget)
    {
        int exitTarget = _instructions.Count;
        foreach ((int index, bool isContinue) in jumps)
        {
            _instructions[index] = new Instruction(OpCodes.Jump, isContinue ? continueTarget : exitTarget);
        }
    }

    private void PushDefaultValue(DataType type)
    {
        switch(type)
        {
            case DataType.Integer:
                {
                    _instructions.Add(new Instruction(OpCodes.Push, 0));
                    break;
                }

            case DataType.Real:
                {
                    _instructions.Add(new Instruction(OpCodes.Push, 0.0F));
                    break;
                }

            case DataType.Boolean:
                {
                    _instructions.Add(new Instruction(OpCodes.Push, false));
                    break;
                }
        }
    }

    private void DefineLoopBounds(Statement statement)
    {
        switch (statement)
        {
            case ForLoopStatement loop:
                string name = $"$for{_loopBounds.Count}";
                _loopBounds.Add(loop, name);
                _instructions.Add(new Instruction(OpCodes.Push, 0));
                _instructions.Add(new Instruction(OpCodes.DefineVar, name));
                DefineLoopBounds(loop.LoopBody);
                break;
            case WhileLoopStatement loop:
                DefineLoopBounds(loop.LoopBody);
                break;
            case IfElseStatement branch:
                DefineLoopBounds(branch.ThenBranch);
                if (branch.ElseBranch is not null)
                {
                    DefineLoopBounds(branch.ElseBranch);
                }

                break;
            case BlockStatement block:
                foreach (Statement child in block.Statements)
                {
                    DefineLoopBounds(child);
                }

                break;
        }
    }

    private static OpCodes ToOpCode(BinaryOperationExpression node)
    {
        return node.Operation switch
        {
            BinaryOperation.Add => OpCodes.Add,
            BinaryOperation.Subtract => OpCodes.Sub,
            BinaryOperation.Multiply => OpCodes.Mul,
            BinaryOperation.Divide or BinaryOperation.RealDivide => OpCodes.Div,
            BinaryOperation.Modulo => OpCodes.Mod,
            BinaryOperation.And => OpCodes.And,
            BinaryOperation.Or => OpCodes.Or,
            BinaryOperation.Equal => OpCodes.Eq,
            BinaryOperation.NotEqual => OpCodes.Ne,
            BinaryOperation.LessThan => OpCodes.Lt,
            BinaryOperation.LessThanOrEqual => OpCodes.Le,
            BinaryOperation.GreaterThan => OpCodes.Gt,
            BinaryOperation.GreaterThanOrEqual => OpCodes.Ge,
            _ => throw new CodegenException($"Unknown operator '{node.Operation}'", node.Position),
        };
    }

    private void GenerateAndShortCircuit(BinaryOperationExpression node)
    {
        node.Left.Accept(this);
        int jumpIfFalseIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.JumpIfFalse));
        node.Right.Accept(this);
        int jumpToEndIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.Jump));
        int circResultIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.Push, false));
        int resultIndex = _instructions.Count;
        _instructions[jumpIfFalseIndex] = new Instruction(OpCodes.JumpIfFalse, circResultIndex);
        _instructions[jumpToEndIndex] = new Instruction(OpCodes.Jump, resultIndex);
    }

    private void GenerateOrShortCircuit(BinaryOperationExpression node)
    {
        node.Left.Accept(this);
        int jumpIfTrueIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.JumpIfTrue));
        node.Right.Accept(this);
        int jumpToEndIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.Jump));
        int circResultIndex = _instructions.Count;
        _instructions.Add(new Instruction(OpCodes.Push, true));
        int resultIndex = _instructions.Count;
        _instructions[jumpIfTrueIndex] = new Instruction(OpCodes.JumpIfTrue, circResultIndex);
        _instructions[jumpToEndIndex] = new Instruction(OpCodes.Jump, resultIndex);
    }
}