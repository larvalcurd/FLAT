using VM.Values;

using ValueType = VM.Values.ValueType;

namespace VM;

/// <summary>
/// Стековая виртуальная машина для MicroPascal.
/// </summary>
public class VirtualMachine(List<Instruction> program, TextReader? input = null, TextWriter? output = null)
{
    private const int MaxCallDepth = 10_000;

    /// <summary>
    /// Программа, т.е. список инструкций, которая будет выполнять ВМ
    /// </summary>
    private readonly List<Instruction> _program = program;

    /// <summary>
    /// Входящий поток
    /// </summary>
    private readonly InputReader _input = new(input ?? Console.In);

    /// <summary>
    /// Выходящий поток
    /// </summary>
    private readonly OutputWriter _output = new(output ?? Console.Out);

    /// <summary>
    /// Стек для вычислений
    /// </summary>
    private readonly Stack<Value> _stack = new();

    /// <summary>
    /// Хранилище переменных
    /// </summary>
    private VariablesTable? _variables = new();

    /// <summary>
    /// Стек для хранения номеров инструкций, сохраненных перед вызовом незавершенных функций
    /// </summary>
    private readonly Stack<ReturnContext> _returnStack = new();

    /// <summary>
    /// Указатель на инструкцию, что выполняется в данный момент
    /// </summary>
    private int _ip;

    public IReadOnlyList<Value> StackSnapshot => [.. _stack];

    public void Run()
    {
        while (_ip < _program.Count)
        {
            Instruction instruction = _program[_ip++];
            Execute(instruction);
        }
    }

