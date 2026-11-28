namespace Ink2
{
    public enum BinOp : byte
    {
        Add, Subtract, Multiply, Divide, Modulo,
        Less, LessEq, Greater, GreaterEq, Equal, NotEqual,
        And, Or,
        Not
    }

    public enum OpCode : byte
    {
        PushInt,
        PushDouble,
        LoadSlot,
        Binary,
        Negate,
        Not,
        Call1,
        Call2,
        Return
    }

    /// <summary> One instruction , 16 bytes , no object header </summary>
    public readonly struct InkOp
    {
        public readonly OpCode Code;
        public readonly byte   B;
        public readonly int    A;
        public readonly double Number;

        public InkOp(OpCode code, int a = 0, double number = 0, BinOp binOp = BinOp.Add, byte b = 0)
        {
            Code   = code;
            A      = a;
            Number = number;
            B      = binOp == BinOp.Add ? b : (byte)binOp;
        }
    }
}
