namespace Arc.UniInk
{

    /*==================================================  SUMMARY  ===================================================*/
    /* Title    :  UniInk (https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator)                       */
    /* Author   :  Arc (https://github.com/Arc-huangjingtong)                                                         */
    /* Version  :  3.0.0 (AOT expression evaluator)                                                                   */
    /* Licence  :  MIT (https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator/blob/main/LICENSE)        */
    /* Support  :  [netstandard2.0 / 2.1] [C# 9.0+] [IL2CPP Support]                                                  */
    /* Feature  :  [Easy-use] [High performance] [zero GC] [zero boxing] [no reflection] [Thread-safe] [IL2CPP]       */
    /*================================================================================================================*/

    /*===================================================  GUIDE  ====================================================*/
    /* 1. Quickly Start :                                                                                             */
    /*    // 1.1 create a new instance                                                                                */
    /*    var ink   = new UniInk();                                                                                   */
    /*                                                                                                                */
    /*    // 1.2 use Evaluate and input an expression string , the result is a value type                             */
    /*    var res01 = ink.Evaluate("3 + 5 * 2").GetResult_Int();                                                      */
    /*                                                                                                                */
    /* 2. Operate Features :                                                                                          */
    /*    // 2.1 Auto ignore WhiteSpace                                                                               */
    /*    // 2.2 Auto ignore case(Ff,Dd,(T)true,(F)false)                                                             */
    /*    var res02 = ink.Evaluate("3333.333f-3.3f+3.3f+  3.3f - 3.3F").GetResult_Float();                            */
    /*    var res03 = ink.Evaluate("true && false || True && 1+1==1+1").GetResult_Bool();                             */
    /*    // 2.3 Arithmetic overflow (because the compute is runtime)                                                 */
    /*    var res04 = ink.Evaluate("999 * 123123 * 321321 / 999 / 666").GetResult_Int();                              */
    /*    var ans04 = unchecked(999 * 123123 * 321321) / 999 / 666);                                                  */
    /*    // res04 == ans04 == 232                                                                                    */
    /*    // 2.4 A unary sign may follow an operator : 9 * -1 parses , and 9 * (-1) does the same                     */
    /*    var res05 = ink.Evaluate("9 * -1").GetResult_Int();                                                         */
    /*                                                                                                                */
    /*    // 2.5 String add keeps the type of a string                                                                */
    /*    var res06 = ink.Evaluate("\"Hello\"+\"World\"+\"!\"").GetResult_String();                                   */
    /*                                                                                                                */
    /* 3. Call C# Layer                                                                                               */
    /*    // 3.1 Register a local function : it reads the window it is given , no copy and no boxing                  */
    /*    static InkValue SUM(InkArgs args) => InkValue.Int(args.Int(0) + args.Int(1) + args.Int(2));                 */
    /*                                                                                                                */
    /*    // the register function API                                                                                */
    /*    ink.RegisterFunction("SUM", SUM);                                                                           */
    /*    var res07 = ink.Evaluate("SUM(SUM(1,2,-3),SUM(1,2,3),1) + SUM(1,2,3)").GetResult_Int();                     */
    /*                                                                                                                */
    /*    // 3.2 Register Variable , a cell the script may read and assign                                            */
    /*    ink.RegisterVariable("Age",   InkValue.Int(25));                                                            */
    /*    ink.RegisterVariable("Ages",  InkValue.Obj(new List<int>() { 11, 12, 13, 14, 15 }));                        */
    /*    ink.RegisterVariable("IsBoy", InkValue.Bool(true));                                                         */
    /*                                                                                                                */
    /* 4. Scripts Features                                                                                            */
    /*    // 4.1 Evaluate Scripts(use Semicolon[;] to split the scripts)                                              */
    /*    // 4.2 The last expression will be the result of the script, so you can use it to return a value            */
    /*    var res08 = ink.Evaluate("var a = 1; var b = 2; a + b;").GetResult_Int();                                   */
    /*    // 4.3 Can use registered functions and variables in scripts                                                */
    /*    var res09 = ink.Evaluate("var a = 1; var b = 2; SUM(a,b,Age);").GetResult_Int();                            */
    /*    // 4.4 If statement , and it is compiled to jumps like everything else                                      */
    /*    var res10 = ink.Evaluate_IfStatement("if ( a > 1 ) { return 1 } else { return 0 }").GetResult_Int();        */
    /*    // res11 needs the optional UniInk.Extensions.cs : ink.EvaluateInt(...) answers int?                        */
    /*                                                                                                                */
    /* 5. Other Features                                                                                              */
    /*                                                                                                                */
    /*    // 5.1 A lambda parameter reaches the host as a Predicate<object>                                           */
    /*    var res12 = ink.Evaluate("AgeSearch(Ages, var b => GET(b, Rarity) == 2)").GetResult_Object();               */
    /*                                                                                                                */
    /*    // 5.2 Custom Getter : runs where the name is read and answers what that read sees                          */
    /*    ink.RegisterVariable("grower", new InkVariable { OnRead = cell => InkValue.Int(cell.Value.ValueInt + 1) }); */
    /*                                                                                                                */
    /*    // 5.3 Custom Setter : runs after every assignment , with the value that was written                        */
    /*    var hp = new InkVariable { Value = InkValue.Int(100), OnWrite = value => player.Hp = value.ValueInt };      */
    /*    ink.RegisterVariable("hp", hp);                                                                             */
    /*                                                                                                                */
    /* 6. Compile Once , Run Many                                                                                     */
    /*    // 6.1 Evaluate compiles and runs in one call and allocates nothing : good for an expression                */
    /*    //     touched once .                                                                                       */
    /*    // 6.2 A rule touched every frame is compiled once and run : about five times faster .                      */
    /*    var rule = ink.Compile("hp > 0");                                                                           */
    /*                                                                                                                */
    /*    // every frame :                                                                                            */
    /*    var open = rule.Run().GetResult_Bool();                                                                     */
    /*                                                                                                                */
    /*    // 6.3 A program is a snapshot of the names it was compiled with : register first , compile after .         */
    /*    // 6.4 No reflection and no dynamic code : the same file runs on IL2CPP .                                   */
    /*================================================================================================================*/


    using System;
    using System.Collections.Generic;

    // ReSharper disable PartialTypeWithSinglePart
    // ReSharper disable InvocationIsCultureSensitive

    /// <summary> The C# Evaluator easy to use : you can execute simple expression or scripts with a string </summary>
    /// <remarks> If you want to custom your own rules , you should read the code easily and modify it ! </remarks>
    public sealed partial class UniInk
    {
        /***************************************************  Ctor  ***************************************************/

        /// <summary> Constructor : the default constructor </summary>
        public UniInk() { }

        /***************************************************  Prop  ***************************************************/

        private readonly Dictionary<string, InkVariable>             variables = new(32);
        private readonly Dictionary<string, Func<InkArgs, InkValue>> functions = new(32);

        /***************************************************  APIs  ***************************************************/

        /// <summary> Compile a source into a program the caller keeps and runs as often as it likes </summary>
        /// <remarks> Compile once , run many : a rule touched every frame is compiled here and then run with <see cref="InkProgram.Run"/> </remarks>
        /// <returns> the compiled program , it holds no state of its own </returns>
        public InkProgram Compile(string expression) => new InkCompiler(this, expression).Compile();

        /// <summary> Compile an expression and run it once </summary>
        /// <returns> the result , a value type : nothing to release </returns>
        public InkValue Evaluate(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression)) return InkValue.Null;

            var compiler = InkCompiler.Acquire(this, expression);

