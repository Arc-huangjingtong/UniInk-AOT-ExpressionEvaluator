using System;
using System.Diagnostics;
using Ink2;

// The four expressions of the library benchmark , in the same order .
static class Program
{
    private const string E01 = "12345678+87654321-1*2*3*4*5*6*7*8*9+9*8*7*6*5*4*3*2*1+1*2*3*4*5*6*7*8*9-87654321-12345678";

    private static readonly string E02 = string.Join("+", System.Linq.Enumerable.Range(1, 100));

    private static readonly string E03 = string.Join("*", System.Linq.Enumerable.Range(1, 12)) + "/12/11/10/9/8/7/6/5/4/3/2/1";

    private static readonly string E04 = "0-" + string.Join("-", System.Linq.Enumerable.Range(1, 100));

    private static readonly string[] All = { E01, E02, E03, E04 };

    private static void Main(string[] args)
    {
        var compiler = new Compiler();
        var programs = new InkProgram[All.Length];

        // folding off : otherwise every one of these constant expressions becomes a single push
        for (var i = 0 ; i < All.Length ; i++) programs[i] = compiler.Compile(All[i], fold: false);

        Console.WriteLine("=== correctness ===");
        var empty = Array.Empty<InkValue>();

        Check("01", programs[0].Evaluate(empty, null, null).AsInt, 362880);
        Check("02", programs[1].Evaluate(empty, null, null).AsInt, 5050);
        Check("03", programs[2].Evaluate(empty, null, null).AsDouble, 1.0);
        Check("04", programs[3].Evaluate(empty, null, null).AsInt, -5050);

        var ink = new Arc.UniInk.UniInk();

        Check("lib 01", Library(ink, E01), 362880);
        Check("lib 02", Library(ink, E02), 5050);
        Check("lib 04", Library(ink, E04), -5050);

        var folded = compiler.Compile(E02).InstructionCount;

        Console.WriteLine($"instructions: {programs[0].InstructionCount} / {programs[1].InstructionCount} / " +
                          $"{programs[2].InstructionCount} / {programs[3].InstructionCount}  ( folded E02: {folded} )");

        Console.WriteLine();
        Console.WriteLine("=== ns per iteration ( 4 expressions ) ===");

        var compiled = Measure("ink2 compiled", () =>
        {
            var sum = 0;

            for (var i = 0 ; i < All.Length ; i++) sum += programs[i].Evaluate(empty, null, null).AsInt;

            return sum;
        });

        var fromSource = Measure("ink2 from source", () =>
        {
            var sum = 0;

            for (var i = 0 ; i < All.Length ; i++) sum += compiler.Compile(All[i], fold: false).Evaluate(empty, null, null).AsInt;

            return sum;
        });

        var library = Measure("uniink 1.4 Evaluate", () =>
        {
            var sum = 0;

            for (var i = 0 ; i < All.Length ; i++) sum += Library(ink, All[i]);

            return sum;
        });

        var compiledBytes   = Alloc("ink2 compiled", () => { var sum = 0; for (var i = 0 ; i < All.Length ; i++) sum += programs[i].Evaluate(empty, null, null).AsInt; return sum; });
        var sourceBytes     = Alloc("ink2 from source", () => { var sum = 0; for (var i = 0 ; i < All.Length ; i++) sum += compiler.Compile(All[i], fold: false).Evaluate(empty, null, null).AsInt; return sum; });
        var libraryBytes    = Alloc("uniink 1.4", () => { var sum = 0; for (var i = 0 ; i < All.Length ; i++) sum += Library(ink, All[i]); return sum; });

        Console.WriteLine();
        Console.WriteLine($"compiled    : {compiled,8:0.0} ns   ({compiled / 1000.0:0.000} us)   {compiledBytes,8:0.0} B");
        Console.WriteLine($"from source : {fromSource,8:0.0} ns   ({fromSource / 1000.0:0.000} us)   {sourceBytes,8:0.0} B");
        Console.WriteLine($"from source : {fromSource,8:0.0} ns   ({fromSource / 1000.0:0.000} us)");
        Console.WriteLine($"uniink 1.4  : {library,8:0.0} ns   ({library / 1000.0:0.000} us)   {libraryBytes,8:0.0} B");
        Console.WriteLine($"speedup vs 1.4 : compiled {library / compiled:0.0}x , from source {library / fromSource:0.0}x");
    }

    private static int Library(Arc.UniInk.UniInk ink, string expression)
    {
        var value = ink.Evaluate(expression);
        var result = value.ValueInt;

        Arc.UniInk.InkValue.Release(value);

        return result;
    }

    /// <summary> Bytes allocated per iteration on this thread </summary>
    private static double Alloc(string label, Func<int> body)
    {
        for (var i = 0 ; i < 5000 ; i++) body();

        const int iterations = 5000;

        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0 ; i < iterations ; i++) body();

        var after = GC.GetAllocatedBytesForCurrentThread();

        return (after - before) / (double)iterations;
    }

    private static void Check(string name, int actual, int expected) =>
        Console.WriteLine($"{(actual == expected ? "ok  " : "FAIL")} {name}: {actual} ( expected {expected} )");

    private static void Check(string name, double actual, double expected) =>
        Console.WriteLine($"{(Math.Abs(actual - expected) < 1e-9 ? "ok  " : "FAIL")} {name}: {actual} ( expected {expected} )");

    private static double Measure(string label, Func<int> body)
    {
        for (var i = 0 ; i < 20000 ; i++) body();

        var runs = new double[7];

        for (var r = 0 ; r < runs.Length ; r++)
        {
            const int iterations = 20000;
            var watch = Stopwatch.StartNew();

            for (var i = 0 ; i < iterations ; i++) body();

            watch.Stop();
            runs[r] = watch.Elapsed.TotalNanoseconds / iterations;
        }

        Array.Sort(runs);

        return runs[runs.Length / 2];
    }
}
