/*================================================================================================================*/
/*                                     UniInk (https://github.com/Arc-huangjingtong)                             */
/*                                                                                                                */
/*  Title    :  UniInk (https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator)                       */
/*  Author   :  Arc (https://github.com/Arc-huangjingtong)                                                         */
/*  Version  :  2.0.0 (AOT expression evaluator)                                                                   */
/*  Licence  :  MIT (https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator/blob/main/LICENSE)        */
/*  Support  :  [netstandard2.0 / 2.1] [C# 9.0+] [IL2CPP Support]                                                  */
/*  Feature  :  [Easy-use] [High performance] [zero GC!] [zero reflection runtime] [Thread-safe]                   */
/*                                                                                                                */
/*  How it works : the source is read once by a Pratt parser that writes flat instructions , every name becomes a   */
/*  slot number , and the evaluation is a switch loop over a value stack . No token table , no dirty flags and no   */
/*  operator scan , so the cost of a turn is linear in the size of the expression . The public surface is the one   */
/*  of 1.4 , so the same tests drive it unchanged .                                                               */
/*                                                                                                                */
/*  Layout     :  Value -> Function -> Context -> Exception -> Instructions -> Lexer -> Compiler -> Machine ->     */
/*                Operators -> UniInk                                                                             */
/*================================================================================================================*/

namespace Arc.UniInk
{
    using System;
    using System.Collections.Generic;

    /*================================================================================================================*/
    /*  Value                                                                                                         */
    /*================================================================================================================*/

    /// <summary> The value of an expression : a pooled cell the caller owns and returns with <see cref="Release"/> </summary>
    public partial class InkValue
    {
        /// <summary> The kind of the value </summary>
        public TypeCode ValueType = TypeCode.Empty;

        /// <summary> Integer value storage </summary>
        public int    ValueInt;
        /// <summary> Float value storage </summary>
        public float  ValueFloat;
        /// <summary> Double value storage </summary>
        public double ValueDouble;
        /// <summary> Boolean value storage </summary>
        public bool   ValueBool;
        /// <summary> Char value storage </summary>
        public char   ValueChar;
        /// <summary> String value storage </summary>
        public string ValueString;
        /// <summary> Object reference storage </summary>
        public object ValueObject;

        /// <summary> Indicates if this value is a getter </summary>
        public bool IsGetter;
        /// <summary> Indicates if this value is a setter </summary>
        public bool IsIsSetter;

        /// <summary> Getter action for this value </summary>
        public Action<InkValue> Getter;
        /// <summary> Setter action for this value </summary>
        public Action<InkValue> Setter;

        /// <summary> Set when a function returns it : the caller receives it instead of a pool copy </summary>
        public bool DontRelease;

        /// <summary> How many cells were taken from the pool , a diagnostic counter </summary>
        public static long GetTime;

        /// <summary> How many cells were given back , a diagnostic counter </summary>
        public static long ReleaseTime;

#if DEBUG
        /// <summary> The cell is back in the pool : leasing it again before a release is a bug </summary>
        private bool released;
#endif

        /// <summary> Take an empty cell from the pool of this thread </summary>
        public static InkValue Get()
        {
            var value = InkEvalContext.Current.TakeValue();

            value.Reset();

            return value;
        }

        /// <summary> Give the cell back : a double release is a bug and is reported in debug builds </summary>
        public static void Release(InkValue value)
        {
            if (value is null) return;

            value.ReleaseSelf();
        }

        internal void ReleaseSelf()
        {
#if DEBUG
            if (released) throw new InvalidOperationException("the InkValue was already released : the pool would hand it out twice");
#endif

            ReleaseTime++;

#if DEBUG
            released = true;
#endif

            Getter = null;
            Setter = null;
            IsGetter = false;
            IsIsSetter = false;
            DontRelease = false;
            ValueType = TypeCode.Empty;
            ValueObject = null;
            ValueString = null;

            InkEvalContext.Current.ReturnValue(this);
        }

        internal void Reset()
        {
#if DEBUG
            released = false;
#endif
            DontRelease = false;
        }

        /// <summary> Creates an InkValue containing an integer value </summary>
        /// <param name="value">The integer value to store</param>
        /// <returns>An InkValue instance containing the integer</returns>
        public static InkValue GetIntValue(int value) => Fill(Get(), TypeCode.Int32, value);

        /// <summary> Creates an InkValue containing a float value </summary>
        /// <param name="value">The float value to store</param>
        /// <returns>An InkValue instance containing the float</returns>
        public static InkValue GetFloatValue(float value) => Fill(Get(), TypeCode.Single, 0, value);

        /// <summary> Creates an InkValue containing a double value </summary>
        /// <param name="value">The double value to store</param>
        /// <returns>An InkValue instance containing the double</returns>
        public static InkValue GetDoubleValue(double value) => Fill(Get(), TypeCode.Double, 0, 0, value);

        /// <summary> Creates an InkValue containing a boolean value </summary>
        /// <param name="value">The boolean value to store</param>
        /// <returns>An InkValue instance containing the boolean</returns>
        public static InkValue GetBoolValue(bool value) => Fill(Get(), TypeCode.Boolean, 0, 0, 0, value);

        /// <summary> Creates an InkValue containing a char value </summary>
        /// <param name="value">The char value to store</param>
        /// <returns>An InkValue instance containing the char</returns>
        public static InkValue GetCharValue(char value) => Fill(Get(), TypeCode.Char, 0, 0, 0, false, value);

        /// <summary> Creates an InkValue containing a string value </summary>
        /// <param name="value">The string to store</param>
        /// <returns>An InkValue instance containing the string</returns>
        public static InkValue GetString(string value) => Fill(Get(), TypeCode.String, 0, 0, 0, false, '\0', value);

        /// <summary> Creates an InkValue containing an object reference </summary>
        /// <param name="value">The object to store</param>
        /// <returns>An InkValue instance containing the object</returns>
        public static InkValue GetObjectValue(object value) => Fill(Get(), TypeCode.Object, 0, 0, 0, false, '\0', null, value);

        private static InkValue Fill(InkValue value, TypeCode type, int intValue = 0, float floatValue = 0, double doubleValue = 0,
                                     bool boolValue = false, char charValue = '\0', string stringValue = null, object objectValue = null)
        {
            value.ValueType   = type;
            value.ValueInt    = intValue;
            value.ValueFloat  = floatValue;
            value.ValueDouble = doubleValue;
            value.ValueBool   = boolValue;
            value.ValueChar   = charValue;
            value.ValueString = stringValue;
            value.ValueObject = objectValue;

            return value;
        }

        /// <summary> A pooled copy : a read takes a snapshot , the cell itself stays with its owner </summary>
        public static InkValue Clone(InkValue value)
        {
            var copy = Get();

            CopyInto(copy, value);

            return copy;
        }

        /// <summary> Copy the value into an existing cell , so a registered variable keeps its identity </summary>
        public static void CopyInto(InkValue target, InkValue source)
        {
            if (source is null)
            {
                target.ValueType = TypeCode.Empty;

                return;
            }

            target.ValueType   = source.ValueType;
            target.ValueInt    = source.ValueInt;
            target.ValueFloat  = source.ValueFloat;
            target.ValueDouble = source.ValueDouble;
            target.ValueBool   = source.ValueBool;
            target.ValueChar   = source.ValueChar;
            target.ValueString = source.ValueString;
            target.ValueObject = source.ValueObject;
        }

        /// <summary> Sets a getter action for the InkValue </summary>
        /// <param name="value">The InkValue to modify</param>
        /// <param name="getter">The getter action to set</param>
        /// <returns>The modified InkValue</returns>
        public static InkValue SetGetter(InkValue value, Action<InkValue> getter)
        {
            value.IsGetter = true;
            value.Getter   = getter;

            return value;
        }

