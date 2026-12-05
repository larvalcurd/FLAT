namespace VM;

public class VariablesTable(VariablesTable? parent = null)
{
    private readonly VariablesTable? _parent = parent;
    private readonly Dictionary<string, int> _variables = [];
    private readonly int _depth = (parent?._depth ?? 0) + 1;

    public VariablesTable? Parent => _parent;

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

        return depth == _depth ? this : _parent!.GetAncestor(depth);
    }

    /// <summary>
    /// Объявляет переменную с указанным именем и начальным значением
    /// </summary>
    /// <exception cref="VmException">Выбрасывается, если переменная уже объявлена в таблице переменных</exception>
    public void DefineVariable(string variableName, int value)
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
    public int GetVariable(string name)
    {
        if (_variables.TryGetValue(name, out int value))
        {
            return value;
        }

        return _parent?.GetVariable(name) ?? throw new VmException($"Variable {name} not found");
    }

    /// <summary>
    /// Присваивает значение переменной по имени
    /// </summary>
    /// <exception cref="VmException">Выбрасывается, если переменной не существует</exception>
    public void AssignVariable(string variableName, int value)
    {
        if (!TryAssignVariable(variableName, value))
        {
            throw new VmException($"Variable {variableName} does not exist");
        }
    }

    private bool TryAssignVariable(string variableName, int value)
    {
        if (!_variables.ContainsKey(variableName))
        {
            return _parent?.TryAssignVariable(variableName, value) ?? false;
        }

        _variables[variableName] = value;
        return true;
    }
}