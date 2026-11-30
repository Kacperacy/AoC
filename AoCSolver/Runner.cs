using System.Diagnostics;

namespace AoCSolver;

public sealed record BenchOptions(int MaxIterations, TimeSpan Budget, int Warmup);

public static class Runner
{
    // ---------- run / test ----------

    /// <returns>Liczba błędnych odpowiedzi / wyjątków.</returns>
    public static int Run(IReadOnlyList<Puzzle> puzzles, bool save, bool onlyWithAnswers = false)
    {
        Out.WarnIfDebug();
        var t = new Table(("Puzzle", 12), ("Part 1", -22), ("Part 2", -22), ("Parse", 9), ("P1", 9), ("P2", 9), ("Total", 9), ("Alloc", 9));
        t.Header();

        int failures = 0;
        var notes = new List<string>();
        var sum = TimeSpan.Zero;

        foreach (var p in puzzles)
        {
            var expected = p.LoadAnswers();
            if (onlyWithAnswers && expected is (null, null)) continue;
            if (!Inputs.Ensure(p, out var lines)) { failures++; continue; }

            var r = p.Create().Execute([.. lines]);
            sum += r.Total;

            var (c1, bad1) = Check(r.Part1, expected.P1);
            var (c2, bad2) = Check(r.Part2, expected.P2);
            if (bad1 || bad2) failures++;
            foreach (var (part, res, exp, bad) in new[] { (1, r.Part1, expected.P1, bad1), (2, r.Part2, expected.P2, bad2) })
                if (!bad && res.Answer.Length > 20) notes.Add(Out.Dim($"{p.Name} P{part}: {res.Answer}"));
                else if (bad) notes.Add(res.Status == PartStatus.Error
                    ? $"{p.Name} P{part}: {res.Answer}"
                    : $"{p.Name} P{part}: got {res.Answer}, expected {exp}");

            t.Row(p.Name, c1, c2, Out.Time(r.ParseTime), Out.Time(r.Part1.Time), Out.Time(r.Part2.Time),
                Out.Colored(r.Total), Out.Bytes(r.AllocatedBytes));

            if (save)
                p.SaveAnswers(
                    r.Part1.Status == PartStatus.Ok ? r.Part1.Answer : expected.P1,
                    r.Part2.Status == PartStatus.Ok ? r.Part2.Answer : expected.P2);
        }

        if (puzzles.Count > 1) Console.WriteLine($"\nSum: {Out.Time(sum)}");
        foreach (var n in notes) Console.WriteLine(n.StartsWith("\e") ? n : Out.Red(n));
        if (save) Console.WriteLine("Answers saved.");
        return failures;
    }

    private static (string Cell, bool Bad) Check(PartResult r, string? expected) => r.Status switch
    {
        PartStatus.NotImplemented => (Out.Dim("—"), false),
        PartStatus.Error => (Out.Red("error"), true),
        _ when expected is null => ($"{Out.Clip(r.Answer, 20)} {Out.Dim("?")}", false),
        _ when expected == r.Answer => ($"{Out.Clip(r.Answer, 20)} {Out.Green("✓")}", false),
        _ => ($"{Out.Clip(r.Answer, 20)} {Out.Red("✗")}", true),
    };

    // ---------- bench ----------

    public static void Bench(IReadOnlyList<Puzzle> puzzles, BenchOptions o)
    {
        Out.WarnIfDebug();
        Console.WriteLine(Out.Dim($"warmup {o.Warmup}, max {o.MaxIterations} iterations, budget {o.Budget.TotalSeconds:0.#}s per puzzle; median ± stddev\n"));

        var t = new Table(("Puzzle", 12), ("OK", 3), ("Iter", 6), ("Parse", 9), ("P1", 9), ("P2", 9), ("Total", 9), ("±σ", 9), ("Min", 9), ("Alloc", 9));
        t.Header();
        var sum = TimeSpan.Zero;

        foreach (var p in puzzles)
        {
            if (!Inputs.Ensure(p, out var lines)) continue;
            var expected = p.LoadAnswers();

            RunResult? first = null;
            for (var i = 0; i < Math.Max(1, o.Warmup); i++)
                first ??= p.Create().Execute([.. lines]);

            var ok = Check(first!.Part1, expected.P1).Bad || Check(first.Part2, expected.P2).Bad ? Out.Red("✗")
                : expected is (null, null) ? Out.Dim("?") : Out.Green("✓");

            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();

            var runs = new List<RunResult>();
            var budget = Stopwatch.StartNew();
            while (runs.Count < o.MaxIterations && (runs.Count == 0 || budget.Elapsed < o.Budget))
            {
                var input = new List<string>(lines);
                runs.Add(p.Create().Execute(input));
            }

            var total = Stats.Of(runs.Select(r => r.Total));
            sum += total.Median;
            t.Row(p.Name, ok, runs.Count.ToString(),
                Out.Time(Stats.Of(runs.Select(r => r.ParseTime)).Median),
                Out.Time(Stats.Of(runs.Select(r => r.Part1.Time)).Median),
                Out.Time(Stats.Of(runs.Select(r => r.Part2.Time)).Median),
                Out.Colored(total.Median), Out.Time(total.StdDev), Out.Time(total.Min),
                Out.Bytes(runs.Select(r => r.AllocatedBytes).Order().ElementAt(runs.Count / 2)));
        }

        if (puzzles.Count > 1) Console.WriteLine($"\nSum of medians: {Out.Time(sum)}");
    }
}

public readonly record struct Stats(TimeSpan Min, TimeSpan Median, TimeSpan Mean, TimeSpan StdDev)
{
    public static Stats Of(IEnumerable<TimeSpan> xs)
    {
        var a = xs.Select(x => x.Ticks).Order().ToArray();
        var mean = a.Average();
        var sd = Math.Sqrt(a.Sum(x => (x - mean) * (x - mean)) / a.Length);
        var med = a.Length % 2 == 1 ? a[a.Length / 2] : (a[a.Length / 2 - 1] + a[a.Length / 2]) / 2;
        return new(TimeSpan.FromTicks(a[0]), TimeSpan.FromTicks(med), TimeSpan.FromTicks((long)mean), TimeSpan.FromTicks((long)sd));
    }
}