        /// <summary> Sets a setter action for the InkValue </summary>
        /// <remarks> The action runs after every assignment to the value ( <c>a = 3</c> ) ,
        /// so the owner of a registered variable can mirror the new value </remarks>
        /// <param name="value">The InkValue to modify</param>
        /// <param name="setter">The setter action to set</param>
        /// <returns>The modified InkValue</returns>
        public static InkValue SetSetter(InkValue value, Action<InkValue> setter)
        {
            value.IsIsSetter = true;
            value.Setter     = setter;

            return value;
        }

        /// <summary> Read an int and give the cell back </summary>
        public int GetResult_Int()
        {
            if (ValueType != TypeCode.Int32) throw new InkSyntaxException($"the value type is not [TypeCode.Int32] , it is [TypeCode.{ValueType}]");

            var result = ValueInt;
            Release(this);

            return result;
        }

        /// <summary> Get the result as a float and auto release the value </summary>
        public float GetResult_Float()
        {
            if (ValueType != TypeCode.Single) throw new InkSyntaxException($"the value type is not [TypeCode.Single] , it is [TypeCode.{ValueType}]");

            var result = ValueFloat;
            Release(this);

            return result;
        }

        /// <summary> Get the result as a double and auto release the value </summary>
        public double GetResult_Double()
        {
            if (ValueType != TypeCode.Double) throw new InkSyntaxException($"the value type is not [TypeCode.Double] , it is [TypeCode.{ValueType}]");

            var result = ValueDouble;
            Release(this);

            return result;
        }

        /// <summary> Get the result as a bool and auto release the value </summary>
        public bool GetResult_Bool()
        {
            if (ValueType != TypeCode.Boolean) throw new InkSyntaxException($"the value type is not [TypeCode.Boolean] , it is [TypeCode.{ValueType}]");

            var result = ValueBool;
            Release(this);

            return result;
        }

        /// <summary> Get the result as a char and auto release the value </summary>
        public char GetResult_Char()
        {
            if (ValueType != TypeCode.Char) throw new InkSyntaxException($"the value type is not [TypeCode.Char] , it is [TypeCode.{ValueType}]");

            var result = ValueChar;
            Release(this);

            return result;
        }

        /// <summary> Get the result as a string and auto release the value </summary>
        public string GetResult_String()
        {
            if (ValueType != TypeCode.String) throw new InkSyntaxException($"the value type is not [TypeCode.String] , it is [TypeCode.{ValueType}]");

            var result = ValueString;
            Release(this);

            return result;
        }

        /// <summary> Get the result as an object and auto release the value </summary>
        public object GetResult_Object()
        {
            if (ValueType != TypeCode.Object) throw new InkSyntaxException($"the value type is not [TypeCode.Object] , it is [TypeCode.{ValueType}]");

            var result = ValueObject;
            Release(this);

            return result;
        }

        /*-----------------------------------------------  conversions  --------------------------------------------------*/

        /// <summary> Implicit conversion from InkValue to int </summary>
        /// <param name="value">The InkValue to convert</param>
        /// <returns>The integer value</returns>
        public static implicit operator int(InkValue value) => value.ValueInt;

        /// <summary> Implicit conversion from InkValue to float </summary>
        /// <param name="value">The InkValue to convert</param>
        /// <returns>The float value</returns>
        public static implicit operator float(InkValue value) => value.ValueFloat;

        /// <summary> Implicit conversion from InkValue to double </summary>
        /// <param name="value">The InkValue to convert</param>
        /// <returns>The double value</returns>
        public static implicit operator double(InkValue value) => value.ValueDouble;

        /// <summary> Implicit conversion from InkValue to bool </summary>
        /// <param name="value">The InkValue to convert</param>
        /// <returns>The boolean value</returns>
        public static implicit operator bool(InkValue value) => value.ValueBool;

        /// <summary> Implicit conversion from InkValue to char </summary>
        /// <param name="value">The InkValue to convert</param>
        /// <returns>The character value</returns>
        public static implicit operator char(InkValue value) => value.ValueChar;

        /// <summary> Implicit conversion from InkValue to string </summary>
        /// <param name="value">The InkValue to convert</param>
        /// <returns>The string value</returns>
        public static implicit operator string(InkValue value) => value.ValueString;

        /*-----------------------------------------------  1.4 compatibility  -------------------------------------------*/

        /// <summary> Clone the current InkValue instance </summary>
        /// <returns>A new InkValue instance that is a copy of the current instance</returns>
        public InkValue Clone() => Clone(this);

        /// <summary> Identity , not value : two pool cells that look alike are still different instances </summary>
        public override bool Equals(object other) => ReferenceEquals(this, other);

        /// <summary> Override GetHashCode Method to provide the hash code of the ValueMeta instance </summary>
        /// <remarks> The hash code is based on identity , not on the value ; use the == operator to compare values </remarks>
        /// <returns>A hash code representing this InkValue instance </returns>
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);

        /// <summary> Addition operator overload for InkValue </summary>
        public static InkValue operator +(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.Add, left, right);

        /// <summary> Subtraction operator overload for InkValue </summary>
        public static InkValue operator -(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.Subtract, left, right);

        /// <summary> Multiplication operator overload for InkValue </summary>
        public static InkValue operator *(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.Multiply, left, right);

        /// <summary> Division operator overload for InkValue </summary>
        public static InkValue operator /(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.Divide, left, right);

        /// <summary> Modulo operator overload for InkValue </summary>
        public static InkValue operator %(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.Modulo, left, right);

        /// <summary> Less than operator overload for InkValue </summary>
        public static InkValue operator <(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.Less, left, right);

        /// <summary> Greater than operator overload for InkValue </summary>
        public static InkValue operator >(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.Greater, left, right);

        /// <summary> Less than or equal operator overload for InkValue </summary>
        public static InkValue operator <=(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.LessEq, left, right);

        /// <summary> Greater than or equal operator overload for InkValue </summary>
        public static InkValue operator >=(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.GreaterEq, left, right);

        /// <summary> Equality operator overload for InkValue , null safe </summary>
        public static InkValue operator ==(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.Equal, left, right);

        /// <summary> Inequality operator overload for InkValue </summary>
        public static InkValue operator !=(InkValue left, InkValue right) => InkOperatorMath.Binary(InkBinary.NotEqual, left, right);

