namespace VM;

public class VariablesTable
{
    private readonly Dictionary<string, int> _variables = [];

    public void DefineVariable(string variableName, int value)
    {
        if (_variables.TryAdd(variableName, value))
        {
            throw new Exception($"Variable {variableName} already defined");
        }
    }

    public int GetVariable(string name)
    {
        if (_variables.TryGetValue(name, out int value))
        {
            return value;
        }

        throw new Exception($"Variable {name} not found");
    }
}