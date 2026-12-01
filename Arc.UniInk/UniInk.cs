namespace Arc.UniInk
{

    /*==================================================  SUMMARY  ===================================================*/
    /* Title    :  UniInk (https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator)                       */
    /* Author   :  Arc (https://github.com/Arc-huangjingtong)                                                         */
    /* Version  :  2.0.0 (AOT expression evaluator)                                                                   */
    /* Licence  :  MIT (https://github.com/Arc-huangjingtong/UniInk-AOT-ExpressionEvaluator/blob/main/LICENSE)        */
    /* Support  :  [netstandard2.0 / 2.1] [C# 9.0+] [IL2CPP Support]                                                  */
    /* Feature  :  [Easy-use] [High performance] [zero GC!] [zero reflection runtime] [Thread-safe]                   */
    /* Engine   :  [one file] [Pratt parser] [flat instructions] [stack machine] [compile on first use]               */
    /* ============================================================================================================== */

    /*===================================================  GUIDE  ====================================================*/
    /* 1. Quickly Start :                                                                                             */
    /*    // 1.1 create a new instance                                                                                */
    /*    var ink   = new UniInk();                                                                                   */
    /*                                                                                                                */
    /*    // 1.2 use Evaluate and input an expression string                                                          */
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
    /*    // 3.1 Register a local function(param: IList<object> return: object)                                       */
    /*    object SUM(IList<object> list)                                                                              */
    /*    {                                                                                                           */
    /*       // the param and return value must be InkValue,and its will be auto released                             */
    /*       // If you are not in the above situations to generate InkValue, you will produce GC                      */
    /*       // Such as :                                                                                             */
    /*       // var temp = inkValue + inkValue                                                                        */
    /*       // and temp is not return value, you must use InkValue.Release(temp) to release it                       */
    /*       var param1 = (InkValue)list[0];                                                                          */
    /*       var param2 = (InkValue)list[1];                                                                          */
    /*       var param3 = (InkValue)list[2];                                                                          */
    /*       var sum    = InkValue.GetIntValue(param1.ValueInt + param2.ValueInt + param3.ValueInt);                  */
    /*       return sum;                                                                                              */
    /*     }                                                                                                          */
    /*     // the register function API                                                                               */
    /*     ink.RegisterFunction("SUM", new InkFunction(SUM));                                                         */
    /*     var res07 = ink.Evaluate("SUM(SUM(1,2,-3),SUM(1,2,3),1) + SUM(1,2,3)")                                     */
    /*                                                                                                                */
    /*     // 3.2 Register Variable                                                                                   */
    /*     ink.RegisterVariable("Age", InkValue.GetIntValue(25));                                                     */
    /*     ink.RegisterVariable("Ages", InkValue.GetObjectValue(new List<int>(){11,12,13,14,15}));                    */
    /*     ink.RegisterVariable("IsBoy", InkValue.GetBoolValue(true));                                                */
    /*                                                                                                                */
    /*  4. Scripts Features                                                                                           */
    /*     // 4.1 Evaluate Scripts(use Semicolon[;] to split the scripts)                                             */
    /*     // 4.2 The last expression will be the result of the script, so you can use it to return a value           */
    /*     var res08 = ink.Evaluate("var a = 1; var b = 2; a + b;").GetResult_Int();                                  */
    /*     // 4.3 Can use registered functions and variables in scripts                                               */
    /*     var res09 = ink.Evaluate("var a = 1; var b = 2; SUM(a,b,Age);").GetResult_Int();                           */
    /*     // 4.4 If statement , and it is compiled to jumps like everything else                                    */
    /*     var res10 = ink.Evaluate_IfStatement("if ( a > 1 ) { return 1 } else { return 0 }");                       */
    /*     // or simply :                                                                                             */
    /*     // res11 needs the optional UniInk.Extensions.cs : ink.EvaluateInt(...) returns int?                       */
    /*                                                                                                                */
    /*  5. Other Features                                                                                             */
    /*                                                                                                                */
    /*     // 5.1 Custom Lambda Predicate<T> Expression                                                               */
    /*     List<int> AgeSearch(IList<int> ages, Predicate<int> func)                                                  */
    /*     {                                                                                                          */
    /*         var list = new List<int>();                                                                            */
    /*                                                                                                                */
    /*         foreach (var card in ages)                                                                             */
    /*         {                                                                                                      */
    /*             if (func(card))                                                                                    */
    /*             {                                                                                                  */
    /*                list.Add(card);                                                                                 */
    /*             }                                                                                                  */
    /*         }                                                                                                      */
    /*                                                                                                                */
    /*         return list;                                                                                           */
    /*     }                                                                                                          */
    /*     var res12 = ink.Evaluate("AgeSearch(Ages,var b => GET(b, Rarity) == 2)").GetResult_Object();               */
    /*                                                                                                                */
    /*     // 5.2 Custom Getter (when you evaluate the variable, it will be auto called)                              */
    /*     ink.RegisterVariable("grower", InkValue.SetGetter(InkValue.GetIntValue(0), value => value.ValueInt++));    */
    /*                                                                                                                */
    /*     // 5.3 Custom Setter (when you assign to the variable, it will be auto called)                             */
    /*     ink.RegisterVariable("hp", InkValue.SetSetter(InkValue.GetIntValue(100), value => hp = value.ValueInt));   */
    /*                                                                                                                */
    /*  6. About The 2.0 Engine                                                                                       */
    /*     // 6.1 The source is compiled on first use and cached by string , so a rule evaluated every frame runs     */
    /*     //     instructions instead of being lexed again .                                                         */
    /*     // 6.2 The machine stack holds structs , arithmetic never touches the pool ; an InkValue is built only at  */
    /*     //     the boundary , so release what Evaluate hands back .                                                */
    /*     // 6.3 No reflection and no dynamic code : the same file runs on IL2CPP .                                  */
    /*                                                                                                                */
    /*======================================================    ======================================================*/


    using System;
    using System.Collections.Generic;


    /// <summary> The evaluator : the same public surface as 1.4 , a compiler and a stack machine inside </summary>
    public sealed class UniInk
    {
        /**************************************************  Config  **************************************************/

        private readonly Dictionary<string, int>                                                variableSlots = new(32);
        private readonly List<InkValue>                                                         variables     = new(32);
        private readonly Dictionary<string, int>                                                functionSlots = new(32);
        private readonly List<InkFunction>                                                      functions     = new(32);
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, InkProgram> programs      = new();

        /***************************************************  Ctor  ***************************************************/

        /// <summary> Constructor : an empty interpreter , register the variables and functions afterwards </summary>
        public UniInk() { }

        /*************************************************  Register  *************************************************/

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

        internal InkValue CallFunction(int index, InkValue[] buffer, int count)
        {
            var args = new List<object>(count);

            for (var i = 0 ; i < count ; i++) args.Add(buffer[i]);

            var result = functions[index].FuncDelegate(args);

            return result switch { InkValue value => value, null => null, _ => InkValue.GetObjectValue(result) };
        }

        /**************************************************  Helper  **************************************************/

        /***************************************************  APIs  ***************************************************/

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

            if (programs.Count > 256) programs.Clear();

            programs[expression] = program;

            return program;
        }


    }



    /****************************************************  Value  *****************************************************/


    /// <summary> The value of an expression : a pooled cell the caller owns and returns with <see cref="Release"/> </summary>
    public partial class InkValue
    {
        /**************************************************  Fields  **************************************************/

        /// <summary> The kind of the value </summary>
        public TypeCode ValueType = TypeCode.Empty;

        /// <summary> Integer value storage </summary>
        public int ValueInt;

        /// <summary> Float value storage </summary>
        public float ValueFloat;

        /// <summary> Double value storage </summary>
        public double ValueDouble;

        /// <summary> Boolean value storage </summary>
        public bool ValueBool;

        /// <summary> Char value storage </summary>
        public char ValueChar;

        /// <summary> String value storage </summary>
        public string ValueString;

        /// <summary> Object reference storage </summary>
        public object ValueObject;

        /// <summary> Indicates if this value is a getter </summary>
        public bool IsGetter;

        /// <summary> Getter action for this value </summary>
        public Action<InkValue> Getter;

        /// <summary> Setter action for this value </summary>
        public Action<InkValue> Setter;

        /// <summary> How many cells were given back , a diagnostic counter the tests print </summary>
        public static long ReleaseTime;

#if DEBUG
        /// <summary> The cell is back in the pool : leasing it again before a release is a bug </summary>
        private bool released;
#endif

        /***************************************************  Pool  ***************************************************/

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

            Getter      = null;
            Setter      = null;
            IsGetter    = false;
            ValueType   = TypeCode.Empty;
            ValueObject = null;
            ValueString = null;

            InkEvalContext.Current.ReturnValue(this);
        }

        internal void Reset()
        {
#if DEBUG
            released = false;
#endif
        }

        /*************************************************  Factory  **************************************************/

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

        private static InkValue Fill(InkValue value,             TypeCode type,             int    intValue    = 0,    float  floatValue  = 0, double doubleValue = 0,
                                     bool     boolValue = false, char     charValue = '\0', string stringValue = null, object objectValue = null
            )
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

        /*********************************************  Getter / Setter  **********************************************/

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
            value.Setter = setter;

            return value;
        }

        /*************************************************  Results  **************************************************/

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
    }


    /***************************************************  Function  ***************************************************/


    /// <summary> UniInk Function : Custom your own Function! </summary>
    public sealed class InkFunction
    {
        /// <summary> The function delegate that will be invoked </summary>
        public readonly Func<List<object>, object> FuncDelegate;

        /// <summary> UniInk Function : Custom your own Function! </summary>
        public InkFunction(Func<List<object>, object> func) => FuncDelegate = func;
    }


    /***************************************************  Context  ****************************************************/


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


    /**************************************************  Exception  ***************************************************/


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
        public int Position { get; }

        /// <summary> The expression that failed , null when unknown </summary>
        public string Expression { get; }

        /// <summary> Override ToString Method </summary>
        public override string ToString()
        {
            if (Expression is null || Position < 0) return Message;

            return $"{Message} at {Position} in \"{Expression}\"\n{new string(' ', Position)}^";
        }
    }


    /*************************************************  Instructions  *************************************************/


    /// <summary> The instructions , one byte each : the machine switches on it </summary>
    internal enum InkCode : byte
    {
        /// <summary> push the int in <see cref="InkOp.A"/> </summary>
        PushInt

       ,

        /// <summary> push the float in <see cref="InkOp.Number"/> </summary>
        PushFloat

       ,

        /// <summary> push the double in <see cref="InkOp.Number"/> </summary>
        PushDouble

       ,

        /// <summary> push the bool in <see cref="InkOp.A"/> ( 0 or 1 ) </summary>
        PushBool

       ,

        /// <summary> push the char in <see cref="InkOp.A"/> </summary>
        PushChar

       ,

        /// <summary> push the string or object in <see cref="InkOp">the constant pool</see> at <see cref="InkOp.A"/> </summary>
        PushConst

       ,

        /// <summary> push an empty value , the result of "null" </summary>
        PushNull

       ,

        /// <summary> push slot <see cref="InkOp.A"/> : the frame when <see cref="InkOp.B"/> is 1 , a registered variable otherwise </summary>
        LoadVariable

       ,

        /// <summary> pop into slot <see cref="InkOp.A"/> , same flag in <see cref="InkOp.B"/> </summary>
        StoreVariable

       ,

        /// <summary> call function <see cref="InkOp.A"/> with <see cref="InkOp.B"/> arguments </summary>
        CallFunction

       ,

        /// <summary> pop two , apply <see cref="InkBinary"/> <see cref="InkOp.A"/> and push the result </summary>
        Binary

       ,

        /// <summary> negate the value on the top </summary>
        Negate

       ,

        /// <summary> flip the truth of the value on the top </summary>
        Not

       ,

        /// <summary> pop the condition and jump to <see cref="InkOp.A"/> when it is false </summary>
        JumpIfFalse

       ,

        /// <summary> jump to <see cref="InkOp.A"/> </summary>
        Jump

       ,

        /// <summary> pop and forget , a statement that is not the result of the script </summary>
        Drop

       ,

        /// <summary> push the lambda whose body is the program in <see cref="InkOp.Constant"/> </summary>
        PushLambda

       ,

        /// <summary> hand the value on the top back to the caller </summary>
        Return
    }


    /// <summary> The binary operators , the byte an <see cref="InkCode.Binary"/> carries </summary>
    internal enum InkBinary : byte
    {
        /// <summary> + </summary>
        Add

       ,

        /// <summary> - </summary>
        Subtract

       ,

        /// <summary> * </summary>
        Multiply

       ,

        /// <summary> / </summary>
        Divide

       ,

        /// <summary> % </summary>
        Modulo

       ,

        /// <summary> &lt; </summary>
        Less

       ,

        /// <summary> &lt;= </summary>
        LessEq

       ,

        /// <summary> &gt; </summary>
        Greater

       ,

        /// <summary> &gt;= </summary>
        GreaterEq

       ,

        /// <summary> == </summary>
        Equal

       ,

        /// <summary> != </summary>
        NotEqual

       ,

        /// <summary> &amp;&amp; </summary>
        And

       ,

        /// <summary> || </summary>
        Or
    }


    /// <summary> One instruction : the opcode , two small operands and the payload one kind of instruction needs </summary>
    internal readonly struct InkOp
    {
        /// <summary> what to do </summary>
        public readonly InkCode Code;

        /// <summary> the first operand : a slot , a constant index , a function index , a jump target </summary>
        public readonly int A;

        /// <summary> the second operand : the frame flag of a load , the argument count of a call </summary>
        public readonly int B;

        /// <summary> The zero based character index in the expression , -1 when unknown </summary>
        public readonly int Position;

        /// <summary> the payload : a lambda body , a constant that does not fit in <see cref="Number"/> </summary>
        public readonly object Constant;

        /// <summary> the payload of the numeric pushes </summary>
        public readonly double Number;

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


    /// <summary> A compiled script : instructions , the constants and how many local slots the frame needs </summary>
    internal sealed class InkProgram
    {
        /// <summary> the instructions , executed front to back </summary>
        public readonly InkOp[] Code;

        /// <summary> the local names , in slot order , kept for the diagnostics </summary>
        public readonly string[] VariableNames;

        /// <summary> the strings and lambdas the instructions point at </summary>
        public readonly object[] Constants;

        /// <summary> the source the program was compiled from , for the error messages </summary>
        public readonly string Source;

        /// <summary> the registered variables that carry a getter : they fire once per run , before the first instruction </summary>
        public readonly int[] GetterSlots;

        /// <summary> How many slots the frame needs , the locals of the script </summary>
        public readonly int LocalCount;

        /// <summary> How deep the value stack can get </summary>
        public readonly int MaxDepth;

        public InkProgram(InkOp[] code,        int localCount, string[] variableNames, object[] constants, string source,
                          int[]   getterSlots, int maxDepth
            )
        {
            Code          = code;
            LocalCount    = localCount;
            VariableNames = variableNames;
            Constants     = constants;
            Source        = source;
            GetterSlots   = getterSlots;
            MaxDepth      = maxDepth;
        }
    }


    /****************************************************  Lexer  *****************************************************/

    internal enum InkToken : byte { End, Number, Char, String, Identifier, Operator, LeftParen, RightParen, LeftBrace, RightBrace, Comma, Semicolon, Assign, Lambda }


    internal readonly struct InkLexeme
    {
        public readonly InkToken  Token;
        public readonly InkBinary Binary;
        public readonly int       Start;
        public readonly int       Length;
        public readonly object    Value;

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
    /// <summary> Reads the source left to right , in place : no token list is built , the substrings are slices </summary>
    internal sealed class InkLexer
    {
        /// <summary> the whole script , the lexemes keep indices into it </summary>
        private readonly string source;

        /// <summary> the next character to read </summary>
        private int position;

        public InkLexer(string source) => this.source = source;

        /// <summary> Step back so the tail of a long name is read again , as 1.4 matched names by prefix </summary>
        public void Rewind(int newPosition) => position = newPosition;

        /// <summary> Step over whitespace and comments : they carry no token , so nothing has to strip them first </summary>
        private void SkipBlank()
        {
            while (position < source.Length)
            {
                var c = source[position];

                if (char.IsWhiteSpace(c))
                {
                    position++;

                    continue;
                }

                // a slash is a comment only when it doubled ; on its own it is the division operator
                if (c == '/' && position + 1 < source.Length)
                {
                    if (source[position + 1] == '/')
                    {
                        position += 2;

                        while (position < source.Length && source[position] != '\n') position++;

                        continue;
                    }

                    if (source[position + 1] == '*')
                    {
                        position += 2;

                        while (position + 1 < source.Length && !(source[position] == '*' && source[position + 1] == '/')) position++;

                        position = Math.Min(position + 2, source.Length);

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

            if (position >= source.Length) return new InkLexeme(InkToken.End, position, 0);

            var start = position;
            var c     = source[position];

            // a number starts with a digit : the sign is an operator , so "-1" is a negation of 1
            if (char.IsDigit(c)) return ReadNumber();

            if (c is '"' or '\'')
            {
                var isChar = c == '\'';
                position++;

                if (isChar) return ReadChar(start);

                return ReadString(start);
            }

            // a name starts with a letter or an underscore , the digits may follow
            if (char.IsLetter(c) || c == '_') return ReadIdentifier();

            position++;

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
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.Equal);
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

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.NotEqual);
                    }

                    return new InkLexeme(InkToken.Operator, start, 1, binary : InkBinary.Add, value : "!");
                case '<' :
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.LessEq);
                    }

                    return new InkLexeme(InkToken.Operator, start, 1, binary : InkBinary.Less);
                case '>' :
                    if (position < source.Length && source[position] == '=')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.GreaterEq);
                    }

                    return new InkLexeme(InkToken.Operator, start, 1, binary : InkBinary.Greater);
                case '&' :
                    if (position < source.Length && source[position] == '&')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.And);
                    }

                    throw new InkSyntaxException("'&&' expected", start, source);
                case '|' :
                    if (position < source.Length && source[position] == '|')
                    {
                        position++;

                        return new InkLexeme(InkToken.Operator, start, 2, binary : InkBinary.Or);
                    }

                    throw new InkSyntaxException("'||' expected", start, source);
                default : throw new InkSyntaxException($"unexpected character '{c}'", start, source);
            }
        }

        /// <summary> Read a number : the integer digits , an optional fraction and the f / d suffix 1.4 accepted </summary>
        private InkLexeme ReadNumber()
        {
            var start = position;

            while (position < source.Length && (uint)(source[position] - '0') <= 9) position++;

            // the dot only belongs to the number when a digit follows , so "1.f" stays a number and "1.Max" does not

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

        /// <summary> Read 'x' , with the escapes 1.4 understood ; the value goes into the lexeme </summary>
        private InkLexeme ReadChar(int start)
        {
            var value = source[position];
            position++;

            if (value == '\\' && position < source.Length)
            {
                value = source[position] switch { 'n' => '\n', 't' => '\t', 'r' => '\r', '0' => '\0', var other => other };

                position++;
            }

            if (position < source.Length && source[position] == '\'') position++;

            return new InkLexeme(InkToken.Char, start, position - start, value);
        }

        /// <summary> Read "text" : only a string literal allocates here , and only once per compile </summary>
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

        /// <summary> Read a name : a letter or an underscore first , then letters , digits and underscores </summary>
        private InkLexeme ReadIdentifier()
        {
            var start = position;

            while (position < source.Length && (char.IsLetterOrDigit(source[position]) || source[position] == '_')) position++;

            return new InkLexeme(InkToken.Identifier, start, position - start, source.Substring(start, position - start));
        }
    }


    /***************************************************  Compiler  ***************************************************/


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

        private readonly UniInk       ink;
        private readonly string       source;
        private          List<InkOp>  code = new(64);
        private          int          depth;
        private          List<string> names     = new(8);
        private readonly List<object> constants = new(4);
        private          List<int>    getters   = new(2);

        private InkLexer lexer;

        /// <summary> the one token the parser looks at twice , kept instead of rewinding the lexer </summary>
        private InkLexeme peeked;

        /// <summary> whether <see cref="peeked"/> holds a token </summary>
        private bool hasPeek;

        private bool leftValue = true; // the previous statement left a value on the stack

        public InkCompiler(UniInk ink, string source)
        {
            this.ink    = ink;
            this.source = source;
        }

        /// <summary> Read the whole source once and hand back the program </summary>
        public InkProgram Compile()
        {
            lexer = new InkLexer(source);

            ParseStatements();

            if (Peek().Token != InkToken.End) throw Error($"unexpected token [{Slice(Peek())}]", Peek().Start);

            Emit(new InkOp(InkCode.Return));

            return new InkProgram(code.ToArray(), names.Count, names.ToArray(), constants.ToArray(), source, getters.ToArray(), MaxDepth);
        }

        /// <summary> A script is a list of statements split by the semicolon , the last one is the result </summary>
        private void ParseStatements()
        {
            while (true)
            {
                var token = Peek();

                if (token.Token == InkToken.End) return;
                if (token.Token == InkToken.RightBrace) return;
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

            if (TryLocal((string)name.Value, out _)) throw Error($"the variable [{(string)name.Value}] is already declared", name.Start);

            Consume();
            ParseExpression(0);

            var slot = DeclareLocal((string)name.Value);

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

            Emit(new InkOp(InkCode.JumpIfFalse, 0));

            ParseBlock();

            var jumpToEnd = code.Count;

            Emit(new InkOp(InkCode.Jump, 0));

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

                if (token.Value is "!") throw Error("'!' is only a prefix operator", token.Start);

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

                    if (token.Value is float single)
                        Emit(new InkOp(InkCode.PushFloat, number : single));
                    else if (token.Value is double number)
                        Emit(new InkOp(InkCode.PushDouble, number : number));
                    else
                        Emit(new InkOp(InkCode.PushInt, (int)token.Value));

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

                if (ink.TryGetVariable(name, out var target))
                    Emit(new InkOp(InkCode.StoreVariable, target, 0, position : position));
                else
                    Emit(new InkOp(InkCode.StoreVariable, names.IndexOf(name), 1, position : position));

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
                getters.Add(slot); // every occurrence counts , the demo queues one move per letter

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
            var savedGetters  = getters;
            var savedLeft     = leftValue;
            var savedDepth    = depth;
            var savedMaxDepth = MaxDepth;

            code      = new List<InkOp>(16);
            names     = new List<string>(1) { (string)name.Value };
            getters   = new List<int>(2);
            leftValue = false;
            depth     = 0;
            MaxDepth  = 0;

            ParseExpression(0);
            Emit(new InkOp(InkCode.Return));

            var body = new InkProgram(code.ToArray(), names.Count, names.ToArray(), constants.ToArray(), source, getters.ToArray(), MaxDepth);

            code      = savedCode;
            names     = savedNames;
            getters   = savedGetters;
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
        private static (int Priority, InkBinary Binary) InfixOf(InkBinary op) => op switch { InkBinary.Or => (P_OR, op), InkBinary.And => (P_AND, op), InkBinary.Equal => (P_EQ, op), InkBinary.NotEqual => (P_EQ, op), InkBinary.Less => (P_REL, op), InkBinary.LessEq => (P_REL, op), InkBinary.Greater => (P_REL, op), InkBinary.GreaterEq => (P_REL, op), InkBinary.Add => (P_ADD, op), InkBinary.Subtract => (P_ADD, op), _ => (P_MUL, op) };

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
                    InkCode.LoadVariable => 1
              , InkCode.StoreVariable or InkCode.Drop or InkCode.JumpIfFalse => -1, InkCode.Binary => -1, _ => 0
            };

            if (depth > MaxDepth) MaxDepth = depth;
        }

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

        private static bool IsKeyword(in InkLexeme token, string keyword) => token.Token == InkToken.Identifier && (string)token.Value == keyword;

        private string Slice(in InkLexeme token) => token.Token == InkToken.End ? "end" : source.Substring(token.Start, token.Length);

        private InkSyntaxException Error(string message, int position) => new(message, position, source);
    }


    /*****************************************************  Slot  *****************************************************/


    /// <summary>
    /// One value on the machine stack . It is a struct : pushing , reading and the arithmetic never touch the pool ,
    /// the pooled <see cref="InkValue"/> is only built at the boundary of an evaluation .
    /// </summary>
    internal struct InkSlot
    {
        /// <summary> What the slot holds , the same tags as <see cref="InkValue.ValueType"/> </summary>
        public TypeCode Kind;

        /// <summary> int , char , bool , or the bits of a float / double , so one field carries every scalar </summary>
        public long Bits;

        /// <summary> string or object , the kinds that do not fit in <see cref="Bits"/> , null for the scalars </summary>
        public object Ref;

        public static readonly InkSlot Empty = default;

        public static InkSlot Int(int value) => new() { Kind = TypeCode.Int32, Bits = value };

        public static InkSlot Single(float value) => new() { Kind = TypeCode.Single, Bits = BitConverter.DoubleToInt64Bits(value) };

        public static InkSlot Double(double value) => new() { Kind = TypeCode.Double, Bits = BitConverter.DoubleToInt64Bits(value) };

        public static InkSlot Bool(bool value) => new() { Kind = TypeCode.Boolean, Bits = value ? 1 : 0 };

        public static InkSlot Char(char value) => new() { Kind = TypeCode.Char, Bits = value };

        public static InkSlot Text(string value) => new() { Kind = TypeCode.String, Ref = value };

        public static InkSlot Obj(object value) => new() { Kind = TypeCode.Object, Ref = value };

        /// <summary> The float the slot holds , exact because a single survives the double round trip </summary>
        public float SingleValue => (float)BitConverter.Int64BitsToDouble(Bits);

        /// <summary> The slot as a number , the numeric kinds only </summary>
        public double Number => Kind switch { TypeCode.Int32 => (int)Bits, TypeCode.Char => (char)Bits, TypeCode.Single => BitConverter.Int64BitsToDouble(Bits), TypeCode.Double => BitConverter.Int64BitsToDouble(Bits), _ => throw new InkSyntaxException($"operator is not defined for [{Kind}]") };

        /// <summary> Read a cell without taking a pooled copy </summary>
        public static InkSlot From(InkValue value)
        {
            if (value is null) return Empty;

            return new InkSlot
            {
                Kind = value.ValueType
              , Bits = value.ValueType switch { TypeCode.Int32 => value.ValueInt, TypeCode.Char => value.ValueChar, TypeCode.Boolean => value.ValueBool ? 1 : 0, TypeCode.Single => BitConverter.DoubleToInt64Bits(value.ValueFloat), TypeCode.Double => BitConverter.DoubleToInt64Bits(value.ValueDouble), _ => 0 }
              , Ref  = value.ValueType is TypeCode.String ? value.ValueString : value.ValueObject
            };
        }

        /// <summary> The argument of a lambda , bound to its first slot </summary>
        public static InkSlot From(object argument) => argument switch { InkValue value => From(value), int number => Int(number), bool flag => Bool(flag), double real => Double(real), float single => Single(single), char letter => Char(letter), string text => Text(text), null => Empty, _ => Obj(argument) };

        /// <summary> Build the pooled value the caller receives </summary>
        public InkValue ToValue()
        {
            if (Kind is TypeCode.Empty) return null;

            var value = InkValue.Get();

            Store(value);

            return value;
        }

        /// <summary>
        /// Copy the slot into a cell , so a registered variable keeps its identity : the table hands out the same
        /// cell every time , a setter and a getter hang off it .
        /// </summary>
        public void Store(InkValue target)
        {
            target.ValueType   = Kind;
            target.ValueInt    = Kind is TypeCode.Int32 ? (int)Bits : 0;
            target.ValueChar   = Kind is TypeCode.Char ? (char)Bits : '\0';
            target.ValueBool   = Kind is TypeCode.Boolean && Bits != 0;
            target.ValueFloat  = Kind is TypeCode.Single ? SingleValue : 0;
            target.ValueDouble = Kind is TypeCode.Double ? BitConverter.Int64BitsToDouble(Bits) : 0;
            target.ValueString = Kind is TypeCode.String ? Ref as string : null;
            target.ValueObject = Kind is TypeCode.String ? null : Ref;
        }
    }


    /***************************************************  Machine  ****************************************************/


    /// <summary> Runs the instructions : a stack of slots and a switch loop </summary>
    /// <remarks>
    /// The stack is a field of this thread , not of the run : a lambda calls back into the machine , and each level
    /// takes its own array , so a nested evaluation cannot corrupt the outer one .
    /// </remarks>
    internal static class InkMachine
    {
        /// <summary> one stack per reentrancy level , grown on demand </summary>
        [ThreadStatic]
        private static InkSlot[][] stacks;

        /// <summary> one argument buffer per level , so a call does not allocate </summary>
        [ThreadStatic]
        private static InkValue[][] arguments;

        /// <summary> how deep the current callback chain is </summary>
        [ThreadStatic]
        private static int depth;

        /// <summary> A predicate the host can call per item : the body reruns against the bound parameter </summary>
        private static Predicate<object> CreateLambda(UniInk ink, InkProgram body) =>
            argument =>
            {
                var value  = Run(ink, body, argument);
                var result = InkOperatorMath.IsTruthy(InkSlot.From(value));

                InkValue.Release(value);

                return result;
            };

        public static InkValue Run(UniInk ink, in InkProgram program) => Run(ink, program, null);

        /// <summary> Run a program , optionally with the argument of a lambda bound to its first slot </summary>
        public static InkValue Run(UniInk ink, in InkProgram program, object argument)
        {
            // a script without locals does not allocate : the two arrays below would be empty
            var cells    = program.LocalCount == 0 ? Array.Empty<InkSlot>() : new InkSlot[program.LocalCount];
            var assigned = program.LocalCount == 0 ? Array.Empty<bool>() : new bool[program.LocalCount];

            if (argument is not null && cells.Length > 0)
            {
                cells[0]    = InkSlot.From(argument);
                assigned[0] = true;
            }

            // a getter mirrors a read : it fires once per occurrence of the name , before the first instruction ,
            // which keeps the side effects of a cached program identical to the first run
            foreach (var slot in program.GetterSlots) ink.FireGetter(slot);

            var level  = depth++;
            var levels = stacks ??= new InkSlot[8][];

            if (level >= levels.Length) Array.Resize(ref levels, level * 2);

            stacks = levels;

            // the compiler already knows how deep the stack goes , and one spare slot keeps the loop free of checks
            var needed = program.MaxDepth + 1;

            if (levels[level] is null || levels[level].Length < needed) levels[level] = new InkSlot[needed];

            var values = levels[level];

            var sp = 0;

            try
            {
                for (var ip = 0 ; ;)
                {
                    ref var op = ref program.Code[ip];

                    try
                    {
                        switch (op.Code)
                        {
                            case InkCode.PushInt :
                                values[sp] = InkSlot.Int(op.A);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushFloat :
                                values[sp] = InkSlot.Single((float)op.Number);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushDouble :
                                values[sp] = InkSlot.Double(op.Number);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushBool :
                                values[sp] = InkSlot.Bool(op.A != 0);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushChar :
                                values[sp] = InkSlot.Char((char)op.A);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushConst :
                                values[sp] = program.Constants[op.A] is string text
                                                 ? InkSlot.Text(text)
                                                 : InkSlot.Obj(program.Constants[op.A]);
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushNull :
                                values[sp] = InkSlot.Empty;
                                sp++;
                                ip++;
                                break;
                            case InkCode.PushLambda :
                                values[sp] = InkSlot.Obj(CreateLambda(ink, (InkProgram)op.Constant));
                                sp++;
                                ip++;
                                break;
                            case InkCode.LoadVariable :
                                values[sp] = op.B == 1 ? cells[op.A] : InkSlot.From(ink.VariableAt(op.A));
                                sp++;
                                ip++;
                                break;
                            case InkCode.StoreVariable :
                                sp--;

                                var stored = values[sp];
                                values[sp] = InkSlot.Empty;

                                if (op.B == 1)
                                {
                                    cells[op.A]    = stored;
                                    assigned[op.A] = true;
                                }
                                else
                                {
                                    var cell = ink.VariableAt(op.A);

                                    stored.Store(cell);
                                    ink.NotifySetter(cell);
                                }

                                ip++;
                                break;
                            case InkCode.Drop :
                                if (sp > 0) values[--sp] = InkSlot.Empty;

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
                                values[sp - 1] = left.Kind is TypeCode.Int32 && right.Kind is TypeCode.Int32
                                                     ? IntBinary((InkBinary)op.A, (int)left.Bits, (int)right.Bits)
                                                     : InkOperatorMath.Binary((InkBinary)op.A, left, right);

                                values[sp] = InkSlot.Empty;
                                ip++;
                                break;
                            case InkCode.CallFunction :
                                sp -= op.B;

                                var callStart = sp;

                                values[callStart] = Call(ink, op.A, op.B, values, callStart, level);
                                sp                = callStart + 1;
                                ip++;
                                break;
                            case InkCode.JumpIfFalse :
                                sp--;

                                var truthy = InkOperatorMath.IsTruthy(values[sp]);
                                values[sp] = InkSlot.Empty;
                                ip         = truthy ? ip + 1 : op.A;
                                break;
                            case InkCode.Jump : ip = op.A; break;
                            default : // Return
                                return (sp > 0 ? values[sp - 1] : InkSlot.Empty).ToValue();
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
                // the slots hold strings and objects : clear them , the array outlives the run
                for (var i = 0 ; i < program.MaxDepth ; i++) values[i] = InkSlot.Empty;

                depth--;
            }
        }

        /// <summary> int op int , the shape the arithmetic benchmarks take </summary>
        private static InkSlot IntBinary(InkBinary op, int a, int b) => op switch { InkBinary.Add => InkSlot.Int(a + b), InkBinary.Subtract => InkSlot.Int(a - b), InkBinary.Multiply => InkSlot.Int(a * b), InkBinary.Divide => b == 0 ? throw new InkSyntaxException("division by zero") : InkSlot.Int(a / b), InkBinary.Modulo => b == 0 ? throw new InkSyntaxException("division by zero") : InkSlot.Int(a % b), InkBinary.Less => InkSlot.Bool(a < b), InkBinary.LessEq => InkSlot.Bool(a <= b), InkBinary.Greater => InkSlot.Bool(a > b), InkBinary.GreaterEq => InkSlot.Bool(a >= b), InkBinary.Equal => InkSlot.Bool(a == b), InkBinary.NotEqual => InkSlot.Bool(a != b), _ => throw new InkSyntaxException("the operator does not apply to int") };

        /// <summary> Hand the arguments to the host as pooled cells , then take the result back as a slot </summary>
        /// <remarks> The pooled argument a function answers with is released exactly once , like 1.4 did </remarks>
        /// <param name="ink"> the interpreter that owns the table </param>
        /// <param name="index"> the slot of the function </param>
        /// <param name="count"> how many arguments to hand over </param>
        /// <param name="values"> the stack the arguments sit on </param>
        /// <param name="start"> where the first argument is </param>
        /// <param name="level"> the reentrancy level , which picks the buffer </param>
        private static InkSlot Call(UniInk ink, int index, int count, InkSlot[] values, int start, int level)
        {
            var buffers = arguments ??= new InkValue[8][];

            if (level >= buffers.Length) Array.Resize(ref buffers, level * 2);

            arguments = buffers;

            var buffer = buffers[level] ??= new InkValue[8];

            if (count > buffer.Length)
            {
                buffer         = new InkValue[count];
                buffers[level] = buffer;
            }

            for (var i = 0 ; i < count ; i++) buffer[i] = values[start + i].ToValue();

            var raw    = ink.CallFunction(index, buffer, count) as InkValue;
            var result = InkSlot.From(raw);

            for (var i = 0 ; i < count ; i++)
            {
                if (!ReferenceEquals(buffer[i], raw)) InkValue.Release(buffer[i]);

                buffer[i] = null;
            }

            if (raw is not null) InkValue.Release(raw);

            return result;
        }
    }


    /**************************************************  Operators  ***************************************************/


    /// <summary> The arithmetic and the comparisons , with the implicit numeric promotion of the language </summary>
    internal static class InkOperatorMath
    {
        public static bool IsTruthy(in InkSlot value) => value.Kind switch { TypeCode.Empty => false, TypeCode.Boolean => value.Bits != 0, TypeCode.Int32 => value.Bits != 0, TypeCode.Char => value.Bits != 0, TypeCode.Single => value.SingleValue != 0, TypeCode.Double => BitConverter.Int64BitsToDouble(value.Bits) != 0, _ => true };

        public static InkSlot Not(in InkSlot value) => InkSlot.Bool(!IsTruthy(value));

        public static InkSlot Negate(in InkSlot value) => value.Kind switch { TypeCode.Int32 => InkSlot.Int(-(int)value.Bits), TypeCode.Single => InkSlot.Single(-value.SingleValue), TypeCode.Double => InkSlot.Double(-BitConverter.Int64BitsToDouble(value.Bits)), _ => throw new InkSyntaxException($"operator [-] is not defined for [{value.Kind}]") };

        public static InkSlot Binary(InkBinary op, in InkSlot left, in InkSlot right)
        {
            if (op is InkBinary.Equal or InkBinary.NotEqual) return Equality(op, left, right);

            if (left.Kind is TypeCode.String || right.Kind is TypeCode.String)
            {
                // only string + string : no numeric promotion reaches a string , the language keeps that strict
                if (op is InkBinary.Add && left.Kind is TypeCode.String && right.Kind is TypeCode.String)
                {
                    return InkSlot.Text(left.Ref as string + (right.Ref as string));
                }

                throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [String]");
            }

            if (left.Kind is TypeCode.Boolean || right.Kind is TypeCode.Boolean)
            {
                var x = IsTruthy(left);
                var y = IsTruthy(right);

                return op switch { InkBinary.And => InkSlot.Bool(x && y), InkBinary.Or => InkSlot.Bool(x || y), _ => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Boolean]") };
            }

            if (left.Kind is TypeCode.Empty || right.Kind is TypeCode.Empty)
            {
                throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [null]");
            }

            var rank = Math.Max(Rank(left.Kind), Rank(right.Kind));

            var a = left.Number;
            var b = right.Number;

            if (rank <= 1) return Integer(op, (int)a, (int)b);
            if (rank == 3) return Single(op, (float)a, (float)b);

            return Real(op, a, b);
        }

        private static int Rank(TypeCode type) => type switch { TypeCode.Char => 0, TypeCode.Int32 => 1, TypeCode.Single => 3, TypeCode.Double => 4, _ => throw new InkSyntaxException($"operator is not defined for [{type}]") };

        private static InkSlot Integer(InkBinary op, int a, int b) => op switch { InkBinary.Add => InkSlot.Int(a + b), InkBinary.Subtract => InkSlot.Int(a - b), InkBinary.Multiply => InkSlot.Int(a * b), InkBinary.Divide => b == 0 ? throw new InkSyntaxException("division by zero") : InkSlot.Int(a / b), InkBinary.Modulo => b == 0 ? throw new InkSyntaxException("division by zero") : InkSlot.Int(a % b), InkBinary.Less => InkSlot.Bool(a < b), InkBinary.LessEq => InkSlot.Bool(a <= b), InkBinary.Greater => InkSlot.Bool(a > b), InkBinary.GreaterEq => InkSlot.Bool(a >= b), _ => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Int32]") };

        private static InkSlot Single(InkBinary op, float a, float b) => op switch { InkBinary.Add => InkSlot.Single(a + b), InkBinary.Subtract => InkSlot.Single(a - b), InkBinary.Multiply => InkSlot.Single(a * b), InkBinary.Divide => InkSlot.Single(a / b), InkBinary.Modulo => InkSlot.Single(a % b), InkBinary.Less => InkSlot.Bool(a < b), InkBinary.LessEq => InkSlot.Bool(a <= b), InkBinary.Greater => InkSlot.Bool(a > b), InkBinary.GreaterEq => InkSlot.Bool(a >= b), _ => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Single]") };

        private static InkSlot Real(InkBinary op, double a, double b) => op switch { InkBinary.Add => InkSlot.Double(a + b), InkBinary.Subtract => InkSlot.Double(a - b), InkBinary.Multiply => InkSlot.Double(a * b), InkBinary.Divide => InkSlot.Double(a / b), InkBinary.Modulo => InkSlot.Double(a % b), InkBinary.Less => InkSlot.Bool(a < b), InkBinary.LessEq => InkSlot.Bool(a <= b), InkBinary.Greater => InkSlot.Bool(a > b), InkBinary.GreaterEq => InkSlot.Bool(a >= b), _ => throw new InkSyntaxException($"operator [{Symbol(op)}] is not defined for [Double]") };

        private static InkSlot Equality(InkBinary op, in InkSlot left, in InkSlot right)
        {
            var equal = left.Kind is TypeCode.Empty || right.Kind is TypeCode.Empty
                            ? left.Kind is TypeCode.Empty && right.Kind is TypeCode.Empty
                            : left.Kind is TypeCode.String || right.Kind is TypeCode.String
                                ? Text(left) == Text(right)
                                : left.Kind is TypeCode.Boolean || right.Kind is TypeCode.Boolean
                                    ? IsTruthy(left)                       == IsTruthy(right)
                                    : Math.Abs(left.Number - right.Number) < 1e-9;

            return InkSlot.Bool(op is InkBinary.Equal ? equal : !equal);
        }

        private static string Text(in InkSlot value) => value.Kind switch { TypeCode.String => value.Ref as string, TypeCode.Int32 => ((int)value.Bits).ToString(), TypeCode.Single => value.SingleValue.ToString("0.###"), TypeCode.Double => BitConverter.Int64BitsToDouble(value.Bits).ToString("0.###"), TypeCode.Char => ((char)value.Bits).ToString(), TypeCode.Boolean => value.Bits != 0 ? "True" : "False", _ => string.Empty };

        private static string Symbol(InkBinary op) => op switch { InkBinary.Add => "+", InkBinary.Subtract => "-", InkBinary.Multiply => "*", InkBinary.Divide => "/", InkBinary.Modulo => "%", InkBinary.Less => "<", InkBinary.LessEq => "<=", InkBinary.Greater => ">", InkBinary.GreaterEq => ">=", InkBinary.Equal => "==", InkBinary.NotEqual => "!=", InkBinary.And => "&&", _ => "||" };
    }

}
