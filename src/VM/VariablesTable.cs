namespace VM;

public class VariablesTable
{
    private readonly Dictionary<string, int> _variables = [];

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
        return _variables.TryGetValue(name, out int value) ? value : throw new VmException($"Variable {name} not found");
    }

    /// <summary>
    /// Присваивает значение переменной по имени
    /// </summary>
    /// <exception cref="VmException">Выбрасывается, если переменной не существует</exception>
    public void AssignVariable(string variableName, int value)
    {
        if (!_variables.ContainsKey(variableName))
        {
            throw new VmException($"Variable {variableName} does not exist");
        }

        _variables[variableName] = value;
    }
}