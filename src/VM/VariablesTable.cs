using VM.Values;

namespace VM;

public class VariablesTable(VariablesTable? parent = null)
{
    private readonly Dictionary<string, Value?> _variables = [];
    private readonly int _depth = (parent?._depth ?? 0) + 1;

    public VariablesTable? Parent { get; } = parent;

    public VariablesTable GetAncestor(int depth)
    {
        if (depth <= 0)
        {
            throw new VmException($"Invalid depth {depth}");
        }

        if (depth > _depth)
        {
            throw new VmException($"No variables table on depth {depth}");
        }

        return depth == _depth ? this : Parent!.GetAncestor(depth);
    }

    /// <summary>
    /// Объявляет переменную с указанным именем и начальным значением
    /// </summary>
    /// <exception cref="VmException">Выбрасывается, если переменная уже объявлена в таблице переменных</exception>
    public void DefineVariable(string variableName, Value value)
    {
        if (!_variables.TryAdd(variableName, value))
        {
            throw new VmException($"Variable {variableName} already defined");
        }
    }

    /// <summary>
    /// Получает значение переменной по имени
    /// </summary>
    /// <exception cref="VmException">Выбрасывается, если переменной не существует</exception>
    public Value GetVariable(string name)
    {
        if (_variables.TryGetValue(name, out Value? value) && value != null)
        {
            return value;
        }

        return Parent?.GetVariable(name) ?? throw new VmException($"Variable {name} not found");
    }

    /// <summary>
    /// Присваивает значение переменной по имени
    /// </summary>
    /// <exception cref="VmException">Выбрасывается, если переменной не существует</exception>
    public void AssignVariable(string variableName, Value value)
    {
        if (!TryAssignVariable(variableName, value))
        {
            throw new VmException($"Variable {variableName} does not exist");
        }
    }

    private bool TryAssignVariable(string variableName, Value value)
    {
        if (!_variables.ContainsKey(variableName))
        {
            return Parent?.TryAssignVariable(variableName, value) ?? false;
        }

        _variables[variableName] = value;
        return true;
    }
}