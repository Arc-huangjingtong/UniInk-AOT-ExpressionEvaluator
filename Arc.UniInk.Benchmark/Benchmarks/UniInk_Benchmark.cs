namespace Arc.UniInk.Benchmark
{

    // ReSharper disable UnusedVariable
    using System;
    using BenchmarkDotNet.Attributes;
    using Legacy = Arc.UniInk.Legacy;
    using CodingSeb.ExpressionEvaluator;
    using ParsecSharp.Examples;
    using Sprache.Calc;


    [MemoryDiagnoser]
    public class UniInkBenchmark
    {
        private static readonly UniInk Ink = new();

        private static int EvaluateInt(string expression)
        {
            var value = Ink.Evaluate(expression);

            var result = value!.ValueInt;

            InkValue.Release(value);

            return result;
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

        private static readonly InkSyntaxList compiledTestInputArithmeticInt01 = Ink.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_01, 0, TEST_INPUT_ARITHMETIC_INT_01.Length - 1);

        private static readonly InkSyntaxList compiledTestInputArithmeticInt02 = Ink.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_02, 0, TEST_INPUT_ARITHMETIC_INT_02.Length - 1);

        private static readonly InkSyntaxList compiledTestInputArithmeticInt03 = Ink.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_03, 0, TEST_INPUT_ARITHMETIC_INT_03.Length - 1);

        private static readonly InkSyntaxList compiledTestInputArithmeticInt04 = Ink.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_04, 0, TEST_INPUT_ARITHMETIC_INT_04.Length - 1);




        [Benchmark(Baseline = true)]
        public void TEST_Arithmetic__UniInk_2_0()
        {
            var result1 = EvaluateInt(TEST_INPUT_ARITHMETIC_INT_01);
            var result2 = EvaluateInt(TEST_INPUT_ARITHMETIC_INT_02);
            var result3 = EvaluateInt(TEST_INPUT_ARITHMETIC_INT_03);
            var result4 = EvaluateInt(TEST_INPUT_ARITHMETIC_INT_04);

#if DEBUG
            Console.WriteLine(result1 + "|" + result2 + "|" + result3 + "|" + result4);
#endif
        }


        [Benchmark]
        public void TEST_Arithmetic__UniInk_2_0_Compiled()
        {
            // ExecuteProcess hands out an InkValue that the caller owns : read it with GetResult_Int ,
            // which releases the instance back to the pool ( otherwise the benchmark allocates 4 x 392 B per op )
            var result1 = UniInk.ExecuteProcess(compiledTestInputArithmeticInt01).GetResult_Int();
            var result2 = UniInk.ExecuteProcess(compiledTestInputArithmeticInt02).GetResult_Int();
            var result3 = UniInk.ExecuteProcess(compiledTestInputArithmeticInt03).GetResult_Int();
            var result4 = UniInk.ExecuteProcess(compiledTestInputArithmeticInt04).GetResult_Int();

            InkSyntaxList.Recover(compiledTestInputArithmeticInt01);
            InkSyntaxList.Recover(compiledTestInputArithmeticInt02);
            InkSyntaxList.Recover(compiledTestInputArithmeticInt03);
            InkSyntaxList.Recover(compiledTestInputArithmeticInt04);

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



        [Benchmark]
        public void TEST_IfStatement__UniInk()
        {
            var ink  = Ink;
            var test = ink.Evaluate_IfStatement(TEST_INPUT_IF_STATEMENT);
            if (test is InkValue value)
            {
                InkValue.Release(value);
            }
        }


        /*============================================================================================================*/
        /*  The 1.4 engine , kept as a copy under Legacy/ so the two can be measured side by side                    */
        /*============================================================================================================*/

        private static readonly Legacy.UniInk            LegacyInk = new();
        private static readonly Legacy.InkSyntaxList      LegacyCompiled01 = LegacyInk.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_01, 0, TEST_INPUT_ARITHMETIC_INT_01.Length - 1);
        private static readonly Legacy.InkSyntaxList      LegacyCompiled02 = LegacyInk.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_02, 0, TEST_INPUT_ARITHMETIC_INT_02.Length - 1);
        private static readonly Legacy.InkSyntaxList      LegacyCompiled03 = LegacyInk.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_03, 0, TEST_INPUT_ARITHMETIC_INT_03.Length - 1);
        private static readonly Legacy.InkSyntaxList      LegacyCompiled04 = LegacyInk.CompileLexerAndFill(TEST_INPUT_ARITHMETIC_INT_04, 0, TEST_INPUT_ARITHMETIC_INT_04.Length - 1);

        private static int LegacyEvaluateInt(string expression)
        {
            var value  = LegacyInk.Evaluate(expression);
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

}

//     | Method                               | Mean           | Error        | StdDev       | Ratio  | RatioSD | Gen0     | Gen1    | Allocated | Alloc Ratio |
//     |------------------------------------- |---------------:|-------------:|-------------:|-------:|--------:|---------:|--------:|----------:|------------:|
//     | TEST_Arithmetic__UniInk_2_0          |     5,526.9 ns |     39.87 ns |     35.35 ns |   1.00 |    0.00 |        - |       - |         - |          NA |
//     | TEST_Arithmetic__UniInk_1_4          |   100,568.4 ns |     97.78 ns |     86.68 ns |  18.20 |    0.12 |        - |       - |         - |          NA |
//     | TEST_Arithmetic__UniInk_2_0_Compiled |     5,378.9 ns |     24.39 ns |     19.04 ns |   0.97 |    0.01 |        - |       - |         - |          NA |
//     | TEST_Arithmetic__UniInk_1_4_Compiled |    93,288.1 ns |     80.57 ns |     67.28 ns |  16.88 |    0.11 |        - |       - |         - |          NA |
//     | TEST_Arithmetic__ExpressionEvaluator |   753,469.0 ns | 14,048.92 ns | 18,754.90 ns | 135.37 |    3.09 | 259.7656 |  3.9063 | 2175124 B |          NA |
//     | TEST_Arithmetic__Sprache             | 1,129,959.4 ns | 14,375.91 ns | 14,119.07 ns | 204.57 |    2.65 | 529.2969 | 95.7031 | 4423513 B |          NA |
//     | TEST_Arithmetic__ParsecSharp         |   324,265.8 ns |  1,244.19 ns |  1,038.96 ns |  58.69 |    0.44 | 201.6602 |  0.9766 | 1686898 B |          NA |
//     | TEST_IfStatement__UniInk_2_0         |       871.3 ns |      0.85 ns |      0.66 ns |   0.16 |    0.00 |        - |       - |         - |          NA |
//     | TEST_IfStatement__UniInk_1_4         |   105,846.8 ns |    105.02 ns |     98.23 ns |  19.15 |    0.13 |        - |       - |         - |          NA |