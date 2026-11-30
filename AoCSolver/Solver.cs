using System.Diagnostics;

namespace AoCSolver;

public enum PartStatus { Ok, NotImplemented, Error }

public readonly record struct PartResult(PartStatus Status, string Answer, TimeSpan Time);

public sealed record RunResult(TimeSpan ParseTime, PartResult Part1, PartResult Part2, long AllocatedBytes)
{
    public TimeSpan Total => ParseTime + Part1.Time + Part2.Time;
}

public abstract class SolverBase
{
    /// <summary>Parse + Part1 + Part2 na świeżej kopii linii, z osobnym pomiarem każdej fazy.</summary>
    public abstract RunResult Execute(List<string> lines);
}

public abstract class Solver<TInput, TResult> : SolverBase where TInput : allows ref struct
{
    public abstract TInput PrepareData(List<string> input);
    public abstract TResult Part1(TInput data);
    public abstract TResult Part2(TInput data);

    public sealed override RunResult Execute(List<string> lines)
    {
        var alloc0 = GC.GetAllocatedBytesForCurrentThread();

        var t0 = Stopwatch.GetTimestamp();
        var input = PrepareData(lines);
        var parse = Stopwatch.GetElapsedTime(t0);

        var p1 = RunPart(1, input);
        var p2 = RunPart(2, input);

        return new RunResult(parse, p1, p2, GC.GetAllocatedBytesForCurrentThread() - alloc0);
    }

    private PartResult RunPart(int part, TInput input)
    {
        var t0 = Stopwatch.GetTimestamp();
        try
        {
            var r = part == 1 ? Part1(input) : Part2(input);
            return new PartResult(PartStatus.Ok, r?.ToString() ?? "null", Stopwatch.GetElapsedTime(t0));
        }
        catch (NotImplementedException)
        {
            return new PartResult(PartStatus.NotImplemented, "", Stopwatch.GetElapsedTime(t0));
        }
        catch (Exception e)
        {
            return new PartResult(PartStatus.Error, $"{e.GetType().Name}: {e.Message}", Stopwatch.GetElapsedTime(t0));
        }
    }
}