        /// <summary> Logical NOT operator overload for InkValue </summary>
        public static InkValue operator !(InkValue value) => InkOperatorMath.Not(value);
    }

    /*================================================================================================================*/
    /*  Function                                                                                                      */
    /*================================================================================================================*/

    /// <summary> UniInk Function : Custom your own Function! </summary>
    public sealed class InkFunction
    {
        /// <summary> The function delegate that will be invoked </summary>
        public readonly Func<List<object>, object> FuncDelegate;

        /// <summary> UniInk Function : Custom your own Function! </summary>
        public InkFunction(Func<List<object>, object> func) => FuncDelegate = func;
    }

    /*================================================================================================================*/
    /*  Context                                                                                                       */
    /*================================================================================================================*/

    /// <summary> The pools and the frames of one thread </summary>
    public sealed class InkEvalContext
    {
        [ThreadStatic]
        private static InkEvalContext current;

        /// <summary> UniInk evaluation context : the pools of the calling thread and the state of the running evaluation </summary>
        /// <remarks>
        /// One context exists per thread ( created lazily ) , so several UniInk instances can be evaluated on different
        /// threads . A context keeps a stack of frames , so a registered function may call Evaluate again ( reentrancy )
        /// without releasing the temp objects of the outer call .
        /// An evaluation never mutates the UniInk instance itself , so one instance can also be shared by several threads ,
        /// as long as no function / variable is registered while an evaluation is running .
        /// </remarks>
        public static InkEvalContext Current => current ??= new InkEvalContext();

        /// <summary> The cells available on this thread , the tests lease it to prove there are no duplicates </summary>
        public readonly Queue<InkValue> ValuePool = new(128);

        private readonly List<InkValue> leased = new(128);

        internal InkValue TakeValue()
        {
            if (ValuePool.Count > 0) return ValuePool.Dequeue();

            var value = new InkValue();
            leased.Add(value);

            return value;
        }

        internal void ReturnValue(InkValue value) => ValuePool.Enqueue(value);
    }

    /*================================================================================================================*/
    /*  Exception                                                                                                     */
    /*================================================================================================================*/

    /// <summary> InkSyntaxException throw when the syntax is wrong  </summary>
    public sealed class InkSyntaxException : Exception
    {
        /// <summary> The message , plus the position and the source so the caret can be printed </summary>
        /// <param name="message"> what went wrong </param>
        /// <param name="position"> the index in the expression , -1 when it is not known </param>
        /// <param name="expression"> the source that failed </param>
        public InkSyntaxException(string message, int position = -1, string expression = null) : base(message)
        {
            Position   = position;
            Expression = expression;

            if (expression is not null && position >= 0)
            {
                Data["caret"] = new string(' ', Math.Max(0, position)) + "^";
            }
        }

        /// <summary> Constructor </summary>
        /// <param name="message"> the exception message </param>
        public InkSyntaxException(string message) : this(message, -1, null) { }

        /// <summary> Attach the position and the source after the fact , as 1.4 did </summary>
        public InkSyntaxException WithLocation(int position, string expression) => new(Message, position, expression);

        /// <summary> The zero based character index in the expression , -1 when unknown </summary>
        public int    Position   { get; }

        /// <summary> The expression that failed , null when unknown </summary>
        public string Expression { get; }

        /// <summary> Override ToString Method </summary>
        public override string ToString()
        {
            if (Expression is null || Position < 0) return Message;

            return $"{Message} at {Position} in \"{Expression}\"\n{new string(' ', Position)}^";
        }
    }

    /*================================================================================================================*/
    /*  Instructions                                                                                                  */
    /*================================================================================================================*/

    internal enum InkCode : byte
    {
        PushInt,
        PushFloat,
        PushDouble,
        PushBool,
        PushChar,
        PushConst,
        PushNull,
        LoadVariable,
        StoreVariable,
        CallFunction,
        Binary,
        Negate,
        Not,
        JumpIfFalse,
        Jump,
        Drop,
        PushLambda,
        Return
    }

    internal enum InkBinary : byte
    {
        Add, Subtract, Multiply, Divide, Modulo,
        Less, LessEq, Greater, GreaterEq,
        Equal, NotEqual,
        And, Or
    }

    internal readonly struct InkOp
    {
        public readonly InkCode Code;
        public readonly int     A;
        public readonly int     B;
        /// <summary> The zero based character index in the expression , -1 when unknown </summary>
        public readonly int     Position;
        public readonly object  Constant;
        public readonly double  Number;

        public InkOp(InkCode code, int a = 0, int b = 0, object constant = null, double number = 0, int position = -1)
        {
            Code     = code;
            A        = a;
            B        = b;
            Constant = constant;
            Number   = number;
            Position = position;
        }
    }

    /// <summary> A compiled script : instructions , the cells of the registered variables and the constants </summary>
    internal sealed class InkProgram
    {
        public readonly InkOp[]    Code;
        public readonly InkValue[] Variables;
        public readonly string[]   VariableNames;
        public readonly object[]   Constants;
        public readonly string     Source;
        public readonly int[]      GetterSlots;

        public InkProgram(InkOp[] code, InkValue[] variables, string[] variableNames, object[] constants, string source, int[] getterSlots)
        {
            Code          = code;
            Variables     = variables;
            VariableNames = variableNames;
            Constants     = constants;
            Source        = source;
            GetterSlots   = getterSlots;
        }
    }

    /*================================================================================================================*/
    /*  Lexer                                                                                                         */
    /*================================================================================================================*/

    internal enum InkToken : byte
    {
        End, Number, Char, String, Identifier, Operator, LeftParen, RightParen,
        LeftBrace, RightBrace, Comma, Semicolon, Assign, Lambda
    }

    internal readonly struct InkLexeme
    {
        public readonly InkToken Token;
        public readonly InkBinary Binary;
        public readonly int    Start;
        public readonly int    Length;
        public readonly object Value;

        public InkLexeme(InkToken token, int start, int length, object value = null, InkBinary binary = InkBinary.Add)
        {
            Token  = token;
            Start  = start;
            Length = length;
            Value  = value;
            Binary = binary;
        }
    }

    /// <summary> Reads the source in place . A name becomes a string only when a dictionary has to be asked </summary>
    internal sealed class InkLexer
    {
        private readonly string source;
        private int position;

        public InkLexer(string source) => this.source = source;

        /// <summary> Step back so the tail of a long name is read again , as 1.4 matched names by prefix </summary>
        public void Rewind(int newPosition) => position = newPosition;

        public InkLexeme Next()
        {
            while (position < source.Length && char.IsWhiteSpace(source[position])) position++;

            if (position >= source.Length) return new InkLexeme(InkToken.End, position, 0);

            var start = position;
            var c     = source[position];

            if (char.IsDigit(c)) return ReadNumber();

            if (c is '"' or '\'')
            {
                var isChar = c == '\'';
                position++;

                if (isChar) return ReadChar(start);

                return ReadString(start);
            }

            if (char.IsLetter(c) || c == '_') return ReadIdentifier();

            position++;

            switch (c)
            {
                case '(' : return new InkLexeme(InkToken.LeftParen, start, 1);
                case ')' : return new InkLexeme(InkToken.RightParen, start, 1);
                case '{' : return new InkLexeme(InkToken.LeftBrace, start, 1);
                case '}' : return new InkLexeme(InkToken.RightBrace, start, 1);
                case ',' : return new InkLexeme(InkToken.Comma, start, 1);
                case ';' : return new InkLexeme(InkToken.Semicolon, start, 1);
                case '+' : return new InkLexeme(InkToken.Operator, start, 1, binary: InkBinary.Add);
                case '-' : return new InkLexeme(InkToken.Operator, start, 1, binary: InkBinary.Subtract);
                case '*' : return new InkLexeme(InkToken.Operator, start, 1, binary: InkBinary.Multiply);
                case '/' : return new InkLexeme(InkToken.Operator, start, 1, binary: InkBinary.Divide);
                case '%' : return new InkLexeme(InkToken.Operator, start, 1, binary: InkBinary.Modulo);
                case '=' :
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary: InkBinary.Equal);
                    }

                    if (position < source.Length && source[position] == '>')
                    {
                        position++;

                        return new InkLexeme(InkToken.Lambda, start, 2);
                    }

                    return new InkLexeme(InkToken.Assign, start, 1);
                case '!' :
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary: InkBinary.NotEqual);
                    }

                    return new InkLexeme(InkToken.Operator, start, 1, binary: InkBinary.Add, value: "!");
                case '<' :
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary: InkBinary.LessEq);
                    }

                    return new InkLexeme(InkToken.Operator, start, 1, binary: InkBinary.Less);
                case '>' :
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary: InkBinary.GreaterEq);
                    }

                    return new InkLexeme(InkToken.Operator, start, 1, binary: InkBinary.Greater);
                case '&' :
                    if (position < source.Length && source[position] == '&')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary: InkBinary.And);
                    }

                    throw new InkSyntaxException("'&&' expected", start, source);
                case '|' :
                    if (position < source.Length && source[position] == '|')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary: InkBinary.Or);
                    }

                    throw new InkSyntaxException("'||' expected", start, source);
                default :
                    throw new InkSyntaxException($"unexpected character '{c}'", start, source);
            }
        }

        private InkLexeme ReadNumber()
        {
            var start = position;

            while (position < source.Length && (uint)(source[position] - '0') <= 9) position++;

            var isReal = false;

            if (position < source.Length && source[position] == '.' && position + 1 < source.Length && (uint)(source[position + 1] - '0') <= 9)
            {
                isReal = true;
                position++;

                while (position < source.Length && (uint)(source[position] - '0') <= 9) position++;
            }

            var digits = position - start;

            if (isReal || (position < source.Length && source[position] is 'f' or 'F' or 'd' or 'D'))
            {
                var suffix = position < source.Length && (source[position] is 'f' or 'F' or 'd' or 'D') ? source[position] : '\0';

                if (suffix != '\0') position++;

                var text = source.Substring(start, digits);

                if (suffix is 'f' or 'F') return new InkLexeme(InkToken.Number, start, position - start, float.Parse(text, System.Globalization.CultureInfo.InvariantCulture));

                return new InkLexeme(InkToken.Number, start, position - start, double.Parse(text, System.Globalization.CultureInfo.InvariantCulture));
            }

            return new InkLexeme(InkToken.Number, start, position - start, int.Parse(source.Substring(start, digits), System.Globalization.CultureInfo.InvariantCulture));
        }

        private InkLexeme ReadChar(int start)
        {
            var value = source[position];
            position++;

            if (value == '\\' && position < source.Length)
            {
                value = source[position] switch
                {
                    'n' => '\n'
                  , 't' => '\t'
                  , 'r' => '\r'
                  , '0' => '\0'
                  , var other => other
                };

                position++;
            }

            if (position < source.Length && source[position] == '\'') position++;

            return new InkLexeme(InkToken.Char, start, position - start, value);
        }

        private InkLexeme ReadString(int start)
        {
            var builder = new System.Text.StringBuilder();

            while (position < source.Length && source[position] != '"')
            {
                if (source[position] == '\\' && position + 1 < source.Length)
                {
                    position++;
                    builder.Append(source[position] switch { 'n' => '\n', 't' => '\t', 'r' => '\r', var other => other });
                    position++;

                    continue;
                }

                builder.Append(source[position]);
                position++;
            }

            if (position < source.Length) position++;

            return new InkLexeme(InkToken.String, start, position - start, builder.ToString());
        }

        private InkLexeme ReadIdentifier()
        {
            var start = position;

            while (position < source.Length && (char.IsLetterOrDigit(source[position]) || source[position] == '_')) position++;

            return new InkLexeme(InkToken.Identifier, start, position - start, source.Substring(start, position - start));
        }
    }


    /*================================================================================================================*/
    /*  Compiler                                                                                                      */
    /*================================================================================================================*/

    /// <summary> Reads the source once and writes the instructions : precedence is decided while it reads </summary>
    internal sealed class InkCompiler
    {
        private const int P_OR    = 1;
        private const int P_AND   = 2;
        private const int P_EQ    = 3;
        private const int P_REL   = 4;
        private const int P_ADD   = 5;
        private const int P_MUL   = 6;
        private const int P_UNARY = 7;

        private readonly UniInk ink;
        private readonly string source;
        private List<InkOp>    code      = new(64);
        private List<InkValue> variables = new(8);
        private List<string>   names     = new(8);
        private readonly List<object>   constants = new(4);
        private List<int>               getters   = new(2);

        private InkLexer  lexer;
        private InkLexeme peeked;
        private bool      hasPeek;
        private bool      leftValue = true;   // the previous statement left a value on the stack

        public InkCompiler(UniInk ink, string source)
        {
            this.ink    = ink;
            this.source = UniInk.RemoveComments(source);
        }

        public InkProgram Compile()
        {
            lexer = new InkLexer(source);

            ParseStatements();

            if (Peek().Token != InkToken.End) throw Error($"unexpected token [{Slice(Peek())}]", Peek().Start);

            Emit(new InkOp(InkCode.Return));

            return new InkProgram(code.ToArray(), variables.ToArray(), names.ToArray(), constants.ToArray(), source, getters.ToArray());
        }

        private void ParseStatements()
        {
            while (true)
            {
                var token = Peek();

                if (token.Token == InkToken.End) return;
                if (token.Token == InkToken.RightBrace) return;
                if (token.Token == InkToken.Semicolon) { Consume(); continue; }

                if (IsKeyword(token, "if"))
                {
                    ParseIf();

                    continue;
                }

                if (IsKeyword(token, "return"))
                {
                    Consume();
                    ParseExpression(0);

                    if (Peek().Token == InkToken.Semicolon) Consume();

                    Emit(new InkOp(InkCode.Return));

                    return;
                }

                if (IsKeyword(token, "var"))
                {
                    Consume();
                    ParseDeclaration();

                    continue;
                }

                // an expression statement
                if (leftValue) Emit(new InkOp(InkCode.Drop));

                ParseExpression(0);
                leftValue = true;
            }
        }

        private void ParseDeclaration()
        {
            var name = Peek();

            if (name.Token != InkToken.Identifier) throw Error("a name is expected after 'var'", name.Start);

            Consume();

            if (Peek().Token != InkToken.Assign) throw Error("'=' is expected after the name", Peek().Start);

            if (TryLocal((string)name.Value, out _)) throw Error($"the variable [{(string)name.Value}] is already declared", name.Start);

            Consume();
            ParseExpression(0);

            var slot = DeclareLocal((string)name.Value);

            Emit(new InkOp(InkCode.StoreVariable, slot, 1));
            leftValue = false;
        }

        private void ParseIf()
        {
            Consume();   // if

            if (Peek().Token != InkToken.LeftParen) throw Error("'(' is expected after 'if'", Peek().Start);

            Consume();
            ParseExpression(0);

            if (Peek().Token != InkToken.RightParen) throw Error("')' is expected", Peek().Start);

            Consume();

            var jumpToElse = code.Count;

            Emit(new InkOp(InkCode.JumpIfFalse, 0));

            ParseBlock();

            var jumpToEnd = code.Count;

            Emit(new InkOp(InkCode.Jump, 0));

            code[jumpToElse] = new InkOp(InkCode.JumpIfFalse, code.Count);

            if (IsKeyword(Peek(), "else"))
            {
                var elsePosition = Peek().Start;

                Consume();

                if (IsKeyword(Peek(), "if")) ParseIf();
                else if (Peek().Token != InkToken.LeftBrace) throw Error("the else branch is missing a block", elsePosition);
                else ParseBlock();
            }

            code[jumpToEnd] = new InkOp(InkCode.Jump, code.Count);
        }

        private void ParseBlock()
        {
            if (Peek().Token != InkToken.LeftBrace) throw Error("'{' is expected", Peek().Start);

            Consume();
            leftValue = false;
            ParseStatements();

            if (Peek().Token != InkToken.RightBrace) throw Error("'}' is expected", Peek().Start);

            Consume();
        }

        private void ParseExpression(int minPriority)
        {
            ParsePrefix();

            while (true)
            {
                var token = Peek();

                if (token.Token != InkToken.Operator) return;

                if (token.Value is "!") throw Error("'!' is only a prefix operator", token.Start);

                var (priority, binary) = InfixOf(token.Binary);

                if (priority < minPriority) return;

                Consume();
                ParseExpression(priority + 1);
                Emit(new InkOp(InkCode.Binary, (int)binary, position: token.Start));
            }
        }

        private void ParsePrefix()
        {
            var token = Peek();

            switch (token.Token)
            {
                case InkToken.Number :
                    Consume();

                    if (token.Value is float single) Emit(new InkOp(InkCode.PushFloat, number: single));
                    else if (token.Value is double number) Emit(new InkOp(InkCode.PushDouble, number: number));
                    else Emit(new InkOp(InkCode.PushInt, (int)token.Value));

                    return;

                case InkToken.Char :
                    Consume();
                    Emit(new InkOp(InkCode.PushChar, (char)token.Value));

                    return;

                case InkToken.String :
                    Consume();
                    Emit(new InkOp(InkCode.PushConst, Constant(token.Value)));

                    return;

                case InkToken.LeftParen :
                    Consume();

                    if (Peek().Token == InkToken.RightParen)
                    {
                        Consume();
                        Emit(new InkOp(InkCode.PushNull));

                        return;
                    }

                    ParseExpression(0);

                    if (Peek().Token != InkToken.RightParen) throw Error("')' is expected", Peek().Start);

                    Consume();

                    return;

                case InkToken.Operator when token.Value is "!" :
                    Consume();
                    ParseExpression(P_UNARY);
                    Emit(new InkOp(InkCode.Not));

                    return;

                case InkToken.Operator when token.Binary is InkBinary.Add :
                    Consume();
                    ParseExpression(P_UNARY);

                    return;

                case InkToken.Operator when token.Binary is InkBinary.Subtract :
                    Consume();
                    ParseExpression(P_UNARY);
                    Emit(new InkOp(InkCode.Negate));

                    return;

                case InkToken.Identifier :
                    Consume();
                    ParseName((string)token.Value, token.Start);

                    return;

                default : throw Error($"unexpected token [{Slice(token)}]", token.Start);
            }
        }

        private void ParseName(string name, int position)
        {
            switch (name)
            {
                case "true" or "True" :
                    Emit(new InkOp(InkCode.PushBool, 1));

                    return;
                case "false" or "False" :
                    Emit(new InkOp(InkCode.PushBool, 0));

                    return;
                case "null" :
                    Emit(new InkOp(InkCode.PushNull));

                    return;
            }

            if (Peek().Token == InkToken.Assign)
            {
                Consume();
                ParseExpression(0);

                if (ink.TryGetVariable(name, out var target)) Emit(new InkOp(InkCode.StoreVariable, target, 0, position: position));
                else Emit(new InkOp(InkCode.StoreVariable, names.IndexOf(name), 1, position: position));

                return;
            }

            if (Peek().Token == InkToken.LeftParen)
            {
                Consume();

                var args = ParseArguments();

                if (ink.TryGetFunction(name, out var function, out var index))
                {
                    Emit(new InkOp(InkCode.CallFunction, index, args));

                    return;
                }

                throw Error($"unknown function [{name}]", position);
            }

            if (ink.TryGetVariable(name, out var slot))
            {
                getters.Add(slot);   // every occurrence counts , the demo queues one move per letter

                Emit(new InkOp(InkCode.LoadVariable, slot));

                return;
            }

            if (TryLocal(name, out slot))
            {
                Emit(new InkOp(InkCode.LoadVariable, slot, 1));

                return;
            }

            // a policy may be a run of one letter names : `RR` is two `R` , each one fires its getter
            if (ink.TryFindPrefix(name, out var prefixSlot, out var prefixLength))
            {
                getters.Add(prefixSlot);
                Emit(new InkOp(InkCode.LoadVariable, prefixSlot));
                lexer.Rewind(position + prefixLength);
                hasPeek = false;

                return;
            }

            throw Error($"unknown identifier [{name}] : register the variable or function first", position);
        }

        private int ParseArguments()
        {
            var count = 0;

            if (Peek().Token == InkToken.RightParen)
            {
                Consume();

                return 0;
            }

            while (true)
            {
                if (IsKeyword(Peek(), "var")) ParseLambda();
                else ParseExpression(0);

                count++;

                if (Peek().Token == InkToken.Comma) { Consume(); continue; }

                if (Peek().Token != InkToken.RightParen) throw Error("')' is expected after the arguments", Peek().Start);

                Consume();

                return count;
            }
        }

        /// <summary> <c>var item =&gt; expression</c> : the body becomes a program the host can call many times </summary>
        private void ParseLambda()
        {
            Consume();   // var

            var name = Peek();

            if (name.Token != InkToken.Identifier) throw Error("a parameter name is expected after 'var'", name.Start);

            Consume();

            if (Peek().Token != InkToken.Lambda) throw Error("'=&gt;' is expected after the parameter", Peek().Start);

            Consume();

            var savedCode      = code;
            var savedVariables = variables;
            var savedNames     = names;
            var savedGetters   = getters;
            var savedLeft      = leftValue;

            code      = new List<InkOp>(16);
            variables = new List<InkValue>(1) { InkValue.Get() };
            names     = new List<string>(1) { (string)name.Value };
            getters   = new List<int>(2);
            leftValue = false;

            ParseExpression(0);
            Emit(new InkOp(InkCode.Return));

            var body = new InkProgram(code.ToArray(), variables.ToArray(), names.ToArray(), constants.ToArray(), source, getters.ToArray());

            code      = savedCode;
            variables = savedVariables;
            names     = savedNames;
            getters   = savedGetters;
            leftValue = savedLeft;

            Emit(new InkOp(InkCode.PushLambda, constant: body));
        }

        private bool TryLocal(string name, out int slot)
        {
            slot = names.IndexOf(name);

            return slot >= 0;
        }

        private int DeclareLocal(string name)
        {
            names.Add(name);
            variables.Add(InkValue.Get());

            return names.Count - 1;
        }

        private static (int Priority, InkBinary Binary) InfixOf(InkBinary op) => op switch
        {
            InkBinary.Or        => (P_OR, op)
          , InkBinary.And       => (P_AND, op)
          , InkBinary.Equal     => (P_EQ, op)
          , InkBinary.NotEqual  => (P_EQ, op)
          , InkBinary.Less      => (P_REL, op)
          , InkBinary.LessEq    => (P_REL, op)
          , InkBinary.Greater   => (P_REL, op)
          , InkBinary.GreaterEq => (P_REL, op)
          , InkBinary.Add       => (P_ADD, op)
          , InkBinary.Subtract  => (P_ADD, op)
          , _                   => (P_MUL, op)
        };

        private int Constant(object value)
        {
            constants.Add(value);

            return constants.Count - 1;
        }

        private void Emit(in InkOp op) => code.Add(op);

        private InkLexeme Peek()
        {
            if (!hasPeek)
            {
                peeked  = lexer.Next();
                hasPeek = true;
            }

            return peeked;
        }

        private void Consume() => hasPeek = false;

        private static bool IsKeyword(in InkLexeme token, string keyword) =>
            token.Token == InkToken.Identifier && (string)token.Value == keyword;

        private string Slice(in InkLexeme token) => token.Token == InkToken.End ? "end" : source.Substring(token.Start, token.Length);

        private InkSyntaxException Error(string message, int position) => new(message, position, source);
    }

    /*================================================================================================================*/
    /*  Machine                                                                                                       */
    /*================================================================================================================*/

    /// <summary> Runs the instructions : a value stack of cells and a switch loop </summary>
    /// <summary> Runs the instructions : a value stack of cells and a switch loop </summary>
    internal static class InkMachine
    {
        [ThreadStatic]
        private static InkValue[][] stacks;

        [ThreadStatic]
        private static int depth;

        /// <summary> A predicate the host can call per item : the body reruns against the bound parameter </summary>
        private static Predicate<object> CreateLambda(UniInk ink, InkProgram body) =>
            argument => InkOperatorMath.IsTruthy(Run(ink, body, argument));

        public static InkValue Run(UniInk ink, in InkProgram program) => Run(ink, program, null);

        /// <summary> Run a program , optionally with the argument of a lambda bound to its first slot </summary>
        public static InkValue Run(UniInk ink, in InkProgram program, object argument)
        {
            // a program without locals does not allocate : the two arrays below would be empty
            var cells    = program.Variables.Length == 0 ? Array.Empty<InkValue>() : new InkValue[program.Variables.Length];
            var assigned = program.Variables.Length == 0 ? Array.Empty<bool>()    : new bool[program.Variables.Length];

            if (cells.Length > 0) Array.Copy(program.Variables, cells, program.Variables.Length);

            // the program owns its cells : a lambda parameter must not write into them , they are shared by threads
            if (argument is not null && cells.Length > 0)
            {
                cells[0]    = Bind(argument);
                assigned[0] = true;
            }

            foreach (var slot in program.GetterSlots) ink.FireGetter(slot);

            var level  = depth++;
            var levels = stacks ??= new InkValue[8][];

            if (level >= levels.Length) Array.Resize(ref levels, level * 2);

            stacks = levels;

            var values = levels[level] ??= new InkValue[512];

            var sp        = 0;
            var highWater = 0;
            var result    = (InkValue)null;

            try
            {
                for (var ip = 0 ; ; )
                {
                    ref var op = ref program.Code[ip];

                    try
                    {
                        switch (op.Code)
                        {
                            case InkCode.PushInt :
                                values[sp] = InkValue.GetIntValue(op.A);
                                highWater  = Math.Max(highWater, ++sp);
                                ip++;
                                break;
                            case InkCode.PushFloat :
                                values[sp] = InkValue.GetFloatValue((float)op.Number);
                                highWater  = Math.Max(highWater, ++sp);
                                ip++;
                                break;
                            case InkCode.PushDouble :
                                values[sp] = InkValue.GetDoubleValue(op.Number);
                                highWater  = Math.Max(highWater, ++sp);
                                ip++;
                                break;
                            case InkCode.PushBool :
                                values[sp] = InkValue.GetBoolValue(op.A != 0);
                                highWater  = Math.Max(highWater, ++sp);
                                ip++;
                                break;
                            case InkCode.PushChar :
                                values[sp] = InkValue.GetCharValue((char)op.A);
                                highWater  = Math.Max(highWater, ++sp);
                                ip++;
                                break;
                            case InkCode.PushConst :
                                values[sp] = program.Constants[op.A] is string text
                                                 ? InkValue.GetString(text)
                                                 : InkValue.GetObjectValue(program.Constants[op.A]);
                                highWater  = Math.Max(highWater, ++sp);
                                ip++;
                                break;
                            case InkCode.PushNull :
                                values[sp] = null;
                                highWater  = Math.Max(highWater, ++sp);
                                ip++;
                                break;
                            case InkCode.PushLambda :
                                values[sp] = InkValue.GetObjectValue(CreateLambda(ink, (InkProgram)op.Constant));
                                highWater  = Math.Max(highWater, ++sp);
                                ip++;
                                break;
                            case InkCode.LoadVariable :
                                values[sp] = InkValue.Clone(op.B == 1 ? cells[op.A] : ink.VariableAt(op.A));
                                highWater  = Math.Max(highWater, ++sp);
                                ip++;
                                break;
                            case InkCode.StoreVariable :
                                sp--;

                                var stored = values[sp];
                                values[sp] = null;

                                if (op.B == 1)
                                {
                                    cells[op.A]    = stored;
                                    assigned[op.A] = true;
                                }
                                else
                                {
                                    var cell = ink.VariableAt(op.A);

                                    InkValue.CopyInto(cell, stored);
                                    InkValue.Release(stored);
                                    ink.NotifySetter(cell);
                                }

                                ip++;
                                break;
                            case InkCode.Drop :
                                if (sp > 0)
                                {
                                    InkValue.Release(values[--sp]);
                                    values[sp] = null;
                                }

                                ip++;
                                break;
                            case InkCode.Negate :
                                var negated = InkOperatorMath.Negate(values[sp - 1]);
                                InkValue.Release(values[sp - 1]);
                                values[sp - 1] = negated;
                                ip++;
                                break;
                            case InkCode.Not :
                                var inverted = InkOperatorMath.Not(values[sp - 1]);
                                InkValue.Release(values[sp - 1]);
                                values[sp - 1] = inverted;
                                ip++;
                                break;
                            case InkCode.Binary :
                                sp--;

                                var right = values[sp];
                                var left  = values[sp - 1];

                                values[sp - 1] = InkOperatorMath.Binary((InkBinary)op.A, left, right);
                                values[sp]     = null;

                                InkValue.Release(left);
                                InkValue.Release(right);
                                ip++;
                                break;
                            case InkCode.CallFunction :
                                sp -= op.B;

                                var callStart = sp;
                                var callValue = ink.CallFunction(op.A, values, callStart, op.B);

                                for (var i = 0 ; i < op.B ; i++)
                                {
                                    if (!ReferenceEquals(values[callStart + i], callValue)) InkValue.Release(values[callStart + i]);

                                    values[callStart + i] = null;
                                }

                                values[callStart] = callValue;
                                sp = callStart + 1;
                                ip++;
                                break;
                            case InkCode.JumpIfFalse :
                                sp--;

                                var condition = values[sp];
                                values[sp]    = null;

                                var truthy = InkOperatorMath.IsTruthy(condition);
                                InkValue.Release(condition);
                                ip = truthy ? ip + 1 : op.A;
                                break;
                            case InkCode.Jump :
                                ip = op.A;
                                break;
                            default :   // Return
                                result = sp > 0 ? values[sp - 1] : null;

                                return result;
                        }
                    }
                    catch (InkSyntaxException exception) when (exception.Position < 0)
                    {
                        throw new InkSyntaxException(exception.Message, op.Position, program.Source);
                    }
                }
            }
            finally
            {
                for (var i = 0 ; i < highWater ; i++)
                {
                    if (!ReferenceEquals(values[i], result))
                    {
                        InkValue.Release(values[i]);
                        values[i] = null;
                    }
                }

                for (var i = 0 ; i < assigned.Length ; i++)
                {
                    if (assigned[i] && !ReferenceEquals(cells[i], result)) InkValue.Release(cells[i]);
                }

                depth--;
            }
        }

        /// <summary> A fresh cell holding the argument : the program cells stay read only </summary>
        private static InkValue Bind(object argument) => argument switch
        {
            InkValue value => InkValue.Clone(value)
          , int number     => InkValue.GetIntValue(number)
          , bool flag      => InkValue.GetBoolValue(flag)
          , double real    => InkValue.GetDoubleValue(real)
          , float single   => InkValue.GetFloatValue(single)
          , char letter    => InkValue.GetCharValue(letter)
          , string text    => InkValue.GetString(text)
          , _              => InkValue.GetObjectValue(argument)
        };
    }

    /*================================================================================================================*/

    /// <summary> The arithmetic and the comparisons , with the implicit numeric promotion of the language </summary>
    internal static class InkOperatorMath
    {
        public static bool IsTruthy(InkValue value) => value is not null && value.ValueType switch
        {
            TypeCode.Boolean => value.ValueBool
          , TypeCode.Int32   => value.ValueInt != 0
          , TypeCode.Single  => value.ValueFloat != 0
          , TypeCode.Double  => value.ValueDouble != 0
          , _                => true
        };

        public static InkValue Not(InkValue value) => InkValue.GetBoolValue(!IsTruthy(value));

        public static InkValue Negate(InkValue value) => value.ValueType switch
        {
            TypeCode.Int32  => InkValue.GetIntValue(-value.ValueInt)
          , TypeCode.Single => InkValue.GetFloatValue(-value.ValueFloat)
          , TypeCode.Double => InkValue.GetDoubleValue(-value.ValueDouble)
          , _               => throw new InkSyntaxException($"operator [-] is not defined for [{value.ValueType}]")
        };

        public static InkValue Binary(InkBinary op, InkValue left, InkValue right)
        {
            if (op is InkBinary.Equal or InkBinary.NotEqual) return Equality(op, left, right);

            if (left?.ValueType is TypeCode.String || right?.ValueType is TypeCode.String)
            {
                // only string + string : no numeric promotion reaches a string , the language keeps that strict
                if (op == InkBinary.Add && left?.ValueType is TypeCode.String && right?.ValueType is TypeCode.String)
                {
                    return InkValue.GetString(left.ValueString + right.ValueString);
                }

                throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [String]");
            }

            if (left?.ValueType == TypeCode.Boolean || right?.ValueType == TypeCode.Boolean)
            {
                var a = IsTruthy(left);
                var b = IsTruthy(right);

                return op switch
                {
                    InkBinary.And   => InkValue.GetBoolValue(a && b)
                  , InkBinary.Or    => InkValue.GetBoolValue(a || b)
                  , _               => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Boolean]")
                };
            }

            if (left is null || right is null) throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [null]");

            var rank = Math.Max(Rank(left.ValueType), Rank(right.ValueType));

            var valueA = Number(left);
            var valueB = Number(right);

            if (rank <= 1) return Integer(op, (int)valueA, (int)valueB);
            if (rank == 3) return Single(op, (float)valueA, (float)valueB);

            return Real(op, valueA, valueB);
        }

        private static int Rank(TypeCode type) => type switch
        {
            TypeCode.Char    => 0
          , TypeCode.Int32   => 1
          , TypeCode.Single  => 3
          , TypeCode.Double  => 4
          , _                => throw new InkSyntaxException($"operator is not defined for [{type}]")
        };

        private static InkValue Integer(InkBinary op, int a, int b) => op switch
        {
            InkBinary.Add       => InkValue.GetIntValue(a + b)
          , InkBinary.Subtract  => InkValue.GetIntValue(a - b)
          , InkBinary.Multiply  => InkValue.GetIntValue(a * b)
          , InkBinary.Divide    => b == 0 ? throw new InkSyntaxException("division by zero") : InkValue.GetIntValue(a / b)
          , InkBinary.Modulo    => b == 0 ? throw new InkSyntaxException("division by zero") : InkValue.GetIntValue(a % b)
          , InkBinary.Less      => InkValue.GetBoolValue(a < b)
          , InkBinary.LessEq    => InkValue.GetBoolValue(a <= b)
          , InkBinary.Greater   => InkValue.GetBoolValue(a > b)
          , InkBinary.GreaterEq => InkValue.GetBoolValue(a >= b)
          , _                   => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Int32]")
        };

        private static InkValue Single(InkBinary op, float a, float b) => op switch
        {
            InkBinary.Add       => InkValue.GetFloatValue(a + b)
          , InkBinary.Subtract  => InkValue.GetFloatValue(a - b)
          , InkBinary.Multiply  => InkValue.GetFloatValue(a * b)
          , InkBinary.Divide    => InkValue.GetFloatValue(a / b)
          , InkBinary.Modulo    => InkValue.GetFloatValue(a % b)
          , InkBinary.Less      => InkValue.GetBoolValue(a < b)
          , InkBinary.LessEq    => InkValue.GetBoolValue(a <= b)
          , InkBinary.Greater   => InkValue.GetBoolValue(a > b)
          , InkBinary.GreaterEq => InkValue.GetBoolValue(a >= b)
          , _                   => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Single]")
        };

        private static InkValue Real(InkBinary op, double a, double b) => op switch
        {
            InkBinary.Add       => InkValue.GetDoubleValue(a + b)
          , InkBinary.Subtract  => InkValue.GetDoubleValue(a - b)
          , InkBinary.Multiply  => InkValue.GetDoubleValue(a * b)
          , InkBinary.Divide    => InkValue.GetDoubleValue(a / b)
          , InkBinary.Modulo    => InkValue.GetDoubleValue(a % b)
          , InkBinary.Less      => InkValue.GetBoolValue(a < b)
          , InkBinary.LessEq    => InkValue.GetBoolValue(a <= b)
          , InkBinary.Greater   => InkValue.GetBoolValue(a > b)
          , InkBinary.GreaterEq => InkValue.GetBoolValue(a >= b)
          , _                   => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Double]")
        };

        private static InkValue Equality(InkBinary op, InkValue left, InkValue right)
        {
            var equal = left is null || right is null
                            ? left is null && right is null
                            : left.ValueType == TypeCode.String || right.ValueType == TypeCode.String
                                ? Text(left) == Text(right)
                                : left.ValueType == TypeCode.Boolean || right.ValueType == TypeCode.Boolean
                                    ? IsTruthy(left) == IsTruthy(right)
                                    : Math.Abs(Number(left) - Number(right)) < 1e-9;

            return InkValue.GetBoolValue(op == InkBinary.Equal ? equal : !equal);
        }

        private static double Number(InkValue value) => value.ValueType switch
        {
            TypeCode.Int32  => value.ValueInt
          , TypeCode.Single => value.ValueFloat
          , TypeCode.Double => value.ValueDouble
          , TypeCode.Char   => value.ValueChar
          , _               => throw new InkSyntaxException($"operator is not defined for [{value.ValueType}]")
        };

        private static string Text(InkValue value) => value.ValueType switch
        {
            TypeCode.String => value.ValueString
          , TypeCode.Int32  => value.ValueInt.ToString()
          , TypeCode.Single => value.ValueFloat.ToString("0.###")
          , TypeCode.Double => value.ValueDouble.ToString("0.###")
          , TypeCode.Char   => value.ValueChar.ToString()
          , TypeCode.Boolean => value.ValueBool ? "True" : "False"
          , _               => string.Empty
        };

        private static string Symbol(InkBinary op) => op switch
        {
            InkBinary.Add      => "+"
          , InkBinary.Subtract => "-"
          , InkBinary.Multiply => "*"
          , InkBinary.Divide   => "/"
          , InkBinary.Modulo   => "%"
          , InkBinary.Less     => "<"
          , InkBinary.LessEq   => "<="
          , InkBinary.Greater  => ">"
          , InkBinary.GreaterEq => ">="
          , InkBinary.Equal    => "=="
          , InkBinary.NotEqual => "!="
          , InkBinary.And      => "&&"
          , _                  => "||"
        };
    }

    /*================================================================================================================*/
    /*  UniInk                                                                                                        */
    /*================================================================================================================*/

    /// <summary> The handle 1.4 returned from CompileLexerAndFill : it carries a compiled program now </summary>
    public sealed class InkSyntaxList
    {
        internal InkSyntaxList(UniInk owner, InkProgram program)
        {
            Owner   = owner;
            Program = program;
        }

        internal UniInk    Owner   { get; }

        internal InkProgram Program { get; }

        /// <summary> Nothing to reset : the program is immutable , kept for source compatibility </summary>
        public static void Recover(InkSyntaxList list) { }
    }

    /// <summary> Helpers that do not need an instance </summary>
    public static class UniInkExtensions
    {
        /// <summary> Strip the line and block comments , keeping string literals untouched </summary>
        /// <param name="script"> the source to clean </param>
        public static string RemoveComments(string script) => UniInk.RemoveComments(script);

        /// <summary> Null when the expression fails , as 1.4 offered </summary>
        public static int? EvaluateInt(this UniInk ink, string expression)
        {
            try
            {
                return ink.EvaluateInt(expression);
            }
            catch (InkSyntaxException)
            {
                return null;
            }
        }

        /// <summary> Null when the expression fails , so a caller may guard without a try </summary>
        /// <param name="ink"> the evaluator </param>
        /// <param name="expression"> the expression to evaluate </param>
        public static bool? EvaluateBool(this UniInk ink, string expression)
        {
            try
            {
                return ink.EvaluateBool(expression);
            }
            catch (InkSyntaxException)
            {
                return null;
            }
        }
    }

    /// <summary> The evaluator : the same public surface as 1.4 , a compiler and a stack machine inside </summary>
    public sealed class UniInk
    {
        private readonly Dictionary<string, int> variableSlots = new(32);
        private readonly List<InkValue>          variables     = new(32);
        private readonly Dictionary<string, int> functionSlots = new(32);
        private readonly List<InkFunction>       functions     = new(32);
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, InkProgram> programs = new();

        /// <summary> How many sources were actually compiled , the tests and the benchmarks read it </summary>
        public static long CompileCount;

        /*----------------------------------------------  registration  -------------------------------------------------*/

        /// <summary> Register a local variable </summary>
        /// <param name="name"> the name used inside the expression </param>
        /// <param name="value"> the variable cell , it is kept by the table </param>
        public void RegisterVariable(string name, InkValue value)
        {
            if (variableSlots.ContainsKey(name)) return;

            variableSlots[name] = variables.Count;
            variables.Add(value);
        }

        /// <summary> Register a local function </summary>
        /// <param name="name"> the name used inside the expression </param>
        /// <param name="function"> the function cell , it is kept by the table </param>
        public void RegisterFunction(string name, InkFunction function)
        {
            if (functionSlots.ContainsKey(name)) return;

            functionSlots[name] = functions.Count;
            functions.Add(function);
        }

        internal bool TryGetVariable(string name, out int slot) => variableSlots.TryGetValue(name, out slot);

        /// <summary> The longest registered name that starts the text : <c>RR</c> reads as two <c>R</c> </summary>
        internal bool TryFindPrefix(string text, out int slot, out int length)
        {
            slot   = -1;
            length = 0;

            foreach (var pair in variableSlots)
            {
                if (pair.Key.Length >= text.Length || pair.Key.Length <= length) continue;
                if (!text.StartsWith(pair.Key, StringComparison.Ordinal)) continue;

                slot   = pair.Value;
                length = pair.Key.Length;
            }

            return length > 0;
        }

        internal bool TryGetFunction(string name, out InkFunction function, out int index)
        {
            if (functionSlots.TryGetValue(name, out index))
            {
                function = functions[index];

                return true;
            }

            function = null;

            return false;
        }

        internal InkValue VariableAt(int slot) => variables[slot];

        /// <summary> A registered variable fires its getter when the name is resolved , exactly like 1.4 </summary>
        internal void FireGetter(int slot)
        {
            var cell = variables[slot];

            if (cell is { IsGetter: true }) cell.Getter(cell);
        }

        internal void NotifySetter(InkValue cell) => cell.Setter?.Invoke(cell);

        internal InkValue CallFunction(int index, InkValue[] stack, int start, int count)
        {
            var args = new List<object>(count);

            for (var i = 0 ; i < count ; i++) args.Add(stack[start + i]);

            var result = functions[index].FuncDelegate(args);

            return result switch
            {
                InkValue value => value
              , null          => null
              , _             => InkValue.GetObjectValue(result)
            };
        }

        /*-----------------------------------------------  comments  ----------------------------------------------------*/

        /// <summary> Strip the line and block comments , keeping string literals untouched </summary>
        public static string RemoveComments(string script)
        {
            var builder = new System.Text.StringBuilder(script.Length);
            var inString = false;
            var inChar   = false;

            for (var i = 0 ; i < script.Length ; i++)
            {
                var c = script[i];

                if (inString || inChar)
                {
                    builder.Append(c);

                    if (c == '\\' && i + 1 < script.Length)
                    {
                        builder.Append(script[++i]);

                        continue;
                    }

                    if (c == '"' && inString) inString = false;
                    if (c == '\'' && inChar) inChar = false;

                    continue;
                }

                if (c == '"') { inString = true; builder.Append(c); continue; }
                if (c == '\'') { inChar = true; builder.Append(c); continue; }

                if (c == '/' && i + 1 < script.Length)
                {
                    if (script[i + 1] == '/')
                    {
                        while (i < script.Length && script[i] != '\n') i++;

                        if (i < script.Length) builder.Append('\n');

                        continue;
                    }

                    if (script[i + 1] == '*')
                    {
                        i += 2;

                        while (i + 1 < script.Length && !(script[i] == '*' && script[i + 1] == '/')) i++;

                        i++;

                        continue;
                    }
                }

                builder.Append(c);
            }

            return builder.ToString();
        }

        /*-----------------------------------------------  evaluation  --------------------------------------------------*/

        /// <summary> Evaluate an expression or simple scripts </summary>
        /// <param name="expression"> the expression to Evaluate </param>
        /// <returns> return the result object , will be replaced to a InkValue </returns>
        public InkValue Evaluate(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression)) return null;

            return InkMachine.Run(this, Compile(expression));
        }

        /// <summary> Evaluate a script that may contain if / else , as 1.4 returned it </summary>
        /// <param name="expression"> the script to evaluate </param>
        /// <returns> the result , the caller reads it as an <see cref="InkValue"/> </returns>
        public object Evaluate_IfStatement(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression)) return null;

            return InkMachine.Run(this, Compile(expression));
        }

        /// <summary> Constructor that seeds the variables , as 1.4 offered </summary>
        public UniInk(IDictionary<string, InkValue> variables = null)
        {
            if (variables is null) return;

            foreach (var pair in variables) RegisterVariable(pair.Key, pair.Value);
        }

        /// <summary> Evaluate a slice of the source , as 1.4 offered </summary>
        public InkValue Evaluate(string expression, int startIndex, int endIndex) =>
            Evaluate(expression.Substring(startIndex, endIndex - startIndex + 1));

        /// <summary> Evaluate the slice of a script that may contain if / else </summary>
        /// <param name="expression"> the script </param>
        /// <param name="startIndex"> the first index , included </param>
        /// <param name="endIndex"> the last index , included </param>
        public object Evaluate_IfStatement(string expression, int startIndex, int endIndex) =>
            Evaluate_IfStatement(expression.Substring(startIndex, endIndex - startIndex + 1));

        /// <summary> Compile once , run many : the handle is a compiled program </summary>
        public InkSyntaxList CompileLexerAndFill(string expression, int startIndex, int endIndex) =>
            new(this, Compile(expression.Substring(startIndex, endIndex - startIndex + 1)));

        /// <summary> Static like 1.4 : the handle carries the instance that compiled it </summary>
        public static InkValue ExecuteProcess(InkSyntaxList list) => InkMachine.Run(list.Owner, list.Program);

        /// <summary> Run a compiled script that may contain if / else </summary>
        /// <param name="list"> the handle <see cref="CompileLexerAndFill"/> returned </param>
        public static object ExecuteProcess_IfStatement(InkSyntaxList list) => InkMachine.Run(list.Owner, list.Program);

        /// <summary> Nothing to release : kept for source compatibility </summary>
        public void ReleaseInkSyntaxList(InkSyntaxList list) { }

        /// <summary> Drop the compiled programs and the pools of this thread </summary>
        public void ClearCache()
        {
            programs.Clear();

            var context = InkEvalContext.Current;

            context.ValuePool.Clear();
        }

        /// <summary> Compile once per distinct source , then reuse the instructions </summary>
        private InkProgram Compile(string expression)
        {
            if (programs.TryGetValue(expression, out var program)) return program;

            program = new InkCompiler(this, expression).Compile();
            CompileCount++;

            if (programs.Count > 256) programs.Clear();

            programs[expression] = program;

            return program;
        }

        /// <summary> Evaluate an expression that must answer an int </summary>
        /// <param name="expression"> the expression to evaluate </param>
        public int EvaluateInt(string expression) => Evaluate(expression).GetResult_Int();

        /// <summary> Evaluate an expression that must answer a bool </summary>
        /// <param name="expression"> the expression to evaluate </param>
        public bool EvaluateBool(string expression) => Evaluate(expression).GetResult_Bool();
    }

}
