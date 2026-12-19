namespace Ast.Declarations;

public sealed class FunctionSignature(IReadOnlyList<DataType> parameterTypes, DataType? returnType)
{
    public IReadOnlyList<DataType> ParameterTypes { get; } = parameterTypes;

    public DataType? ReturnType { get; } = returnType;

    public int RequiredArguments { get; private init; } = parameterTypes.Count;

    public bool RepeatArguments { get; private init; }

    public bool HasNumericParameters { get; private init; }

    public bool ReturnsValue => HasNumericParameters || ReturnType.HasValue;

    public static FunctionSignature Numeric(int requiredArguments, bool repeatArguments = false)
    {
        return new FunctionSignature([], null)
        {
            RequiredArguments = requiredArguments,
            RepeatArguments = repeatArguments,
            HasNumericParameters = true,
        };
    }
}