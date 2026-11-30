using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;

namespace AoCSolver;

public static partial class Out
{
    private static readonly bool Color = !Console.IsOutputRedirected && Environment.GetEnvironmentVariable("NO_COLOR") is null;

    private static string Ansi(string code, string s) => Color ? $"\e[{code}m{s}\e[0m" : s;
    public static string Green(string s) => Ansi("32", s);
    public static string Yellow(string s) => Ansi("33", s);
    public static string Red(string s) => Ansi("31", s);
    public static string Dim(string s) => Ansi("2", s);

    public static string Time(TimeSpan t) => t.TotalMicroseconds switch
    {
        < 1 => $"{t.TotalNanoseconds:0} ns",
        < 1_000 => $"{t.TotalMicroseconds:0.0} µs",
        < 1_000_000 => $"{t.TotalMilliseconds:0.00} ms",
        _ => $"{t.TotalSeconds:0.00} s",
    };

    public static string Colored(TimeSpan t) => t.TotalMilliseconds switch
    {
        < 10 => Green(Time(t)),
        < 1000 => Yellow(Time(t)),
        _ => Red(Time(t)),
    };

    public static string Bytes(long b) => b switch
    {
        < 1024 => $"{b} B",
        < 1024 * 1024 => $"{b / 1024.0:0.0} KB",
        _ => $"{b / 1024.0 / 1024.0:0.0} MB",
    };

    public static string Clip(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + "…";

    public static int VisibleLength(string s) => AnsiRegex().Replace(s, "").Length;

    public static void WarnIfDebug()
    {
        var dbg = Assembly.GetExecutingAssembly().GetCustomAttribute<DebuggableAttribute>();
        if (dbg?.IsJITOptimizerDisabled == true)
            Console.WriteLine(Yellow("⚠ Debug build — czasy niemiarodajne. Użyj: dotnet run -c Release -- ...\n"));
    }

    [GeneratedRegex(@"\e\[[0-9;]*m")]
    private static partial Regex AnsiRegex();
}

/// <summary>Prosta tabela drukowana wiersz po wierszu. Szerokość ujemna = wyrównanie do lewej.</summary>
public sealed class Table(params (string Title, int Width)[] cols)
{
    public void Header()
    {
        Row(cols.Select(c => c.Title).ToArray());
        Console.WriteLine(Out.Dim(string.Join("  ", cols.Select(c => new string('─', Math.Abs(c.Width))))));
    }

    public void Row(params string[] cells)
    {
        var parts = cells.Select((s, i) =>
        {
            var w = cols[i].Width;
            var pad = new string(' ', Math.Max(0, Math.Abs(w) - Out.VisibleLength(s)));
            return w < 0 || i == 0 ? s + pad : pad + s;
        });
        Console.WriteLine(string.Join("  ", parts).TrimEnd());
    }
}
