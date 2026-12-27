namespace Ast.Declarations;

public sealed class FunctionSignature(IReadOnlyList<DataType> parameterTypes, DataType? returnType, int requiredArguments)
{
    public FunctionSignature(IReadOnlyList<DataType> parameterTypes, DataType? returnType)
        : this(parameterTypes, returnType, parameterTypes.Count)
    {
    }

    public IReadOnlyList<DataType> ParameterTypes { get; } = parameterTypes;

    public DataType? ReturnType { get; } = returnType;

    public int RequiredArguments { get; } = requiredArguments;

    public bool RepeatArguments { get; private init; }

    public bool HasNumericParameters { get; private init; }

    public bool ReturnsValue => HasNumericParameters || ReturnType.HasValue;

    public static FunctionSignature Numeric(int requiredArguments, bool repeatArguments = false)
    {
        return new FunctionSignature([], null, requiredArguments)
        {
            RepeatArguments = repeatArguments,
            HasNumericParameters = true,
        };
    }
}