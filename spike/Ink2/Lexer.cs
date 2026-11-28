using System;

namespace Ink2
{
    public enum TokenKind : byte
    {
        End,
        Int,
        Double,
        Identifier,
        Operator,
        LeftParen,
        RightParen,
        Comma
    }

    public readonly struct Token
    {
        public readonly TokenKind Kind;
        public readonly int       Int;
        public readonly double    Number;
        public readonly BinOp     Operator;
        public readonly int       Start;
        public readonly int       Length;

        public Token(TokenKind kind, int value = 0, double number = 0, BinOp op = BinOp.Add, int start = 0, int length = 0)
        {
            Kind     = kind;
            Int      = value;
            Number   = number;
            Operator = op;
            Start    = start;
            Length   = length;
        }
    }

    /// <summary> Reads the source in place : no token list , no substring until a name is actually needed </summary>
    public sealed class Lexer
    {
        private readonly string source;
        private          int    position;

        public Lexer(string source) => this.source = source;

        public string Slice(Token token) => source.Substring(token.Start, token.Length);

        public Token Next()
        {
            while (position < source.Length && source[position] is ' ' or '\t' or '\r' or '\n') position++;

            if (position >= source.Length) return new Token(TokenKind.End);

            var c = source[position];

            if (c is >= '0' and <= '9') return Number();

            if (c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or '_') return Identifier();

            var start = position++;

            switch (c)
            {
                case '(' : return new Token(TokenKind.LeftParen);
                case ')' : return new Token(TokenKind.RightParen);
                case ',' : return new Token(TokenKind.Comma);
                case '+' : return new Token(TokenKind.Operator, op: BinOp.Add);
                case '-' : return new Token(TokenKind.Operator, op: BinOp.Subtract);
                case '*' : return new Token(TokenKind.Operator, op: BinOp.Multiply);
                case '/' : return new Token(TokenKind.Operator, op: BinOp.Divide);
                case '%' : return new Token(TokenKind.Operator, op: BinOp.Modulo);
                case '<' :
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new Token(TokenKind.Operator, op: BinOp.LessEq);
                    }

                    return new Token(TokenKind.Operator, op: BinOp.Less);
                case '>' :
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new Token(TokenKind.Operator, op: BinOp.GreaterEq);
                    }

                    return new Token(TokenKind.Operator, op: BinOp.Greater);
                case '=' :
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new Token(TokenKind.Operator, op: BinOp.Equal);
                    }

                    throw new FormatException("'=' is not an operator here");
                case '!' :
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new Token(TokenKind.Operator, op: BinOp.NotEqual);
                    }

                    return new Token(TokenKind.Operator, op: BinOp.Not, start: start, length: 1);
                case '&' :
                    if (position < source.Length && source[position] == '&')
                    {
                        position++;

                        return new Token(TokenKind.Operator, op: BinOp.And);
                    }

                    throw new FormatException("'&&' expected");
                case '|' :
                    if (position < source.Length && source[position] == '|')
                    {
                        position++;

                        return new Token(TokenKind.Operator, op: BinOp.Or);
                    }

                    throw new FormatException("'||' expected");
                default : throw new FormatException($"unexpected '{c}'");
            }
        }

        private Token Number()
        {
            var start = position;
            var value = 0;

            // digits accumulate by hand : int.Parse would add a culture check and a span walk per number
            while (position < source.Length && (uint)(source[position] - '0') <= 9)
            {
                value = value * 10 + (source[position] - '0');
                position++;
            }

            if (position < source.Length && source[position] == '.' && position + 1 < source.Length && (uint)(source[position + 1] - '0') <= 9)
            {
                position++;

                var fraction = value;
                var scale    = 1.0;
                var digits   = 0;

                while (position < source.Length && (uint)(source[position] - '0') <= 9)
                {
                    fraction = fraction * 10 + (source[position] - '0');
                    scale *= 10;
                    digits++;
                    position++;
                }

                return new Token(TokenKind.Double, number: (double)fraction / scale, start: start, length: position - start);
            }

            return new Token(TokenKind.Int, value: value, start: start, length: position - start);
        }

        private Token Identifier()
        {
            var start = position;

            while (position < source.Length && (char.IsLetterOrDigit(source[position]) || source[position] == '_')) position++;

            return new Token(TokenKind.Identifier, start: start, length: position - start);
        }
    }
}