            try
            {
                return compiler.RunOnce();
            }
            finally
            {
                compiler.Release();
            }
        }

        /// <summary> Register a variable the script may read and assign </summary>
        /// <remarks> Register every name before compiling : a program already built keeps the names it was built with </remarks>
        /// <param name="name"> the name used inside the expression </param>
        /// <param name="variable"> the cell , it is kept by the table and never copied </param>
        public void RegisterVariable(string name, InkVariable variable) => variables.Add(name, variable);

        /// <summary> Register a host function the script may call </summary>
        /// <remarks> Register every name before compiling : a program already built keeps the names it was built with </remarks>
        /// <param name="name"> the name used inside the expression </param>
        /// <param name="function"> the delegate , it reads the arguments and answers a value </param>
        public void RegisterFunction(string name, Func<InkArgs, InkValue> function) => functions.Add(name, function);

        /// <summary> The cell registered under a name </summary>
        /// <param name="name"> the name the script wrote </param>
        /// <param name="variable"> the cell when it is registered </param>
        internal bool TryGetVariable(string name, out InkVariable variable) => variables.TryGetValue(name, out variable);

        /// <summary> The function registered under a name </summary>
        /// <param name="name"> the name the script called </param>
        /// <param name="function"> the function when it is registered </param>
        internal bool TryGetFunction(string name, out Func<InkArgs, InkValue> function) => functions.TryGetValue(name, out function);

        /// <summary> The longest registered name that starts the text : <c>RR</c> reads as two <c>R</c> </summary>
        /// <param name="text"> the name the lexer read </param>
        /// <param name="variable"> the cell of the longest registered prefix </param>
        /// <param name="length"> how many characters that prefix takes </param>
        internal bool TryFindPrefix(string text, out InkVariable variable, out int length)
        {
            variable = null;
            length   = 0;

            foreach (var pair in variables)
            {
                if (pair.Key.Length >= text.Length || pair.Key.Length <= length) continue;
                if (!text.StartsWith(pair.Key, StringComparison.Ordinal)) continue;

                variable = pair.Value;
                length   = pair.Key.Length;
            }

            return length > 0;
        }
    }


    ///  <summary> In UniInk , every valueType is Object , No Boxing! </summary>
    public readonly struct InkValue
    {
        private InkValue(TypeCode type, long bits, object reference)
        {
            this.ValueType = type;
            this.bits      = bits;
            this.reference = reference;
        }

        /*************************************************  Factory  **************************************************/

        /// <summary> The null of the language : a value of no kind </summary>
        public static InkValue Null => default;

        /// <summary> A value holding an int </summary>
        public static InkValue Int(int value) => new(TypeCode.Int32, value, null);

        /// <summary> A value holding a float , kept exact by the double round trip </summary>
        public static InkValue Float(float value) => new(TypeCode.Single, BitConverter.DoubleToInt64Bits(value), null);

        /// <summary> A value holding a double </summary>
        public static InkValue Double(double value) => new(TypeCode.Double, BitConverter.DoubleToInt64Bits(value), null);

        /// <summary> A value holding a bool </summary>
        public static InkValue Bool(bool value) => new(TypeCode.Boolean, value ? 1 : 0, null);

        /// <summary> A value holding a char </summary>
        public static InkValue Char(char value) => new(TypeCode.Char, value, null);

        /// <summary> A value holding a string </summary>
        public static InkValue Text(string value) => new(TypeCode.String, 0, value);

        /// <summary> A value holding any host object , handed back untouched by <see cref="GetResult_Object"/> </summary>
        public static InkValue Obj(object value) => new(TypeCode.Object, 0, value);

        /// <summary> A host object as a value , the shape a lambda parameter arrives in </summary>
        /// <param name="argument"> the object the host passed </param>
        public static InkValue FromHost(object argument) =>
            argument switch
            {
                InkValue value => value //
               ,
                int number => Int(number) //
               ,
                bool flag => Bool(flag) //
               ,
                double real => Double(real) //
               ,
                float single => Float(single) //
               ,
                char letter => Char(letter), string text => Text(text), null => Null, _ => Obj(argument) //
            };

        /**************************************************  Fields  **************************************************/

        /// <summary> What the value holds , the tag every read is checked against </summary>
        public TypeCode ValueType { get; }

        /// <summary> int , char , bool , or the bits of a float / double , so one field carries every scalar </summary>
        private readonly long bits;

        /// <summary> string or object , the kinds that do not fit in <see cref="bits"/> , null for the scalars </summary>
        private readonly object reference;

        /**************************************************  APIs  ****************************************************/

        /// <summary> True for the null of the language </summary>
        public bool IsNull => ValueType is TypeCode.Empty;

        /// <summary> The int , 0 when the value holds another kind </summary>
        public int ValueInt => ValueType is TypeCode.Int32 ? (int)bits : 0;

        /// <summary> The float , 0 when the value holds another kind </summary>
        public float ValueFloat => ValueType is TypeCode.Single ? (float)BitConverter.Int64BitsToDouble(bits) : 0;

        /// <summary> The double , 0 when the value holds another kind </summary>
        public double ValueDouble => ValueType is TypeCode.Double ? BitConverter.Int64BitsToDouble(bits) : 0;

        /// <summary> The bool , false when the value holds another kind </summary>
        public bool ValueBool => ValueType is TypeCode.Boolean && bits != 0;

        /// <summary> The char , the zero char when the value holds another kind </summary>
        public char ValueChar => ValueType is TypeCode.Char ? (char)bits : '\0';

        /// <summary> The string , null when the value holds another kind </summary>
        public string ValueString => reference as string;

        /// <summary> The object , null when the value holds another kind </summary>
        public object ValueObject => reference;

        /// <summary> The value as a number , the four numeric kinds only </summary>
        /// <exception cref="InkSyntaxException"> the value is not a number </exception>
        public double Number => ValueType switch { TypeCode.Int32 => (int)bits, TypeCode.Char => (char)bits, TypeCode.Single => BitConverter.Int64BitsToDouble(bits), TypeCode.Double => BitConverter.Int64BitsToDouble(bits), _ => throw new InkSyntaxException($"the value type is not a number , it is [TypeCode.{ValueType}]") };

        /// <summary> The value as an int </summary>
        /// <exception cref="InkSyntaxException"> the value holds another kind </exception>
        public int GetResult_Int() => ValueType is TypeCode.Int32 ? (int)bits : throw Mismatch(TypeCode.Int32);

        /// <summary> The value as a float </summary>
        /// <exception cref="InkSyntaxException"> the value holds another kind </exception>
        public float GetResult_Float() => ValueType is TypeCode.Single ? (float)BitConverter.Int64BitsToDouble(bits) : throw Mismatch(TypeCode.Single);

        /// <summary> The value as a double </summary>
        /// <exception cref="InkSyntaxException"> the value holds another kind </exception>
        public double GetResult_Double() => ValueType is TypeCode.Double ? BitConverter.Int64BitsToDouble(bits) : throw Mismatch(TypeCode.Double);

        /// <summary> The value as a bool </summary>
        /// <exception cref="InkSyntaxException"> the value holds another kind </exception>
        public bool GetResult_Bool() => ValueType is TypeCode.Boolean ? bits != 0 : throw Mismatch(TypeCode.Boolean);

        /// <summary> The value as a char </summary>
        /// <exception cref="InkSyntaxException"> the value holds another kind </exception>
        public char GetResult_Char() => ValueType is TypeCode.Char ? (char)bits : throw Mismatch(TypeCode.Char);

        /// <summary> The value as a string </summary>
        /// <exception cref="InkSyntaxException"> the value holds another kind </exception>
        public string GetResult_String() => ValueType is TypeCode.String ? reference as string : throw Mismatch(TypeCode.String);

        /// <summary> The value as the host object it carries </summary>
        /// <exception cref="InkSyntaxException"> the value holds another kind </exception>
        public object GetResult_Object() => ValueType is TypeCode.Object ? reference : throw Mismatch(TypeCode.Object);

        /// <summary> The error a typed read raises , naming what was asked for and what the value holds </summary>
        /// <param name="expected"> the kind the caller wanted </param>
        private InkSyntaxException Mismatch(TypeCode expected) => new($"the value type is not [TypeCode.{expected}] , it is [TypeCode.{ValueType}]");

        /// <summary> The value as text , the shape the <c>+</c> of two strings would give </summary>
        public override string ToString() =>
            ValueType switch
            {
                TypeCode.Int32 => ((int)bits).ToString() //
               ,
                TypeCode.Single => ((float)BitConverter.Int64BitsToDouble(bits)).ToString() //
               ,
                TypeCode.Double => BitConverter.Int64BitsToDouble(bits).ToString() //
               ,
                TypeCode.Char => ((char)bits).ToString() //
               ,
                TypeCode.Boolean => (bits != 0).ToString() //
               ,
                _ => reference?.ToString() ?? "null"
            };
    }


    /// <summary> InkVariable : the one mutable cell the script reads and writes </summary>
    public sealed class InkVariable
    {
        /// <summary> An empty cell , value null </summary>
        public InkVariable() { }

        /// <summary> A cell that starts at a value </summary>
        public InkVariable(InkValue value) => Value = value;

        /// <summary> The current value , what a read answers when there is no <see cref="OnRead"/> </summary>
        public InkValue Value;

        /// <summary> Runs on every read of the name and answers the value that read sees </summary>
        public Func<InkVariable, InkValue> OnRead;

        /// <summary> Runs after every assignment , with the value that was written </summary>
        public Action<InkValue> OnWrite;

        /// <summary> Read the cell , letting the getter refresh it first </summary>
        public InkValue Read() => OnRead is null ? Value : Value = OnRead(this);

        /// <summary> Write the cell , then let the setter mirror it </summary>
        public void Write(InkValue value)
        {
            Value = value;

            OnWrite?.Invoke(value);
        }

        /// <summary> A cell that starts at an int </summary>
        public static implicit operator InkVariable(int value) => new(InkValue.Int(value));

        /// <summary> A cell that starts at a float </summary>
        public static implicit operator InkVariable(float value) => new(InkValue.Float(value));

        /// <summary> A cell that starts at a double </summary>
        public static implicit operator InkVariable(double value) => new(InkValue.Double(value));

        /// <summary> A cell that starts at a bool </summary>
        public static implicit operator InkVariable(bool value) => new(InkValue.Bool(value));

        /// <summary> A cell that starts at a char </summary>
        public static implicit operator InkVariable(char value) => new(InkValue.Char(value));

        /// <summary> A cell that starts at a string </summary>
        public static implicit operator InkVariable(string value) => new(InkValue.Text(value));

        /// <summary> A cell that starts at a value </summary>
        public static implicit operator InkVariable(InkValue value) => new(value);
    }


    /// <summary> Using for InkFuction : the error the script raises when it cannot run </summary>
    public readonly struct InkArgs
    {
        private readonly InkValue[] values;
        private readonly int        start;

        internal InkArgs(InkValue[] values, int start)
        {
            this.values = values;
            this.start  = start;
        }

        /// <summary> The argument at an index , whatever kind it holds </summary>
        public InkValue this[int index] => values[start + index];

        /// <summary> The argument as an int </summary>
        public int Int(int index) => At(index, TypeCode.Int32).ValueInt;

        /// <summary> The argument as a float </summary>
        public float Float(int index) => At(index, TypeCode.Single).ValueFloat;

        /// <summary> The argument as a double </summary>
        public double Double(int index) => At(index, TypeCode.Double).ValueDouble;

        /// <summary> The argument as a bool </summary>
        public bool Bool(int index) => At(index, TypeCode.Boolean).ValueBool;

        /// <summary> The argument as a char </summary>
        public char Char(int index) => At(index, TypeCode.Char).ValueChar;

        /// <summary> The argument as a string </summary>
        public string Text(int index) => At(index, TypeCode.String).ValueString;

        /// <summary> The argument as the host object it carries </summary>
        public object Object(int index) => At(index, TypeCode.Object).ValueObject;

        private InkValue At(int index, TypeCode expected)
        {
            var value = values[start + index];

            if (value.ValueType != expected)
            {
                throw new InkSyntaxException($"argument {index} is [TypeCode.{value.ValueType}] , the host asked for [TypeCode.{expected}]");
            }

            return value;
        }
    }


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
        }

        /// <summary> The zero based character index in the expression , -1 when unknown </summary>
        public int Position { get; }

        /// <summary> The expression that failed , null when unknown </summary>
        public string Expression { get; }

        /// <summary> Override ToString Method </summary>
        public override string ToString()
        {
            return Expression is null || Position < 0 ? Message : $"{Message} at {Position} in \"{Expression}\"\n{new string(' ', Position)}^";
        }
    }


    /// <summary> The instructions , one byte each : the machine switches on it </summary>
    internal enum InkCode : byte
    {
        PushInt,       // the int in A
        PushFloat,     // the float in Number
        PushDouble,    // the double in Number
        PushBool,      // 0 or 1 in A
        PushChar,      // the char in A
        PushConst,     // the string at index A of the constants
        PushNull,      // the null of the language
        LoadVariable,  // the local slot in A , or the cell in Constant
        StoreVariable, // pop into the local slot in A , or into the cell in Constant
        CallFunction,  // the host function in Constant , B arguments
        Binary,        // pop two , apply the InkBinary in A
        Negate,        // negate the top
        Not,           // flip the truth of the top
        JumpIfFalse,   // pop the condition , jump to A when it is false
        Jump,          // jump to A
        Drop,          // pop and forget
        PushLambda,    // push the predicate of the body in Constant
        Return         // hand the top back to the caller
    }


    /// <summary> The binary operators , the byte an <see cref="InkCode.Binary"/> carries </summary>
    internal enum InkBinary : byte
    {
        Add,       // +
        Subtract,  // -
        Multiply,  // *
        Divide,    // /
        Modulo,    // %
        Less,      // <
        LessEq,    // <=
        Greater,   // >
        GreaterEq, // >=
        Equal,     // ==
        NotEqual,  // !=
        And,       // &&
        Or         // ||
    }


    /// <summary> One instruction : the opcode , two small operands and the payload one kind of instruction needs </summary>
    internal readonly struct InkOp
    {
        public InkOp(InkCode code, int a = 0, int b = 0, object constant = null, double number = 0, int position = -1)
        {
            Code     = code;
            A        = a;
            B        = b;
            Constant = constant;
            Number   = number;
            Position = position;
        }

        /// <summary> what to do </summary>
        public readonly InkCode Code;

        /// <summary> the first operand : a local slot , a constant index , a jump target </summary>
        public readonly int A;

        /// <summary> the second operand : the frame flag of a load , the argument count of a call </summary>
        public readonly int B;

        /// <summary> The zero based character index in the expression , -1 when unknown </summary>
        public readonly int Position;

        /// <summary> the payload : a variable cell , a host function , a lambda body , a constant too large for <see cref="Number"/> </summary>
        public readonly object Constant;

        /// <summary> the payload of the numeric pushes </summary>
        public readonly double Number;
    }


    /// <summary> A compiled script : instructions , the constants and how many local slots the frame needs </summary>
    public sealed class InkProgram
    {
        /// <summary> the instructions , executed front to back </summary>
        internal readonly InkOp[] Code;

        /// <summary> the strings and lambdas the instructions point at </summary>
        internal readonly object[] Constants;

        /// <summary> the source the program was compiled from , for the error messages </summary>
        public readonly string Source;

        /// <summary> How many slots the frame needs , the locals of the script </summary>
        internal readonly int LocalCount;

        /// <summary> How deep the value stack can get </summary>
        internal readonly int MaxDepth;

        internal Predicate<object> Lambda;

        internal InkProgram(InkOp[] code, int localCount, object[] constants, string source, int maxDepth)
        {
            Code       = code;
            LocalCount = localCount;
            Constants  = constants;
            Source     = source;
            MaxDepth   = maxDepth;
        }

        /// <summary> Run the program and answer its result </summary>
        /// <returns> the value the script answers , <see cref="InkValue.Null"/> when it answers nothing </returns>
        public InkValue Run() => InkMachine.Run(this, null);
    }


    /// <summary> What a lexeme is , the machine never sees one , the compiler consumes them while it reads </summary>
    internal enum InkToken : byte
    {
        End,
        Number,
        Char,
        String,
        Identifier,
        Operator,
        LeftParen,
        RightParen,
        LeftBrace,
        RightBrace,
        Comma,
        Semicolon,
        Assign,
        Lambda
    }


    internal readonly struct InkLexeme
    {
        public readonly InkToken  Token;
        public readonly InkBinary Binary;
        public readonly int       Start;
        public readonly int       Length;

        /// <summary> the literal of a number , a char , a string , or the text of a name </summary>
        public readonly InkValue Value;

        public InkLexeme(InkToken token, int start, int length, InkValue value = default, InkBinary binary = InkBinary.Add)
        {
            Token  = token;
            Start  = start;
            Length = length;
            Value  = value;
            Binary = binary;
        }
    }


    /// <summary> Interns the names a script uses , so a repeated evaluation builds no string of its own </summary>
    internal static class InkNames
    {
        [ThreadStatic]
        private static Dictionary<int, List<string>> buckets;

        /// <summary> how many names are remembered before the table starts over </summary>
        private const int LIMIT = 512;

        private static int count;

        /// <summary> The text of a range of the source , shared with every other script that uses the same name </summary>
        /// <param name="source"> the script being read </param>
        /// <param name="start"> where the name starts </param>
        /// <param name="length"> how many characters it takes </param>
        public static string Intern(string source, int start, int length)
        {
            var hash  = HashOf(source, start, length);
            var table = buckets ??= new Dictionary<int, List<string>>(64);

            if (table.TryGetValue(hash, out var bucket))
            {
                foreach (var candidate in bucket)
                {
                    if (candidate.Length == length && string.CompareOrdinal(candidate, 0, source, start, length) == 0) return candidate;
                }
            }
            else
            {
                table[hash] = bucket = new List<string>(4);
            }

            var text = source.Substring(start, length);

            bucket.Add(text);

            if (++count > LIMIT)
            {
                table.Clear();
                count = 0;
            }

            return text;
        }

        private static int HashOf(string source, int start, int length)
        {
            var hash = 17;

            for (var i = start ; i < start + length ; i++) hash = unchecked(hash * 31 + source[i]);

            return hash;
        }
    }


    /// <summary>
    /// Reads the source once and writes the instructions as it goes : a Pratt parser , so the precedence is decided
    /// while it reads . Scanning is the <c>scanner</c> field plus the readers below , over the same source .
    /// </summary>
    internal sealed class InkCompiler
    {
        private const int P_OR    = 1;
        private const int P_AND   = 2;
        private const int P_EQ    = 3;
        private const int P_REL   = 4;
        private const int P_ADD   = 5;
        private const int P_MUL   = 6;
        private const int P_UNARY = 7;

        /// <summary> one compiler per reentrancy level , reused by <see cref="UniInk.Evaluate"/> </summary>
        [ThreadStatic]
        private static InkCompiler[] pool;

        /// <summary> how deep the current chain of evaluations is </summary>
        [ThreadStatic]
        private static int poolDepth;

        /// <summary>
        /// How big a buffer may stay in the pool . A script lives in about 32 bytes per instruction , so this keeps a
        /// rule of any realistic size without letting one pathological script pin memory for the rest of the session .
        /// </summary>
        private const int KEEP_CAPACITY = 4096;

        /// <summary> the instructions of a one-off compile , reused so <see cref="UniInk.Evaluate"/> allocates nothing </summary>
        private InkOp[] scratchCode;

        /// <summary> the constants of a one-off compile , reused the same way </summary>
        private object[] scratchConstants;

        private UniInk      ink;
        private string      source;
        private List<InkOp> code;

        /// <summary> the next character of the source to read </summary>
        private int scanner;

        private          int          depth;
        private          List<string> names     = new(8);
        private readonly List<object> constants = new(4);


        /// <summary> the one token the parser looks at twice , kept instead of rewinding the lexer </summary>
        private InkLexeme peeked;

        /// <summary> whether <see cref="peeked"/> holds a token </summary>
        private bool hasPeek;

        private bool leftValue = true; // the previous statement left a value on the stack

        public InkCompiler(UniInk ink, string source)
        {
            this.ink    = ink;
            this.source = source;

            // a script turns into roughly one instruction per two characters , a starting point the list still
            // grows past when the guess is low
            code = new List<InkOp>(Math.Max(source.Length / 2, 8));
        }

        /// <summary> A compiler from the pool of this thread , cleared and pointed at a new source </summary>
        /// <remarks> The caller must hand it back with <see cref="Release"/> , even when the parse throws </remarks>
        /// <param name="ink"> the interpreter whose names are resolved </param>
        /// <param name="source"> the script to read </param>
        public static InkCompiler Acquire(UniInk ink, string source)
        {
            var level  = poolDepth++;
            var levels = pool ??= new InkCompiler[4];

            if (level >= levels.Length) Array.Resize(ref levels, level * 2);

            pool = levels;

            var compiler = levels[level] ??= new InkCompiler(ink, source);

            compiler.ink       = ink;
            compiler.source    = source;
            compiler.scanner   = 0;
            compiler.depth     = 0;
            compiler.hasPeek   = false;
            compiler.leftValue = true;
            compiler.MaxDepth  = 0;

            compiler.code.Clear();
            compiler.names.Clear();
            compiler.constants.Clear();

            return compiler;
        }

        /// <summary> Give the compiler back , keeping its buffers for the next call </summary>
        public void Release()
        {
            // a script that needed a huge buffer must not pin it for the rest of the session
            if (code.Capacity > KEEP_CAPACITY) code = new List<InkOp>(16);

            // the constants array holds strings : drop them so the pool keeps no caller's text alive
            if (scratchConstants is not null) Array.Clear(scratchConstants, 0, scratchConstants.Length);

            if (scratchCode is not null      && scratchCode.Length      > KEEP_CAPACITY) scratchCode      = null;
            if (scratchConstants is not null && scratchConstants.Length > KEEP_CAPACITY) scratchConstants = null;

            code.Clear();
            names.Clear();
            constants.Clear();

            source = null; // the pooled instance must not keep a caller's string alive
            ink    = null;

            poolDepth--;
        }

        /// <summary> Read the source and run it at once , through buffers this compiler keeps </summary>
        /// <remarks> Nothing is handed to the caller , so nothing has to be allocated : this is the <c>Evaluate</c> path </remarks>
        /// <returns> the value the script answers </returns>
        public InkValue RunOnce()
        {
            ParseProgram();

            var count = code.Count;

            if (scratchCode is null || scratchCode.Length < count) scratchCode = new InkOp[count];

            code.CopyTo(scratchCode, 0);

            var constantCount = constants.Count;

            if (scratchConstants is null || scratchConstants.Length < constantCount) scratchConstants = new object[Math.Max(constantCount, 4)];

            constants.CopyTo(scratchConstants, 0);

            return InkMachine.Run(scratchCode, scratchConstants, names.Count, MaxDepth, source, null);
        }

        /// <summary> Read the whole source once and hand back the program </summary>
        public InkProgram Compile()
        {
            ParseProgram();

            return new InkProgram(code.ToArray(), names.Count, constants.ToArray(), source, MaxDepth);
        }

        /// <summary> Read every statement and close the program with its <see cref="InkCode.Return"/> </summary>
        private void ParseProgram()
        {
            ParseStatements();

            if (Peek().Token != InkToken.End) throw Error($"unexpected token [{Slice(Peek())}]", Peek().Start);

            Emit(new InkOp(InkCode.Return));
        }

        /// <summary> A script is a list of statements split by the semicolon , the last one is the result </summary>
        private void ParseStatements()
        {
            while (true)
            {
                var token = Peek();

                if (token.Token is InkToken.End or InkToken.RightBrace) return;

                if (token.Token == InkToken.Semicolon)
                {
                    Consume();
                    continue;
                }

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

        /// <summary> `var a = 1;` : the name becomes a slot of the frame , the value stays an instruction </summary>
        private void ParseDeclaration()
        {
            var name = Peek();

            if (name.Token != InkToken.Identifier) throw Error("a name is expected after 'var'", name.Start);

            Consume();

            if (Peek().Token != InkToken.Assign) throw Error("'=' is expected after the name", Peek().Start);

            if (TryLocal(name.Value.ValueString, out _)) throw Error($"the variable [{name.Value.ValueString}] is already declared", name.Start);

            Consume();
            ParseExpression(0);

            var slot = DeclareLocal(name.Value.ValueString);

            Emit(new InkOp(InkCode.StoreVariable, slot, 1));
            leftValue = false;
        }

        /// <summary> `if / else if / else { return … }` lowered to jumps : no second interpreter is involved </summary>
        private void ParseIf()
        {
            Consume(); // if

            if (Peek().Token != InkToken.LeftParen) throw Error("'(' is expected after 'if'", Peek().Start);

            Consume();
            ParseExpression(0);

            if (Peek().Token != InkToken.RightParen) throw Error("')' is expected", Peek().Start);

            Consume();

            var jumpToElse = code.Count;

            Emit(new InkOp(InkCode.JumpIfFalse));

            ParseBlock();

            var jumpToEnd = code.Count;

            Emit(new InkOp(InkCode.Jump));

            code[jumpToElse] = new InkOp(InkCode.JumpIfFalse, code.Count);

            if (IsKeyword(Peek(), "else"))
            {
                var elsePosition = Peek().Start;

                Consume();

                if (IsKeyword(Peek(), "if"))
                    ParseIf();
                else if (Peek().Token != InkToken.LeftBrace)
                    throw Error("the else branch is missing a block", elsePosition);
                else
                    ParseBlock();
            }

            code[jumpToEnd] = new InkOp(InkCode.Jump, code.Count);
        }

        /// <summary> Read the statements of a branch up to the closing brace </summary>
        private void ParseBlock()
        {
            if (Peek().Token != InkToken.LeftBrace) throw Error("'{' is expected", Peek().Start);

            Consume();
            leftValue = false;
            ParseStatements();

            if (Peek().Token != InkToken.RightBrace) throw Error("'}' is expected", Peek().Start);

            Consume();
        }

        /// <summary>
        /// The core of the Pratt parser : read a prefix , then keep taking infix operators whose priority is at least
        /// <paramref name="minPriority"/> . Every step writes its instruction , so the tree never exists .
        /// </summary>
        /// <param name="minPriority"> the priority the caller already committed to , one more than its own </param>
        private void ParseExpression(int minPriority)
        {
            ParsePrefix();

            while (true)
            {
                var token = Peek();

                if (token.Token != InkToken.Operator) return;

                if (token.Value.ValueString is "!") throw Error("'!' is only a prefix operator", token.Start);

                var (priority, binary) = InfixOf(token.Binary);

                if (priority < minPriority) return;

                Consume();
                ParseExpression(priority + 1);
                Emit(new InkOp(InkCode.Binary, (int)binary, position : token.Start));
            }
        }

        /// <summary> Read the start of an operand : a literal , a name , a call , a lambda , a unary sign , a bracket </summary>
        private void ParsePrefix()
        {
            var token = Peek();

            switch (token.Token)
            {
                case InkToken.Number :
                    Consume();

                    if (token.Value.ValueType is TypeCode.Single)
                        Emit(new InkOp(InkCode.PushFloat, number : token.Value.ValueFloat));
                    else if (token.Value.ValueType is TypeCode.Double)
                        Emit(new InkOp(InkCode.PushDouble, number : token.Value.ValueDouble));
                    else
                        Emit(new InkOp(InkCode.PushInt, token.Value.ValueInt));

                    return;

                case InkToken.Char :
                    Consume();
                    Emit(new InkOp(InkCode.PushChar, token.Value.ValueChar));

                    return;

                case InkToken.String :
                    Consume();
                    Emit(new InkOp(InkCode.PushConst, Constant(token.Value.ValueString)));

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

                case InkToken.Operator when token.Value.ValueString is "!" :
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
                    ParseName(token.Value.ValueString, token.Start);

                    return;

                default : throw Error($"unexpected token [{Slice(token)}]", token.Start);
            }
        }

        /// <summary> A bare name : a local , a registered variable , a call , a lambda or a constant true / false </summary>
        /// <param name="name"> the name as it was read </param>
        /// <param name="position"> where it starts , for the diagnostics </param>
        private void ParseName(string name, int position)
        {
            switch (name)
            {
                case "true" or "True" :
                    Emit(new InkOp(InkCode.PushBool, 1));
                    return;
                case "false" or "False" :
                    Emit(new InkOp(InkCode.PushBool));
                    return;
                case "null" :
                    Emit(new InkOp(InkCode.PushNull));
                    return;
            }

            if (Peek().Token == InkToken.Assign)
            {
                Consume();
                ParseExpression(0);

                if (ink.TryGetVariable(name, out var target))
                {
                    Emit(new InkOp(InkCode.StoreVariable, constant : target, position : position));
                }
                else
                {
                    Emit(new InkOp(InkCode.StoreVariable, names.IndexOf(name), 1, position : position));
                }

                return;
            }

            if (Peek().Token == InkToken.LeftParen)
            {
                Consume();

                var args = ParseArguments();

                if (ink.TryGetFunction(name, out var function))
                {
                    Emit(new InkOp(InkCode.CallFunction, b : args, constant : function));

                    return;
                }

                throw Error($"unknown function [{name}]", position);
            }

            if (ink.TryGetVariable(name, out var variable))
            {
                // every occurrence is its own load , so the getter of the cell fires once per occurrence at run time
                Emit(new InkOp(InkCode.LoadVariable, constant : variable));

                return;
            }

            if (TryLocal(name, out var slot))
            {
                Emit(new InkOp(InkCode.LoadVariable, slot, 1));

                return;
            }

            // a policy may be a run of one letter names : `RR` is two `R` , each one fires its getter
            if (ink.TryFindPrefix(name, out var prefix, out var prefixLength))
            {
                Emit(new InkOp(InkCode.LoadVariable, constant : prefix));
                scanner = position + prefixLength;
                hasPeek = false;

                return;
            }

            throw Error($"unknown identifier [{name}] : register the variable or function first", position);
        }

        /// <summary> Read `( a , b , c )` and leave the count on the stack of instructions </summary>
        /// <returns> how many arguments were written </returns>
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
                if (IsKeyword(Peek(), "var"))
                    ParseLambda();
                else
                    ParseExpression(0);

                count++;

                if (Peek().Token == InkToken.Comma)
                {
                    Consume();
                    continue;
                }

                if (Peek().Token != InkToken.RightParen) throw Error("')' is expected after the arguments", Peek().Start);

                Consume();

                return count;
            }
        }

        /// <summary> <c>var item =&gt; expression</c> : the body becomes a program the host can call many times </summary>
        /// <summary> `var x => body` compiled into its own program , handed to the host as a Predicate&lt;object&gt; </summary>
        private void ParseLambda()
        {
            Consume(); // var

            var name = Peek();

            if (name.Token != InkToken.Identifier) throw Error("a parameter name is expected after 'var'", name.Start);

            Consume();

            if (Peek().Token != InkToken.Lambda) throw Error("'=&gt;' is expected after the parameter", Peek().Start);

            Consume();

            var savedCode     = code;
            var savedNames    = names;
            var savedLeft     = leftValue;
            var savedDepth    = depth;
            var savedMaxDepth = MaxDepth;

            code      = new List<InkOp>(8);
            names     = new List<string>(1) { name.Value.ValueString };
            leftValue = false;
            depth     = 0;
            MaxDepth  = 0;

            ParseExpression(0);
            Emit(new InkOp(InkCode.Return));

            var body = new InkProgram(code.ToArray(), names.Count, constants.ToArray(), source, MaxDepth);

            // the delegate closes over the body , so it can only be built once the body exists
            body.Lambda = argument => InkOperatorMath.IsTruthy(InkMachine.Run(body, argument));

            code      = savedCode;
            names     = savedNames;
            leftValue = savedLeft;
            depth     = savedDepth;
            MaxDepth  = Math.Max(savedMaxDepth, body.MaxDepth);

            Emit(new InkOp(InkCode.PushLambda, constant : body));
        }

        /// <summary> The slot of a local , looking from the innermost scope out </summary>
        /// <param name="name"> the name to resolve </param>
        /// <param name="slot"> the slot when it was found </param>
        /// <returns> true when the name is a local of the script </returns>
        private bool TryLocal(string name, out int slot)
        {
            slot = names.IndexOf(name);

            return slot >= 0;
        }

        private int DeclareLocal(string name)
        {
            names.Add(name);

            return names.Count - 1;
        }

        /// <summary> The precedence climbing table : the higher the number , the tighter the operator binds </summary>
        private static (int Priority, InkBinary Binary) InfixOf(InkBinary op) =>
            op switch
            {
                InkBinary.Or        => (P_OR, op),  //
                InkBinary.And       => (P_AND, op), //
                InkBinary.Equal     => (P_EQ, op),  //
                InkBinary.NotEqual  => (P_EQ, op),  //
                InkBinary.Less      => (P_REL, op), //
                InkBinary.LessEq    => (P_REL, op), //
                InkBinary.Greater   => (P_REL, op), //
                InkBinary.GreaterEq => (P_REL, op), //
                InkBinary.Add       => (P_ADD, op), //
                InkBinary.Subtract  => (P_ADD, op), //
                _                   => (P_MUL, op)
            };

        private int Constant(object value)
        {
            constants.Add(value);

            return constants.Count - 1;
        }

        /// <summary> The deepest the value stack can get , the machine uses it to clear its slots afterwards </summary>
        public int MaxDepth { get; private set; }

        /// <summary> Write an instruction and follow the stack depth , which is linear even across the jumps </summary>
        private void Emit(in InkOp op)
        {
            code.Add(op);

            depth += op.Code switch
            {
                InkCode.PushInt or InkCode.PushFloat or InkCode.PushDouble or InkCode.PushBool or
                    InkCode.PushChar or InkCode.PushConst or InkCode.PushNull or InkCode.PushLambda or
                    InkCode.LoadVariable => 1,
                InkCode.StoreVariable or InkCode.Drop or InkCode.JumpIfFalse => -1, InkCode.Binary => -1, _ => 0
            };

            if (depth > MaxDepth) MaxDepth = depth;
        }

        private InkLexeme Peek()
        {
            if (!hasPeek)
            {
                peeked  = Next();
                hasPeek = true;
            }

            return peeked;
        }

        private void Consume() => hasPeek = false;

        private static bool IsKeyword(in InkLexeme token, string keyword) => token.Token == InkToken.Identifier && token.Value.ValueString == keyword;

        private string Slice(in InkLexeme token) => token.Token == InkToken.End ? "end" : source.Substring(token.Start, token.Length);

        private InkSyntaxException Error(string message, int position) => new(message, position, source);


        /// <summary> Step over whitespace and comments : they carry no token , so nothing has to strip them first </summary>
        private void SkipBlank()
        {
            while (scanner < source.Length)
            {
                var c = source[scanner];

                if (char.IsWhiteSpace(c))
                {
                    scanner++;

                    continue;
                }

                // a slash is a comment only when it doubled ; on its own it is the division operator
                if (c == '/' && scanner + 1 < source.Length)
                {
                    if (source[scanner + 1] == '/')
                    {
                        scanner += 2;

                        while (scanner < source.Length && source[scanner] != '\n') scanner++;

                        continue;
                    }

                    if (source[scanner + 1] == '*')
                    {
                        scanner += 2;

                        while (scanner + 1 < source.Length && !(source[scanner] == '*' && source[scanner + 1] == '/')) scanner++;

                        scanner = Math.Min(scanner + 2, source.Length);

                        continue;
                    }
                }

                return;
            }
        }

        /// <summary> The next lexeme , whitespace and the comments are skipped here </summary>
        public InkLexeme Next()
        {
            SkipBlank();

            if (scanner >= source.Length) return new InkLexeme(InkToken.End, scanner, 0);

            var start = scanner;
            var c     = source[scanner];

            // a number starts with a digit : the sign is an operator , so "-1" is a negation of 1
            if (char.IsDigit(c)) return ReadNumber();

            if (c is '"' or '\'')
            {
                var isChar = c == '\'';
                scanner++;

                if (isChar) return ReadChar(start);

                return ReadString(start);
            }

            // a name starts with a letter or an underscore , the digits may follow
            if (char.IsLetter(c) || c == '_') return ReadIdentifier();

            scanner++;

            // the symbolic operators : the two character forms are matched first , so <= never reads as < then =
            switch (c)
            {
                case '(' : return new InkLexeme(InkToken.LeftParen,  start, 1);
                case ')' : return new InkLexeme(InkToken.RightParen, start, 1);
                case '{' : return new InkLexeme(InkToken.LeftBrace,  start, 1);
                case '}' : return new InkLexeme(InkToken.RightBrace, start, 1);
                case ',' : return new InkLexeme(InkToken.Comma,      start, 1);
                case ';' : return new InkLexeme(InkToken.Semicolon,  start, 1);
                case '+' : return new InkLexeme(InkToken.Operator,   start, 1, binary : InkBinary.Add);
                case '-' : return new InkLexeme(InkToken.Operator,   start, 1, binary : InkBinary.Subtract);
                case '*' : return new InkLexeme(InkToken.Operator,   start, 1, binary : InkBinary.Multiply);
                case '/' : return new InkLexeme(InkToken.Operator,   start, 1, binary : InkBinary.Divide);
                case '%' : return new InkLexeme(InkToken.Operator,   start, 1, binary : InkBinary.Modulo);
                case '=' :
                    if (scanner < source.Length && source[scanner] == '=')
                    {
                        scanner++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.Equal);
                    }

                    if (scanner < source.Length && source[scanner] == '>')
                    {
                        scanner++;

                        return new InkLexeme(InkToken.Lambda, start, 2);
                    }

                    return new InkLexeme(InkToken.Assign, start, 1);
                case '!' :
                    if (scanner < source.Length && source[scanner] == '=')
                    {
                        scanner++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.NotEqual);
                    }

                    return new InkLexeme(InkToken.Operator, start, 1, InkValue.Text("!"));
                case '<' :
                    if (scanner < source.Length && source[scanner] == '=')
                    {
                        scanner++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.LessEq);
                    }

                    return new InkLexeme(InkToken.Operator, start, 1, binary : InkBinary.Less);
                case '>' :
                    if (scanner < source.Length && source[scanner] == '=')
                    {
                        scanner++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.GreaterEq);
                    }

                    return new InkLexeme(InkToken.Operator, start, 1, binary : InkBinary.Greater);
                case '&' :
                    if (scanner < source.Length && source[scanner] == '&')
                    {
                        scanner++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.And);
                    }

                    throw new InkSyntaxException("'&&' expected", start, source);
                case '|' :
                    if (scanner < source.Length && source[scanner] == '|')
                    {
                        scanner++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.Or);
                    }

                    throw new InkSyntaxException("'||' expected", start, source);
                default : throw new InkSyntaxException($"unexpected character '{c}'", start, source);
            }
        }

        /// <summary> Read a number : the integer digits , an optional fraction and the f / d suffix </summary>
        private InkLexeme ReadNumber()
        {
            var start = scanner;

            while (scanner < source.Length && (uint)(source[scanner] - '0') <= 9) scanner++;

            // the dot only belongs to the number when a digit follows , so "1.f" stays a number and "1.Max" does not

            var isReal = false;

            if (scanner < source.Length && source[scanner] == '.' && scanner + 1 < source.Length && (uint)(source[scanner + 1] - '0') <= 9)
            {
                isReal = true;
                scanner++;

                while (scanner < source.Length && (uint)(source[scanner] - '0') <= 9) scanner++;
            }

            var digits = scanner - start;

            if (isReal || (scanner < source.Length && source[scanner] is 'f' or 'F' or 'd' or 'D'))
            {
                var suffix = scanner < source.Length && (source[scanner] is 'f' or 'F' or 'd' or 'D') ? source[scanner] : '\0';

                if (suffix != '\0') scanner++;

                var text = source.Substring(start, digits);

                if (suffix is 'f' or 'F')
                {
                    var single = float.Parse(text);

                    return new InkLexeme(InkToken.Number, start, scanner - start, InkValue.Float(single));
                }

                var real = double.Parse(text);

                return new InkLexeme(InkToken.Number, start, scanner - start, InkValue.Double(real));
            }

            // the digits are ASCII : accumulated in place so a literal costs no string
            var value = 0L;

            for (var i = start ; i < start + digits ; i++) value = value * 10 + (source[i] - '0');

            if (value > int.MaxValue) throw new InkSyntaxException($"the integer literal is too large : {value}", start, source);

            return new InkLexeme(InkToken.Number, start, digits, InkValue.Int((int)value));
        }

        /// <summary> Read 'x' , with the usual escapes ; the value goes into the lexeme </summary>
        private InkLexeme ReadChar(int start)
        {
            var value = source[scanner];
            scanner++;

            if (value == '\\' && scanner < source.Length)
            {
                value = source[scanner] switch { 'n' => '\n', 't' => '\t', 'r' => '\r', '0' => '\0', var other => other };

                scanner++;
            }

            if (scanner < source.Length && source[scanner] == '\'') scanner++;

            return new InkLexeme(InkToken.Char, start, scanner - start, InkValue.Char(value));
        }

        /// <summary> Read "text" : only a string literal allocates here , and only once per compile </summary>
        private InkLexeme ReadString(int start)
        {
            var builder = new System.Text.StringBuilder();

            while (scanner < source.Length && source[scanner] != '"')
            {
                if (source[scanner] == '\\' && scanner + 1 < source.Length)
                {
                    scanner++;
                    builder.Append(source[scanner] switch { 'n' => '\n', 't' => '\t', 'r' => '\r', var other => other });
                    scanner++;

                    continue;
                }

                builder.Append(source[scanner]);
                scanner++;
            }

            if (scanner < source.Length) scanner++;

            return new InkLexeme(InkToken.String, start, scanner - start, InkValue.Text(builder.ToString()));
        }

        /// <summary> Read a name : a letter or an underscore first , then letters , digits and underscores </summary>
        private InkLexeme ReadIdentifier()
        {
            var start = scanner;

            while (scanner < source.Length && (char.IsLetterOrDigit(source[scanner]) || source[scanner] == '_')) scanner++;

            return new InkLexeme(InkToken.Identifier, start, scanner - start, InkValue.Text(InkNames.Intern(source, start, scanner - start)));
        }
    }



    /// <summary> Runs the instructions : a stack of values and a switch loop </summary>
    /// <remarks>
    /// The stack is a field of this thread , not of the run : a lambda calls back into the machine , and each level
    /// takes its own array , so a nested evaluation cannot corrupt the outer one .
    /// </remarks>
    internal static class InkMachine
    {
        /// <summary> one stack per reentrancy level , grown on demand </summary>
        [ThreadStatic]
        private static InkValue[][] stacks;

        /// <summary> one frame of locals per level , so a script with <c>var</c> does not allocate </summary>
        [ThreadStatic]
        private static InkValue[][] locals;

        /// <summary> how deep the current callback chain is </summary>
        [ThreadStatic]
        private static int depth;

        /// <summary> Run a program , optionally with the argument of a lambda bound to its first slot </summary>
        public static InkValue Run(in InkProgram program, object argument) => Run(program.Code, program.Constants, program.LocalCount, program.MaxDepth, program.Source, argument);

        /// <summary> Run the instructions directly , so a one-off compile can reuse its buffers </summary>
        /// <param name="code"> the instructions , the last one is a <see cref="InkCode.Return"/> </param>
        /// <param name="constants"> the strings the <see cref="InkCode.PushConst"/> instructions point at </param>
        /// <param name="localCount"> how many slots the frame needs </param>
        /// <param name="maxDepth"> how deep the value stack can get </param>
        /// <param name="source"> the text the program came from , for the error messages </param>
        /// <param name="argument"> the parameter of a lambda body , null otherwise </param>
        public static InkValue Run(InkOp[] code, object[] constants, int localCount, int maxDepth, string source, object argument)
        {
            var level  = depth++;
            var levels = stacks ??= new InkValue[8][];
            var frames = locals ??= new InkValue[8][];

            if (level >= levels.Length) Array.Resize(ref levels, level * 2);
            if (level >= frames.Length) Array.Resize(ref frames, level * 2);

            stacks = levels;
            locals = frames;

            // the compiler already knows how deep the stack goes , and one spare slot keeps the loop free of checks
            var needed = maxDepth + 1;

            if (levels[level] is null || levels[level].Length < needed) levels[level] = new InkValue[needed];

            // the locals are reused like the stack : a script with var does not allocate after its first run
            if (frames[level] is null || frames[level].Length < localCount) frames[level] = new InkValue[localCount];

            var values = levels[level];
            var cells  = frames[level];

            if (argument is not null && localCount > 0) cells[0] = InkValue.FromHost(argument);

            var sp = 0;

            try
            {
                for (var ip = 0 ; ;)
                {
                    ref var op = ref code[ip];

                    try
                    {
                        switch (op.Code)
                        {
                            case InkCode.PushInt :
                                values[sp] = InkValue.Int(op.A);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushFloat :
                                values[sp] = InkValue.Float((float)op.Number);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushDouble :
                                values[sp] = InkValue.Double(op.Number);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushBool :
                                values[sp] = InkValue.Bool(op.A != 0);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushChar :
                                values[sp] = InkValue.Char((char)op.A);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushConst :
                                values[sp] = InkValue.Text((string)constants[op.A]);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushNull :
                                values[sp] = InkValue.Null;
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushLambda :
                                values[sp] = InkValue.Obj(((InkProgram)op.Constant).Lambda);
                                sp++;
                                ip++;
                                break;
                            case InkCode.LoadVariable :
                                // a global is read through its cell , so a getter runs once per occurrence here
                                values[sp] = op.B == 1 ? cells[op.A] : ((InkVariable)op.Constant).Read();
                                sp++;
                                ip++;
                                break;
                            case InkCode.StoreVariable :
                                sp--;

                                var stored = values[sp];
                                values[sp] = InkValue.Null;

                                if (op.B == 1)
                                    cells[op.A] = stored;
                                else
                                    ((InkVariable)op.Constant).Write(stored);

                                ip++;
                                break;
                            case InkCode.Drop :
                                if (sp > 0) values[--sp] = InkValue.Null;

                                ip++;
                                break;
                            case InkCode.Negate :
                                values[sp - 1] = InkOperatorMath.Negate(values[sp - 1]);
                                ip++;
                                break;
                            case InkCode.Not :
                                values[sp - 1] = InkOperatorMath.Not(values[sp - 1]);
                                ip++;
                                break;
                            case InkCode.Binary :
                                sp--;

                                var right = values[sp];
                                var left  = values[sp - 1];

                                // the int path is by far the most common : keep it out of the operator helper
                                values[sp - 1] = left.ValueType is TypeCode.Int32 && right.ValueType is TypeCode.Int32
                                                     ? InkOperatorMath.IntBinary((InkBinary)op.A, left.ValueInt, right.ValueInt)
                                                     : InkOperatorMath.Binary((InkBinary)op.A, left, right);

                                values[sp] = InkValue.Null;
                                ip++;
                                break;
                            case InkCode.CallFunction :
                                sp -= op.B;

                                values[sp] = ((Func<InkArgs, InkValue>)op.Constant)(new(values, sp));
                                sp++;
                                ip++;
                                break;
                            case InkCode.JumpIfFalse :
                                sp--;

                                var truthy = InkOperatorMath.IsTruthy(values[sp]);
                                values[sp] = InkValue.Null;
                                ip         = truthy ? ip + 1 : op.A;
                                break;
                            case InkCode.Jump : ip = op.A; break;
                            default : // Return
                                return sp > 0 ? values[sp - 1] : InkValue.Null;
                        }
                    }
                    catch (InkSyntaxException exception) when (exception.Position < 0)
                    {
                        throw new InkSyntaxException(exception.Message, op.Position, source);
                    }
                }
            }
            finally
            {
                // the slots hold strings and objects : clear them , the arrays outlive the run , and the next script
                // must not read a local left over by this one
                for (var i = 0 ; i < maxDepth ; i++) values[i]  = InkValue.Null;
                for (var i = 0 ; i < localCount ; i++) cells[i] = InkValue.Null;

                depth--;
            }
        }
    }


    /// <summary> The arithmetic and the comparisons , with the implicit numeric promotion of the language </summary>
    internal static class InkOperatorMath
    {
        /**************************************************  Unary  ***************************************************/

        /// <summary> Whether the value counts as true in a condition </summary>
        public static bool IsTruthy(in InkValue value) =>
            value.ValueType switch
            {
                TypeCode.Empty   => false,                  //
                TypeCode.Boolean => value.ValueBool,        //
                TypeCode.Int32   => value.ValueInt    != 0, //
                TypeCode.Char    => value.ValueChar   != 0, //
                TypeCode.Single  => value.ValueFloat  != 0, //
                TypeCode.Double  => value.ValueDouble != 0, //
                _                => true
            };

        /// <summary> <c>!x</c> </summary>
        public static InkValue Not(in InkValue value) => InkValue.Bool(!IsTruthy(value));

        /// <summary> <c>-x</c> , the three numeric kinds only </summary>
        public static InkValue Negate(in InkValue value) =>
            value.ValueType switch
            {
                TypeCode.Int32  => InkValue.Int(-value.ValueInt),       //
                TypeCode.Single => InkValue.Float(-value.ValueFloat),   //
                TypeCode.Double => InkValue.Double(-value.ValueDouble), //
                _               => throw new InkSyntaxException($"operator [-] is not defined for [{value.ValueType}]")
            };

        /*************************************************  Binary  ***************************************************/

        /// <summary> Apply a binary operator , promoting the operands the way C# would </summary>
        public static InkValue Binary(InkBinary op, in InkValue left, in InkValue right)
        {
            if (op is InkBinary.Equal or InkBinary.NotEqual) return Equality(op, left, right);

            if (left.ValueType is TypeCode.String || right.ValueType is TypeCode.String)
            {
                // only string + string : no numeric promotion reaches a string , the language keeps that strict
                if (op is InkBinary.Add && left.ValueType is TypeCode.String && right.ValueType is TypeCode.String)
                {
                    return InkValue.Text(left.ValueString + right.ValueString);
                }

                throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [String]");
            }

            if (left.ValueType is TypeCode.Boolean || right.ValueType is TypeCode.Boolean)
            {
                var x = IsTruthy(left);
                var y = IsTruthy(right);

                return op switch
                {
                    InkBinary.And => InkValue.Bool(x && y), //
                    InkBinary.Or  => InkValue.Bool(x || y), //
                    _             => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Boolean]")
                };
            }

            if (left.ValueType is TypeCode.Empty || right.ValueType is TypeCode.Empty)
            {
                throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [null]");
            }

            var rank = Math.Max(Rank(left.ValueType), Rank(right.ValueType));

            var a = left.Number;
            var b = right.Number;

            if (rank <= 1) return IntBinary(op, (int)a, (int)b);
            if (rank == 3) return FloatBinary(op, (float)a, (float)b);

            return DoubleBinary(op, a, b);
        }

        /// <summary> int op int , the shape the arithmetic takes most of the time , kept out of the promotion </summary>
        internal static InkValue IntBinary(InkBinary op, int a, int b) =>
            op switch
            {
                InkBinary.Add       => InkValue.Int(a + b),                                                             //
                InkBinary.Subtract  => InkValue.Int(a - b),                                                             //
                InkBinary.Multiply  => InkValue.Int(a * b),                                                             //
                InkBinary.Divide    => b == 0 ? throw new InkSyntaxException("division by zero") : InkValue.Int(a / b), //
                InkBinary.Modulo    => b == 0 ? throw new InkSyntaxException("division by zero") : InkValue.Int(a % b), //
                InkBinary.Less      => InkValue.Bool(a < b),                                                            //
                InkBinary.LessEq    => InkValue.Bool(a <= b),                                                           //
                InkBinary.Greater   => InkValue.Bool(a > b),                                                            //
                InkBinary.GreaterEq => InkValue.Bool(a >= b),                                                           //
                InkBinary.Equal     => InkValue.Bool(a == b),                                                           //
                InkBinary.NotEqual  => InkValue.Bool(a != b),                                                           //
                _                   => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Int32]")
            };

        private static InkValue FloatBinary(InkBinary op, float a, float b) =>
            op switch
            {
                InkBinary.Add       => InkValue.Float(a + b), //
                InkBinary.Subtract  => InkValue.Float(a - b), //
                InkBinary.Multiply  => InkValue.Float(a * b), //
                InkBinary.Divide    => InkValue.Float(a / b), //
                InkBinary.Modulo    => InkValue.Float(a % b), //
                InkBinary.Less      => InkValue.Bool(a < b),  //
                InkBinary.LessEq    => InkValue.Bool(a <= b), //
                InkBinary.Greater   => InkValue.Bool(a > b),  //
                InkBinary.GreaterEq => InkValue.Bool(a >= b), //
                _                   => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Single]")
            };

        private static InkValue DoubleBinary(InkBinary op, double a, double b) =>
            op switch
            {
                InkBinary.Add       => InkValue.Double(a + b), //
                InkBinary.Subtract  => InkValue.Double(a - b), //
                InkBinary.Multiply  => InkValue.Double(a * b), //
                InkBinary.Divide    => InkValue.Double(a / b), //
                InkBinary.Modulo    => InkValue.Double(a % b), //
                InkBinary.Less      => InkValue.Bool(a < b),   //
                InkBinary.LessEq    => InkValue.Bool(a <= b),  //
                InkBinary.Greater   => InkValue.Bool(a > b),   //
                InkBinary.GreaterEq => InkValue.Bool(a >= b),  //
                _                   => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Double]")
            };


        /// <summary> The promotion rank : char widens to int , int to float , float to double </summary>
        private static int Rank(TypeCode type) =>
            type switch
            {
                TypeCode.Char   => 0, //
                TypeCode.Int32  => 1, //
                TypeCode.Single => 3, //
                TypeCode.Double => 4, //
                _               => throw new InkSyntaxException($"operator is not defined for [{type}]")
            };

        /// <summary> <c>==</c> and <c>!=</c> , which are total : any two kinds can be compared </summary>
        private static InkValue Equality(InkBinary op, in InkValue left, in InkValue right)
        {
            var equal = left.ValueType is TypeCode.Empty || right.ValueType is TypeCode.Empty
                            ? left.ValueType is TypeCode.Empty && right.ValueType is TypeCode.Empty
                            : left.ValueType is TypeCode.String || right.ValueType is TypeCode.String
                                ? left.ToString() == right.ToString()
                                : left.ValueType is TypeCode.Boolean || right.ValueType is TypeCode.Boolean
                                    ? IsTruthy(left)                       == IsTruthy(right)
                                    : Math.Abs(left.Number - right.Number) < 1e-9;

            return InkValue.Bool(op is InkBinary.Equal ? equal : !equal);
        }

        private static string Symbol(InkBinary op) =>
            op switch
            {
                InkBinary.Add       => "+",  //
                InkBinary.Subtract  => "-",  //
                InkBinary.Multiply  => "*",  //
                InkBinary.Divide    => "/",  //
                InkBinary.Modulo    => "%",  //
                InkBinary.Less      => "<",  //
                InkBinary.LessEq    => "<=", //
                InkBinary.Greater   => ">",  //
                InkBinary.GreaterEq => ">=", //
                InkBinary.Equal     => "==", //
                InkBinary.NotEqual  => "!=", //
                InkBinary.And       => "&&", //
                _                   => "||"
            };
    }

}
//1836