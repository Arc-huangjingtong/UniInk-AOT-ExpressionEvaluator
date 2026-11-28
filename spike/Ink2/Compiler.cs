using System;
using System.Collections.Generic;

namespace Ink2
{
    /// <summary>
    /// Source -> instructions in one pass . The parser resolves precedence while it reads , constants are folded
    /// as they appear and every name becomes a slot number , so the machine never looks anything up .
    /// </summary>
    public sealed class Compiler
    {
        private InkOp[]                           code      = new InkOp[256];
        private int                               count;
        private readonly Dictionary<string, int>  variables = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int>  functions = new(StringComparer.Ordinal);

        private readonly Dictionary<string, int>  arities   = new(StringComparer.Ordinal);
        private bool  folding = true;
        private Lexer lexer;
        private Token peek;
        private bool  hasPeek;

        public int DeclareVariable(string name)
        {
            if (variables.TryGetValue(name, out var slot)) return slot;

            slot = variables.Count;
            variables[name] = slot;

            return slot;
        }

        public int DeclareFunction(string name, int arity)
        {
            if (functions.TryGetValue(name, out var slot)) return slot;

            slot = functions.Count;
            functions[name] = slot;
            arities[name]   = arity;

            return slot;
        }

        public InkProgram Compile(string source, bool fold = true)
        {
            folding  = fold;
            lexer    = new Lexer(source);
            hasPeek  = false;
            if (code.Length < source.Length + 4) code = new InkOp[source.Length + 4];

            count = 0;

            ParseExpression(0);

            if (Peek().Kind != TokenKind.End) throw new FormatException("unexpected trailing input");

            Emit(new InkOp(OpCode.Return));

            return new InkProgram(code, count);
        }

        private const int P_OR    = 1;
        private const int P_AND   = 2;
        private const int P_EQ    = 3;
        private const int P_REL   = 4;
        private const int P_ADD   = 5;
        private const int P_MUL   = 6;
        private const int P_UNARY = 7;

        private void ParseExpression(int minPriority)
        {
            ParsePrefix();

            while (true)
            {
                var token = Peek();

                if (token.Kind != TokenKind.Operator) return;

                var (priority, op) = InfixOf(token.Operator);

                if (priority < minPriority) return;

                Consume();
                ParseExpression(priority + 1);
                EmitBinary(op);
            }
        }

        private void ParsePrefix()
        {
            var token = Peek();

            switch (token.Kind)
            {
                case TokenKind.Int :
                    Consume();
                    Emit(new InkOp(OpCode.PushInt, token.Int));

                    return;

                case TokenKind.Double :
                    Consume();
                    Emit(new InkOp(OpCode.PushDouble, number: token.Number));

                    return;

                case TokenKind.LeftParen :
                    Consume();
                    ParseExpression(0);

                    if (Peek().Kind != TokenKind.RightParen) throw new FormatException("')' expected");

                    Consume();

                    return;

                case TokenKind.Operator when token.Operator is BinOp.Subtract :
                    Consume();
                    ParseExpression(P_UNARY);
                    FoldUnary(OpCode.Negate);

                    return;

                case TokenKind.Operator when token.Operator is BinOp.Not :
                    Consume();
                    ParseExpression(P_UNARY);
                    FoldUnary(OpCode.Not);

                    return;

                case TokenKind.Identifier :
                    Consume();

                    var name  = Slice(token);
                    var slot  = variables.TryGetValue(name, out var variableSlot) ? variableSlot : -1;

                    if (slot >= 0)
                    {
                        Emit(new InkOp(OpCode.LoadSlot, slot));

                        return;
                    }

                    if (!functions.TryGetValue(name, out slot)) throw new FormatException($"unknown name [{name}]");

                    if (Peek().Kind != TokenKind.LeftParen) throw new FormatException($"'{name}' needs arguments");

                    Consume();
                    ParseArguments(slot);

                    return;

                default : throw new FormatException($"unexpected token {token.Kind}");
            }
        }

        private void ParseArguments(int slot)
        {
            var arity = 0;

            if (Peek().Kind == TokenKind.RightParen)
            {
                Consume();

                return;
            }

            while (true)
            {
                ParseExpression(0);
                arity++;

                if (Peek().Kind == TokenKind.Comma)
                {
                    Consume();

                    continue;
                }

                if (Peek().Kind != TokenKind.RightParen) throw new FormatException("')' expected after the arguments");

                Consume();

                break;
            }

            Emit(arity == 1 ? new InkOp(OpCode.Call1, slot) : new InkOp(OpCode.Call2, slot));
        }

        private void Emit(in InkOp op) => code[count++] = op;

        private void EmitBinary(BinOp op)
        {
            if (FoldBinary(op)) return;

            Emit(new InkOp(OpCode.Binary, binOp: op));
        }

        /// <summary> Both operands already constants : replace them with the result </summary>
        private bool FoldBinary(BinOp op)
        {
            if (count < 2) return false;

            var right = code[count - 1];
            var left  = code[count - 2];

            if (!folding) return false;
            if (!TryLiteral(left, out var a) || !TryLiteral(right, out var b)) return false;
            if (op is BinOp.Divide or BinOp.Modulo && (b.Kind == ValueKind.Double ? b.AsDouble == 0 : b.AsInt == 0)) return false;

            count -= 2;

            var folded = Ops.Binary(op, a, b);

            Emit(folded.Kind == ValueKind.Double
                         ? new InkOp(OpCode.PushDouble, number: folded.AsDouble)
                         : new InkOp(OpCode.PushInt, folded.AsInt));

            return true;
        }

        private void FoldUnary(OpCode op)
        {
            if (!folding || count == 0) return;

            var last = code[count - 1];

            if (!TryLiteral(last, out var value)) return;

            count--;

            var folded = op == OpCode.Negate ? Ops.Negate(value) : Ops.Not(value);

            Emit(folded.Kind == ValueKind.Double
                         ? new InkOp(OpCode.PushDouble, number: folded.AsDouble)
                         : new InkOp(OpCode.PushInt, folded.AsInt));
        }

        private static bool TryLiteral(InkOp op, out InkValue value)
        {
            switch (op.Code)
            {
                case OpCode.PushInt :
                    value = InkValue.Int(op.A);

                    return true;
                case OpCode.PushDouble :
                    value = InkValue.Double(op.Number);

                    return true;
                default :
                    value = default;

                    return false;
            }
        }

        private static (int Priority, BinOp Op) InfixOf(BinOp op) => op switch
        {
            BinOp.Or        => (P_OR, op)
          , BinOp.And       => (P_AND, op)
          , BinOp.Equal     => (P_EQ, op)
          , BinOp.NotEqual  => (P_EQ, op)
          , BinOp.Less      => (P_REL, op)
          , BinOp.LessEq    => (P_REL, op)
          , BinOp.Greater   => (P_REL, op)
          , BinOp.GreaterEq => (P_REL, op)
          , BinOp.Add       => (P_ADD, op)
          , BinOp.Subtract  => (P_ADD, op)
          , BinOp.Multiply  => (P_MUL, op)
          , BinOp.Divide    => (P_MUL, op)
          , _               => (P_MUL, op)
        };

        private string Slice(Token token) => lexer.Slice(token);

        private Token Peek()
        {
            if (!hasPeek)
            {
                peek    = lexer.Next();
                hasPeek = true;
            }

            return peek;
        }

        private void Consume() => hasPeek = false;
    }
}
