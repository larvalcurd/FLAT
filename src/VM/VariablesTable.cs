namespace VM;

public class VariablesTable
{
    private readonly Dictionary<string, int> _variables = [];

    public void DefineVariable(string variableName, int value)
    {
        if (!_variables.TryAdd(variableName, value))
        {
            throw new VmException($"Variable {variableName} already defined");
        }
    }

    public int GetVariable(string name)
    {
        return _variables.TryGetValue(name, out int value) ? value : throw new VmException($"Variable {name} not found");
    }
}