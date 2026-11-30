using System.Reflection;
using System.Runtime.CompilerServices;

namespace AoCSolver;

/// <summary>Opcjonalne nadpisanie roku/dnia, gdy namespace nie pasuje do konwencji AoCSolver._YYYY.DayNN.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class PuzzleAttribute(int year, int day) : Attribute
{
    public int Year { get; } = year;
    public int Day { get; } = day;
}

public sealed record Puzzle(int Year, int Day, Type? Type)
{
    public string Dir => Path.Combine(Paths.Root, Year.ToString(), $"Day{Day:00}");
    public string InputPath => Path.Combine(Dir, "input.txt");
    public string AnswersPath => Path.Combine(Dir, "answers.txt");
    public string Name => $"{Year} Day {Day:00}";

    public SolverBase Create() => (SolverBase)Activator.CreateInstance(Type!)!;

    /// <summary>answers.txt: linia 1 = Part1, linia 2 = Part2 (pusta linia = brak).</summary>
    public (string? P1, string? P2) LoadAnswers()
    {
        if (!File.Exists(AnswersPath)) return (null, null);
        var l = File.ReadAllLines(AnswersPath);
        static string? At(string[] a, int i) => i < a.Length && a[i].Trim() is { Length: > 0 } s ? s : null;
        return (At(l, 0), At(l, 1));
    }

    public void SaveAnswers(string? p1, string? p2) =>
        File.WriteAllLines(AnswersPath, [p1 ?? "", p2 ?? ""]);
}

public static class Paths
{
    public static string Root { get; } = Dir();
    private static string Dir([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
}

public static class PuzzleRegistry
{
    public static IReadOnlyList<Puzzle> All { get; } = Discover();

    private static List<Puzzle> Discover() =>
        Assembly.GetExecutingAssembly().GetTypes()
            .Where(t => !t.IsAbstract && typeof(SolverBase).IsAssignableFrom(t))
            .Select(t => Identify(t) is var (y, d) && y > 0 && d > 0
                ? new Puzzle(y, d, t)
                : throw new InvalidOperationException(
                    $"Nie da się ustalić roku/dnia dla {t.FullName}. Użyj namespace AoCSolver._YYYY.DayNN albo [Puzzle(y, d)]."))
            .OrderBy(p => p.Year).ThenBy(p => p.Day)
            .ToList();

    private static (int Year, int Day) Identify(Type t)
    {
        if (t.GetCustomAttribute<PuzzleAttribute>() is { } a) return (a.Year, a.Day);

        int year = 0, day = 0;
        foreach (var seg in (t.Namespace ?? "").Split('.').Append(t.Name))
        {
            if (seg is ['_', ..] && seg.Length == 5 && int.TryParse(seg.AsSpan(1), out var y)) year = y;
            else if (seg.StartsWith("Day", StringComparison.OrdinalIgnoreCase) && int.TryParse(seg.AsSpan(3), out var d)) day = d;
        }
        return (year, day);
    }

    /// <summary>Brak roku = wszystko; brak dnia = cały rok.</summary>
    public static List<Puzzle> Select(int? year, int? day) =>
        All.Where(p => (year is null || p.Year == year) && (day is null || p.Day == day)).ToList();

    public static Puzzle? Latest => All.LastOrDefault();
}