    /// <summary>
    /// Реализация поведения инструкций из разрешенного списка.
    /// </summary>
    /// <param name="instruction">Инструкция ВМ, которая будет выполняться в данный момент</param>
    /// <exception cref="VmException">Исключение возникает в случае попытки деления на 0</exception>
    private void Execute(Instruction instruction)
    {
        switch (instruction.Operation)
        {
            case OpCodes.Halt:
                {
                    _ip = _program.Count;
                    break;
                }

            case OpCodes.Push:
                {
                    if (instruction.Operand.IsNull())
                    {
                        throw new VmException("Operand is null");
                    }

                    _stack.Push(instruction.Operand);
                    break;
                }

            case OpCodes.Add:
                {
                    Binary((a, b) =>
                    {
                        ValueType opType = IsOperandSameType(a, b);
                        return opType switch
                        {
                            ValueType.Int => new Value(a.AsInt() + b.AsInt()),
                            ValueType.Real => RealResult(a.AsReal() + b.AsReal()),
                            _ => throw new VmException("Unsupported type in Add"),
                        };
                    });
                    break;
                }

            case OpCodes.Sub:
                {
                    Binary((a, b) =>
                    {
                        ValueType opType = IsOperandSameType(a, b);
                        return opType switch
                        {
                            ValueType.Int => new Value(a.AsInt() - b.AsInt()),
                            ValueType.Real => RealResult(a.AsReal() - b.AsReal()),
                            _ => throw new VmException("Unsupported type in Sub"),
                        };
                    });
                    break;
                }

            case OpCodes.Mul:
                {
                    Binary((a, b) =>
                    {
                        ValueType opType = IsOperandSameType(a, b);
                        return opType switch
                        {
                            ValueType.Int => new Value(a.AsInt() * b.AsInt()),
                            ValueType.Real => RealResult(a.AsReal() * b.AsReal()),
                            _ => throw new VmException("Unsupported type in Mul"),
                        };
                    });
                    break;
                }

            case OpCodes.Div:
                {
                    Binary((a, b) =>
                    {
                        ValueType opType = IsOperandSameType(a, b);
                        return opType switch
                        {
                            ValueType.Int => b.AsInt() != 0
                                ? new Value(a.AsInt() / b.AsInt())
                                : throw new VmException("Division by zero"),
                            ValueType.Real => b.AsReal() != 0.0F
                                ? RealResult(a.AsReal() / b.AsReal())
                                : throw new VmException("Division by zero"),
                            _ => throw new VmException("Unsupported type in Div"),
                        };
                    });
                    break;
                }

            case OpCodes.Mod:
                {
                    Binary((a, b) =>
                    {
                        ValueType opType = IsOperandSameType(a, b);
                        return opType switch
                        {
                            ValueType.Int => b.AsInt() != 0
                                ? new Value(a.AsInt() % b.AsInt())
                                : throw new VmException("Mod by zero"),
                            _ => throw new VmException("Unsupported type in Mod"),
                        };
                    });
                    break;
                }

            case OpCodes.Neg:
                {
                    Value value = _stack.Pop();
                    if (value.IsInt())
                    {
                        _stack.Push(new Value(-value.AsInt()));
                    }
                    else if (value.IsReal())
                    {
                        _stack.Push(RealResult(-value.AsReal()));
                    }
                    else
                    {
                        throw new VmException("Unsupported type in Neg");
                    }

                    break;
                }

            case OpCodes.Eq:
                {
                    Compare((a, b) => a.Equals(b));
                    break;
                }

            case OpCodes.Ne:
                {
                    Compare((a, b) => !a.Equals(b));
                    break;
                }

            case OpCodes.Lt:
                {
                    Compare((a, b) => a.LessThan(b));
                    break;
                }

            case OpCodes.Le:
                {
                    Compare((a, b) => a.LessThanOrEqual(b));
                    break;
                }

            case OpCodes.Gt:
                {
                    Compare((a, b) => !a.LessThanOrEqual(b));
                    break;
                }

            case OpCodes.Ge:
                {
                    Compare((a, b) => !a.LessThan(b));
                    break;
                }

            case OpCodes.And:
                {
                    Binary((a, b) =>
                    {
                        ValueType opType = IsOperandSameType(a, b);
                        return opType switch
                        {
                            ValueType.Int => new Value(a.AsInt() & b.AsInt()),
                            ValueType.Bool => new Value(a.AsBool() && b.AsBool()),
                            _ => throw new VmException("Unsupported type in And"),
                        };
                    });
                    break;
                }

            case OpCodes.Or:
                {
                    Binary((a, b) =>
                    {
                        ValueType opType = IsOperandSameType(a, b);
                        return opType switch
                        {
                            ValueType.Int => new Value(a.AsInt() | b.AsInt()),
                            ValueType.Bool => new Value(a.AsBool() || b.AsBool()),
                            _ => throw new VmException("Unsupported type in Or"),
                        };
                    });
                    break;
                }

            case OpCodes.Not:
                {
                    Value value = Pop();
                    if (value.IsInt())
                    {
                        _stack.Push(new Value(~value.AsInt()));
                    }
                    else if (value.IsBool())
                    {
                        _stack.Push(new Value(!value.AsBool()));
                    }
                    else
                    {
                        throw new VmException("Unsupported type in Not");
                    }

                    break;
                }

            case OpCodes.Abs:
                {
                    Value value = Pop();
                    if (value.IsInt())
                    {
                        _stack.Push(new Value(Math.Abs(value.AsInt())));
                    }
                    else if (value.IsReal())
                    {
                        _stack.Push(new Value(Math.Abs(value.AsReal())));
                    }
                    else
                    {
                        throw new VmException("Unsupported type in Abs");
                    }

                    break;
                }

            case OpCodes.Min:
                {
                    Arbitrary(
                        (a, b) =>
                    {
                        ValueType opType = IsOperandSameType(a, b);
                        return opType switch
                        {
                            ValueType.Int => new Value(Math.Min(a.AsInt(), b.AsInt())),
                            ValueType.Real => new Value(Math.Min(a.AsReal(), b.AsReal())),
                            _ => throw new VmException("Unsupported type in Min"),
                        };
                    },
                        instruction.Operand.AsInt());
                    break;
                }

            case OpCodes.Max:
                {
                    Arbitrary(
                        (a, b) =>
                        {
                            ValueType opType = IsOperandSameType(a, b);
                            return opType switch
                            {
                                ValueType.Int => new Value(Math.Max(a.AsInt(), b.AsInt())),
                                ValueType.Real => new Value(Math.Max(a.AsReal(), b.AsReal())),
                                _ => throw new VmException("Unsupported type in Max"),
                            };
                        },
                        instruction.Operand.AsInt());
                    break;
                }

            case OpCodes.Trunc:
                {
                    Value value = Pop();
                    if (!value.IsReal())
                    {
                        throw new VmException("Unsupported type in Trunc. Trunc expects real type argument");
                    }

                    double valueTrunc = Math.Truncate(value.AsReal());

                    if (valueTrunc < int.MinValue || valueTrunc > int.MaxValue)
                    {
                        throw new VmException("Trunc result out of integer range");
                    }

                    _stack.Push(new Value((int)valueTrunc));
                    break;
                }

            case OpCodes.Round:
                {
                    Value value = Pop();
                    if (!value.IsReal())
                    {
                        throw new VmException("Unsupported type in Round. Round expects real type argument");
                    }

                    float valueReal = value.AsReal();
                    double valueRound = Math.Round(valueReal, MidpointRounding.AwayFromZero);
                    if (valueRound < int.MinValue || valueRound > int.MaxValue)
                    {
                        throw new VmException("Round result out of integer range");
                    }

                    _stack.Push(new Value((int)valueRound));
                    break;
                }

            case OpCodes.IntToReal:
                {
                    Value value = Pop();
                    if (!value.IsInt())
                    {
                        throw new VmException("Unsupported type in IntToReal. IntToReal expects int type argument");
                    }

                    _stack.Push(new Value((float)value.AsInt()));
                    break;
                }

            case OpCodes.Read:
                {
                    _stack.Push(_input.ReadInt());
                    break;
                }

            case OpCodes.Readln:
                {
                    _stack.Push(_input.ReadlnInt());
                    break;
                }

            case OpCodes.ReadReal:
                {
                    _stack.Push(_input.ReadReal());
                    break;
                }

            case OpCodes.ReadlnReal:
                {
                    _stack.Push(_input.ReadlnReal());
                    break;
                }

            case OpCodes.Write:
                {
                    _output.Write(Pop());
                    break;
                }

            case OpCodes.Writeln:
                {
                    _output.WriteLine(Pop());
                    break;
                }

            case OpCodes.DefineVar:
                {
                    _variables!.DefineVariable(instruction.Operand.AsString(), Pop());
                    break;
                }

            case OpCodes.StoreVar:
                {
                    string varName = instruction.Operand.AsString();
                    _variables!.AssignVariable(varName, Pop());
                    break;
                }

            case OpCodes.LoadVar:
                {
                    string varName = instruction.Operand.AsString();
                    Value value = _variables!.GetVariable(varName);
                    _stack.Push(value);
                    break;
                }

            case OpCodes.Call:
                {
                    if (_returnStack.Count >= MaxCallDepth)
                    {
                        throw new VmException("Maximum call depth exceeded");
                    }

                    _returnStack.Push(new ReturnContext(
                        _ip,
                        _variables
                        ));
                    _ip = instruction.Operand.AsInt();
                    break;
                }

            case OpCodes.Return:
                {
                    if (_returnStack.Count == 0)
                    {
                        throw new VmException("Return stack is empty");
                    }

                    ReturnContext context = _returnStack.Pop();
                    _ip = context.InstructionPointer;
                    _variables = context.Vars;
                    break;
                }

            case OpCodes.Jump:
                {
                    _ip = instruction.Operand.AsInt();
                    break;
                }

            case OpCodes.JumpIfTrue:
                {
                    Value condition = Pop();
                    if (condition.AsBool())
                    {
                        _ip = instruction.Operand.AsInt();
                    }

                    break;
                }

            case OpCodes.JumpIfFalse:
                {
                    Value condition = Pop();
                    if (!condition.AsBool())
                    {
                        _ip = instruction.Operand.AsInt();
                    }

                    break;
                }

            case OpCodes.PushVars:
                {
                    int varTableDepth = instruction.Operand.AsInt();
                    VariablesTable? parent = (varTableDepth != 0) ? _variables!.GetAncestor(varTableDepth) : null;
                    _variables = new VariablesTable(parent);
                    break;
                }

            case OpCodes.PopVars:
                {
                    _variables = _variables?.Parent ?? throw new VmException("Cannot pop last variable table");
                    break;
                }

            default:
                throw new VmException($"Unsupported opcode: {instruction.Operation}");
        }
    }

