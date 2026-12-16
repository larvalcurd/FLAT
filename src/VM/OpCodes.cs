namespace VM;

/// <summary>
/// Инструкции, реализуемые виртуальной машиной
/// </summary>
public enum OpCodes
{
    Halt,
    Push,
    Add,
    Sub,
    Mul,
    Div,
    Mod,
    Neg,
    Eq,
    Ne,
    Lt,
    Le,
    Gt,
    Ge,
    And,
    Or,
    Not,
    Abs,
    Min,
    Max,
    Read,
    Readln,
    Write,
    Writeln,
    DefineVar,
    StoreVar,
    LoadVar,
    Call,
    Return,
    Jump,
    JumpIfTrue,
    JumpIfFalse,
    PushVars,
    PopVars,
    ReadReal,
    ReadlnReal,
    IntToReal,
    Trunc,
    Round,
    Dup
}