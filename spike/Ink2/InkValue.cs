using System;

namespace Ink2
{
    public enum ValueKind : byte
    {
        Int,
        Double,
        Bool
    }

    /// <summary> A value that fits in registers : no pool , no ownership , no release contract </summary>
    public readonly struct InkValue
    {
        private readonly ValueKind kind;
        private readonly long bits;

        private InkValue(ValueKind kind, long bits)
        {
            this.kind = kind;
            this.bits  = bits;
        }

        public static InkValue Int(int value) => new(ValueKind.Int, value);

        public static InkValue Double(double value) => new(ValueKind.Double, BitConverter.DoubleToInt64Bits(value));

        public static InkValue Bool(bool value) => new(ValueKind.Bool, value ? 1 : 0);

        public ValueKind Kind => kind;

        public int AsInt => (int)bits;

        public double AsDouble => kind == ValueKind.Double ? BitConverter.Int64BitsToDouble(bits) : (int)bits;

        public bool AsBool => bits != 0;

        public bool TryGetInt(out int value)
        {
            value = (int)bits;

            return kind == ValueKind.Int;
        }

        public override string ToString() => kind == ValueKind.Double ? AsDouble.ToString("0.###") : kind == ValueKind.Bool ? AsBool.ToString() : AsInt.ToString();
    }

    public static class Ops
    {
        public static InkValue Binary(BinOp op, InkValue left, InkValue right)
        {
            if (left.Kind == ValueKind.Double || right.Kind == ValueKind.Double)
            {
                var a = left.AsDouble;
                var b = right.AsDouble;

                return op switch
                {
                    BinOp.Add      => InkValue.Double(a + b)
                  , BinOp.Subtract => InkValue.Double(a - b)
                  , BinOp.Multiply => InkValue.Double(a * b)
                  , BinOp.Divide   => InkValue.Double(a / b)
                  , BinOp.Modulo   => InkValue.Double(a % b)
                  , BinOp.Less     => InkValue.Bool(a < b)
                  , BinOp.LessEq   => InkValue.Bool(a <= b)
                  , BinOp.Greater  => InkValue.Bool(a > b)
                  , BinOp.GreaterEq => InkValue.Bool(a >= b)
                  , BinOp.Equal    => InkValue.Bool(a == b)
                  , _              => InkValue.Bool(a != b)
                };
            }

            if (left.Kind == ValueKind.Bool || right.Kind == ValueKind.Bool)
            {
                var a = left.AsBool;
                var b = right.AsBool;

                return op switch
                {
                    BinOp.And      => InkValue.Bool(a && b)
                  , BinOp.Or       => InkValue.Bool(a || b)
                  , BinOp.Equal    => InkValue.Bool(a == b)
                  , BinOp.NotEqual => InkValue.Bool(a != b)
                  , _              => throw new InvalidOperationException($"operator {op} is not defined for bool")
                };
            }

            var x = left.AsInt;
            var y = right.AsInt;

            return op switch
            {
                BinOp.Add       => InkValue.Int(x + y)
              , BinOp.Subtract  => InkValue.Int(x - y)
              , BinOp.Multiply  => InkValue.Int(x * y)
              , BinOp.Divide    => InkValue.Int(x / y)
              , BinOp.Modulo    => InkValue.Int(x % y)
              , BinOp.Less      => InkValue.Bool(x < y)
              , BinOp.LessEq    => InkValue.Bool(x <= y)
              , BinOp.Greater   => InkValue.Bool(x > y)
              , BinOp.GreaterEq => InkValue.Bool(x >= y)
              , BinOp.Equal     => InkValue.Bool(x == y)
              , _               => InkValue.Bool(x != y)
            };
        }

        public static InkValue Negate(InkValue value) => value.Kind == ValueKind.Double
            ? InkValue.Double(-value.AsDouble)
            : InkValue.Int(-value.AsInt);

        public static InkValue Not(InkValue value) => InkValue.Bool(!value.AsBool);
    }
}