    /// <summary>
    /// Обертка для бинарных операций.
    /// </summary>
    /// <param name="op">Передаваемая операция вместе с операндами</param>
    private void Binary(Func<Value, Value, Value> op)
    {
        Value b = Pop();
        Value a = Pop();
        _stack.Push(op(a, b));
    }

    /// <summary>
    /// Обертка для операций с произвольным количеством операндов
    /// </summary>
    /// <param name="op">Операция</param>
    /// <param name="count">Количество операндов</param>
    /// <exception cref="VmException">Выбрасывается, если в операции передано количество операндов меньше 2</exception>
    private void Arbitrary(Func<Value, Value, Value> op, int count)
    {
        if (count < 2)
        {
            throw new VmException("Operation with arbitrary count of arguments requires at least 2 argument");
        }

        Value result = Pop();

        for (int i = 1; i < count; i++)
        {
            result = op(result, Pop());
        }

        _stack.Push(result);
    }

    /// <summary>
    /// Обертка для операций сравнения.
    /// </summary>
    /// <param name="op">Передаваемая операция вместе с операндами</param>
    private void Compare(Func<Value, Value, bool> op)
    {
        Value b = Pop();
        Value a = Pop();
        _ = IsOperandSameType(a, b);
        _stack.Push(new Value(op(a, b)));
    }

    /// <summary>
    /// Модифицированная инструкция POP для стека вычислений.
    /// </summary>
    /// <returns>Значение с вершины стека</returns>
    /// <exception cref="VmException">Исключение возникает в случае попытки извлечь значение из пустого стека </exception>
    private Value Pop()
    {
        return _stack.Count == 0 ? throw new VmException("Stack is empty") : _stack.Pop();
    }

    private static Value RealResult(float result)
    {
        return float.IsFinite(result) ? new Value(result) : throw new VmException("Real result is out of range");
    }

    /// <summary>
    /// Метод проверяет, являются ли оба операнда одного типа и возвращает при соответствии этот тип
    /// </summary>
    /// <param name="a">Операнд 1</param>
    /// <param name="b">Операнд 2</param>
    /// <returns>Тип, которым являются оба операнда</returns>
    /// <exception cref="VmException">В случае, если значения имеют разные типы</exception>
    private static ValueType IsOperandSameType(Value a, Value b)
    {
        if (a.IsInt() && b.IsInt())
        {
            return ValueType.Int;
        }

        if (a.IsReal() && b.IsReal())
        {
            return ValueType.Real;
        }

        if (a.IsBool() && b.IsBool())
        {
            return ValueType.Bool;
        }

        throw new VmException("Operands must be a same type!");
    }

    private record struct ReturnContext(
        int InstructionPointer,
        VariablesTable? Vars);
}