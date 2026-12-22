using Ast.Declarations;

namespace Ast;

public static class Builtins
{
    private static readonly FunctionSignature ReadSignature = new([], DataType.Integer);
    private static readonly FunctionSignature ReadRealSignature = new([], DataType.Real);
    private static readonly FunctionSignature RealToIntSignature = new([DataType.Real], DataType.Integer);
    private static readonly FunctionSignature MinMaxSignature = FunctionSignature.Numeric(2, repeatArguments: true);

    public static IReadOnlyList<BuiltinFunctionDeclaration> Functions { get; } =
    [
        new BuiltinFunctionDeclaration(BuiltinFunctionNames.Read, ReadSignature),
        new BuiltinFunctionDeclaration(BuiltinFunctionNames.Readln, ReadSignature),
        new BuiltinFunctionDeclaration(BuiltinFunctionNames.Abs, FunctionSignature.Numeric(1)),
        new BuiltinFunctionDeclaration(BuiltinFunctionNames.Min, MinMaxSignature),
        new BuiltinFunctionDeclaration(BuiltinFunctionNames.Max, MinMaxSignature),
        new BuiltinFunctionDeclaration(BuiltinFunctionNames.ReadReal, ReadRealSignature),
        new BuiltinFunctionDeclaration(BuiltinFunctionNames.ReadlnReal, ReadRealSignature),
        new BuiltinFunctionDeclaration(
            BuiltinFunctionNames.IntToReal,
            new FunctionSignature([DataType.Integer], DataType.Real)
        ),
        new BuiltinFunctionDeclaration(BuiltinFunctionNames.Trunc, RealToIntSignature),
        new BuiltinFunctionDeclaration(BuiltinFunctionNames.Round, RealToIntSignature),
    ];
}