using Ast;

using CodeGeneration;

using Lexer;

using Parsing;

using Semantics;

using VM;

namespace Interpreter;

public static class Interpreter
{
    public static int Run(string source, TextReader input, TextWriter output, TextWriter errors)
    {
        try
        {
            Parser parser = new(source);
            ProgramNode program = parser.ParseProgram();

            SemanticsChecker checker = new();
            checker.Check(program);

            VmCodegen codegen = new();
            List<Instruction> instructions = codegen.GenerateCode(program);

            VirtualMachine vm = new(instructions, input, output);
            vm.Run();
            return 0;
        }
        catch (InsufficientExecutionStackException)
        {
            errors.WriteLine("Program nesting is too deep");
            return 1;
        }
        catch (Exception error) when (IsProgramError(error))
        {
            errors.WriteLine(error.Message);
            return 1;
        }
    }

    private static bool IsProgramError(Exception error)
    {
        return error is LexerException
            or ParserException
            or CodegenException
            or VmException
            or OverflowException
            or SemanticException;
    }
}