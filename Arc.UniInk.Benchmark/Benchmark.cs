namespace Arc.UniInk.Benchmark
{

    using BenchmarkDotNet.Attributes;
    using BenchmarkDotNet.Configs;
    using BenchmarkDotNet.Exporters;
    using BenchmarkDotNet.Jobs;
    using BenchmarkDotNet.Running;
    using BenchmarkDotNet.Toolchains.InProcess.Emit;
    using CodingSeb.ExpressionEvaluator;
    using ParsecSharp.Examples;
    using Sprache.Calc;
    using Legacy = Arc.UniInk.Legacy;
    using System;


    //| Method                               | Mean           | Error        | StdDev       | Ratio  | RatioSD | Gen0     | Gen1    | Allocated | Alloc Ratio |
    //|------------------------------------- |---------------:|-------------:|-------------:|-------:|--------:|---------:|--------:|----------:|------------:|
    //| TEST_Arithmetic__UniInk_Evaluate     |    11,376.0 ns |    218.37 ns |    268.18 ns |   1.00 |    0.00 |        - |       - |         - |          NA |
    //| TEST_Arithmetic__UniInk_Run          |     1,967.5 ns |     17.87 ns |     14.92 ns |   0.17 |    0.00 |        - |       - |         - |          NA |
    //| TEST_Arithmetic__ExpressionEvaluator |   720,697.5 ns | 14,402.36 ns | 27,051.13 ns |  64.13 |    3.29 | 259.7656 |  3.9063 | 2175125 B |          NA |
    //| TEST_Arithmetic__Sprache             | 1,141,776.8 ns | 22,481.20 ns | 30,011.75 ns | 100.69 |    3.96 | 527.3438 | 93.7500 | 4423525 B |          NA |
    //| TEST_Arithmetic__ParsecSharp         |   325,260.9 ns |  1,223.91 ns |  1,022.02 ns |  28.67 |    0.74 | 201.6602 |  0.9766 | 1686898 B |          NA |
    //| TEST_IfStatement__UniInk_Evaluate    |    10,097.1 ns |     35.15 ns |     27.44 ns |   0.89 |    0.02 |        - |       - |         - |          NA |
    //| TEST_IfStatement__UniInk_Run         |       248.2 ns |      3.16 ns |      2.80 ns |   0.02 |    0.00 |        - |       - |         - |          NA |
    //| TEST_Arithmetic__UniInk_1_4          |    96,634.8 ns |  1,511.84 ns |  1,340.21 ns |   8.50 |    0.18 |        - |       - |         - |          NA |
    //| TEST_Arithmetic__UniInk_1_4_Compiled |    90,039.1 ns |  1,582.28 ns |  1,883.59 ns |   7.92 |    0.29 |        - |       - |         - |          NA |
    //| TEST_IfStatement__UniInk_1_4         |   101,382.6 ns |  1,449.29 ns |  1,284.75 ns |   8.92 |    0.28 |        - |       - |         - |          NA |


    [MemoryDiagnoser]
    public class UniInkBenchmark
    {
        private static readonly UniInk Ink = new();

        private static int EvaluateInt(string expression)
        {
            var value = Ink.Evaluate(expression);

            return value.ValueInt;
        }


        private const string TEST_INPUT_ARITHMETIC_INT_01 = "12345678+87654321-1*2*3*4*5*6*7*8*9+9*8*7*6*5*4*3*2*1+1*2*3*4*5*6*7*8*9-87654321-12345678";

        private const string TEST_INPUT_ARITHMETIC_INT_02 =
            "1+2+3+4+5+6+7+8+9+10+11+12+13+14+15+16+17+18+19+20+21+22+23+24+25+26+27+28+29+30+31+32+33+"
          + "34+35+36+37+38+39+40+41+42+43+44+45+46+47+48+49+50+51+52+53+54+55+56+57+58+59+60+61+62+63+"
          + "64+65+66+67+68+69+70+71+72+73+74+75+76+77+78+79+80+81+82+83+84+85+86+87+88+89+90+91+92+93+"
          + "94+95+96+97+98+99+100";

        private const string TEST_INPUT_ARITHMETIC_INT_03 = "1*2*3*4*5*6*7*8*9*10*11*12/12/11/10/9/8/7/6/5/4/3/2/1";

        private const string TEST_INPUT_ARITHMETIC_INT_04 =
            "0-1-2-3-4-5-6-7-8-9-10-11-12-13-14-15-16-17-18-19-20-21-22-23-24-25-26-27-28-29-30-31-32-33-"
          + "34-35-36-37-38-39-40-41-42-43-44-45-46-47-48-49-50-51-52-53-54-55-56-57-58-59-60-61-62-63-64-"
          + "65-66-67-68-69-70-71-72-73-74-75-76-77-78-79-80-81-82-83-84-85-86-87-88-89-90-91-92-93-94-95-"
          + "96-97-98-99-100";

        /// <summary> The four arithmetic inputs , each wrapped in its own if statement :
        /// the same arithmetic work as TEST_Arithmetic__UniInk , plus one if statement per expression </summary>
        private static readonly string TEST_INPUT_IF_STATEMENT = string.Concat(
                                                                               "if ( 1 < 2 ) { return ", TEST_INPUT_ARITHMETIC_INT_01, " };",
                                                                               "if ( 1 < 2 ) { return ", TEST_INPUT_ARITHMETIC_INT_02, " };",
                                                                               "if ( 1 < 2 ) { return ", TEST_INPUT_ARITHMETIC_INT_03, " };",
                                                                               "if ( 1 < 2 ) { return ", TEST_INPUT_ARITHMETIC_INT_04, " }");



        /// <summary> Compile and run per call , the shape every other row is measured in </summary>
        [Benchmark(Baseline = true)]
        public void TEST_Arithmetic__UniInk_Evaluate()
        {
            var result1 = EvaluateInt(TEST_INPUT_ARITHMETIC_INT_01);
            var result2 = EvaluateInt(TEST_INPUT_ARITHMETIC_INT_02);
            var result3 = EvaluateInt(TEST_INPUT_ARITHMETIC_INT_03);
            var result4 = EvaluateInt(TEST_INPUT_ARITHMETIC_INT_04);

#if DEBUG
            Console.WriteLine(result1 + "|" + result2 + "|" + result3 + "|" + result4);
#endif
        }

        /// <summary> The program was compiled once before the run , so this is the execution alone </summary>
        [Benchmark]
        public void TEST_Arithmetic__UniInk_Run()
        {
            var result1 = programTestInputArithmeticInt01.Run().GetResult_Int();
            var result2 = programTestInputArithmeticInt02.Run().GetResult_Int();
            var result3 = programTestInputArithmeticInt03.Run().GetResult_Int();
            var result4 = programTestInputArithmeticInt04.Run().GetResult_Int();

#if DEBUG
            Console.WriteLine(result1 + "|" + result2 + "|" + result3 + "|" + result4);
#endif
        }


        private static readonly ExpressionEvaluator expressionEvaluator = new ExpressionEvaluator();

        [Benchmark]
        public void TEST_Arithmetic__ExpressionEvaluator()
        {
            var result1 = expressionEvaluator.Evaluate<int>(TEST_INPUT_ARITHMETIC_INT_01);
            var result2 = expressionEvaluator.Evaluate<int>(TEST_INPUT_ARITHMETIC_INT_02);
            var result3 = expressionEvaluator.Evaluate<int>(TEST_INPUT_ARITHMETIC_INT_03);
            var result4 = expressionEvaluator.Evaluate<int>(TEST_INPUT_ARITHMETIC_INT_04);

#if DEBUG
            Console.WriteLine(result1 + "|" + result2 + "|" + result3 + "|" + result4);
#endif
        }

        private static SimpleCalculator Calculator { get; } = new SimpleCalculator();

        [Benchmark]
        public void TEST_Arithmetic__Sprache()
        {
            var result1 = Calculator.ParseExpression(TEST_INPUT_ARITHMETIC_INT_01).Compile().Invoke();
            var result2 = Calculator.ParseExpression(TEST_INPUT_ARITHMETIC_INT_02).Compile().Invoke();
            var result3 = Calculator.ParseExpression(TEST_INPUT_ARITHMETIC_INT_03).Compile().Invoke();
            var result4 = Calculator.ParseExpression(TEST_INPUT_ARITHMETIC_INT_04).Compile().Invoke();
#if DEBUG
            Console.WriteLine(result1 + "|" + result2 + "|" + result3 + "|" + result4);
#endif
        }

        [Benchmark]
        public void TEST_Arithmetic__ParsecSharp()
        {
            var result1 = Integer.Parser.Parse(TEST_INPUT_ARITHMETIC_INT_01).Value.Value;
            var result2 = Integer.Parser.Parse(TEST_INPUT_ARITHMETIC_INT_02).Value.Value;
            var result3 = Integer.Parser.Parse(TEST_INPUT_ARITHMETIC_INT_03).Value.Value;
            var result4 = Integer.Parser.Parse(TEST_INPUT_ARITHMETIC_INT_04).Value.Value;

#if DEBUG
            Console.WriteLine(result1 + "|" + result2 + "|" + result3 + "|" + result4);
#endif
        }



        /// <summary> The same four expressions , each wrapped in its own `if` , compiled and run </summary>
        [Benchmark]
        public void TEST_IfStatement__UniInk_Evaluate()
        {
            _ = Ink.Evaluate(TEST_INPUT_IF_STATEMENT).ValueInt;
        }

        /// <summary> The same script , compiled once before the run </summary>
        [Benchmark]
        public void TEST_IfStatement__UniInk_Run()
        {
            _ = programTestInputIfStatement.Run().ValueInt;
        }


        private static readonly InkProgram programTestInputArithmeticInt01 = Ink.Compile(TEST_INPUT_ARITHMETIC_INT_01);
        private static readonly InkProgram programTestInputArithmeticInt02 = Ink.Compile(TEST_INPUT_ARITHMETIC_INT_02);
        private static readonly InkProgram programTestInputArithmeticInt03 = Ink.Compile(TEST_INPUT_ARITHMETIC_INT_03);
        private static readonly InkProgram programTestInputArithmeticInt04 = Ink.Compile(TEST_INPUT_ARITHMETIC_INT_04);
        private static readonly InkProgram programTestInputIfStatement         = Ink.Compile(TEST_INPUT_IF_STATEMENT);

        /*============================================================================================================*/
        /*  The 1.4 engine , kept as a copy under References/ so the two can be measured side by side                */
        /*============================================================================================================*/

        private static readonly Legacy.UniInk LegacyInk = new();
        private static readonly Legacy.InkSyntaxList LegacyCompiled01 = LegacyInk.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_01, 0, TEST_INPUT_ARITHMETIC_INT_01.Length - 1);
        private static readonly Legacy.InkSyntaxList LegacyCompiled02 = LegacyInk.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_02, 0, TEST_INPUT_ARITHMETIC_INT_02.Length - 1);
        private static readonly Legacy.InkSyntaxList LegacyCompiled03 = LegacyInk.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_03, 0, TEST_INPUT_ARITHMETIC_INT_03.Length - 1);
        private static readonly Legacy.InkSyntaxList LegacyCompiled04 = LegacyInk.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_04, 0, TEST_INPUT_ARITHMETIC_INT_04.Length - 1);

        private static int LegacyEvaluateInt(string expression)
        {
            var value = LegacyInk.Evaluate(expression);
            var result = value!.ValueInt;

            Legacy.InkValue.Release(value);

            return result;
        }

        [Benchmark]
        public void TEST_Arithmetic__UniInk_1_4()
        {
            var result1 = LegacyEvaluateInt(TEST_INPUT_ARITHMETIC_INT_01);
            var result2 = LegacyEvaluateInt(TEST_INPUT_ARITHMETIC_INT_02);
            var result3 = LegacyEvaluateInt(TEST_INPUT_ARITHMETIC_INT_03);
            var result4 = LegacyEvaluateInt(TEST_INPUT_ARITHMETIC_INT_04);

#if DEBUG
            Console.WriteLine(result1 + "|" + result2 + "|" + result3 + "|" + result4);
#endif
        }

        [Benchmark]
        public void TEST_Arithmetic__UniInk_1_4_Compiled()
        {
            var result1 = Legacy.UniInk.ExecuteProcess(LegacyCompiled01).GetResult_Int();
            var result2 = Legacy.UniInk.ExecuteProcess(LegacyCompiled02).GetResult_Int();
            var result3 = Legacy.UniInk.ExecuteProcess(LegacyCompiled03).GetResult_Int();
            var result4 = Legacy.UniInk.ExecuteProcess(LegacyCompiled04).GetResult_Int();

            Legacy.InkSyntaxList.Recover(LegacyCompiled01);
            Legacy.InkSyntaxList.Recover(LegacyCompiled02);
            Legacy.InkSyntaxList.Recover(LegacyCompiled03);
            Legacy.InkSyntaxList.Recover(LegacyCompiled04);

#if DEBUG
            Console.WriteLine(result1 + "|" + result2 + "|" + result3 + "|" + result4);
#endif
        }

        [Benchmark]
        public void TEST_IfStatement__UniInk_1_4()
        {
            var test = LegacyInk.Evaluate_IfStatement(TEST_INPUT_IF_STATEMENT);

            if (test is Legacy.InkValue value)
            {
                Legacy.InkValue.Release(value);
            }
        }
    }


    /****************************************************  Runner  ****************************************************/

    /// <summary> The entry point : run the suite in process , which avoids launching a child process per benchmark </summary>
    public static class Program
    {
        /// <summary> Run every benchmark , or the ones the command line selects </summary>
        public static void Main(string[] args)
        {
            var job = Job.Default
                         .WithGcServer(false)
                         .WithToolchain(InProcessEmitToolchain.Instance);

            var config = ManualConfig.Create(DefaultConfig.Instance)
                                     .AddJob(job)
                                     .AddExporter(MarkdownExporter.Default);

            BenchmarkRunner.Run<UniInkBenchmark>(config, args);
        }
    }

}
