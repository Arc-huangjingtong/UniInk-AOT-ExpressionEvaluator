using System;

namespace Ink2
{
    /// <summary> The compiled program : instructions plus one stack , no allocation per evaluation </summary>
    public sealed class InkProgram
    {
        private readonly InkOp[] code;
        private readonly int     count;
        private readonly InkValue[] stack = new InkValue[512];

        public InkProgram(InkOp[] code, int count)
        {
            this.code  = code;
            this.count = count;
        }

        public int InstructionCount => count;

        public InkValue Evaluate(InkValue[] variables, Func<InkValue, InkValue>[] unary, Func<InkValue, InkValue, InkValue>[] binary)
        {
            var sp = 0;

            for (var ip = 0 ; ip < count ; )
            {
                ref var op = ref code[ip];

                switch (op.Code)
                {
                    case OpCode.PushInt :
                        stack[sp++] = InkValue.Int(op.A);
                        ip++;

                        break;
                    case OpCode.PushDouble :
                        stack[sp++] = InkValue.Double(op.Number);
                        ip++;

                        break;
                    case OpCode.LoadSlot :
                        stack[sp++] = variables[op.A];
                        ip++;

                        break;
                    case OpCode.Binary :
                        sp--;
                        stack[sp - 1] = Ops.Binary((BinOp)op.B, stack[sp - 1], stack[sp]);
                        ip++;

                        break;
                    case OpCode.Negate :
                        stack[sp - 1] = Ops.Negate(stack[sp - 1]);
                        ip++;

                        break;
                    case OpCode.Not :
                        stack[sp - 1] = Ops.Not(stack[sp - 1]);
                        ip++;

                        break;
                    case OpCode.Call1 :
                        stack[sp - 1] = unary[op.A](stack[sp - 1]);
                        ip++;

                        break;
                    case OpCode.Call2 :
                        sp--;
                        stack[sp - 1] = binary[op.A](stack[sp - 1], stack[sp]);
                        ip++;

                        break;
                    default : // Return
                        return stack[0];
                }
            }

            return default;   // the compiler always emits Return ; this keeps the analyser quiet
        }
    }
}
