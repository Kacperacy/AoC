using System.Net;

namespace AoCSolver;

public static class Inputs
{
    private const string SessionVar = "AOC_SESSION";

    /// <summary>Wczytuje input; jeśli go brak, próbuje pobrać (wymaga AOC_SESSION).</summary>
    public static bool Ensure(Puzzle p, out string[] lines)
    {
        lines = [];
        if (!File.Exists(p.InputPath) && !Fetch(p)) return false;
        lines = File.ReadAllLines(p.InputPath);
        return true;
    }

    public static bool Fetch(Puzzle p, bool force = false)
    {
        if (File.Exists(p.InputPath) && !force)
        {
            Console.WriteLine(Out.Dim($"{p.Name}: input już istnieje ({p.InputPath})"));
            return true;
        }

        var session = Environment.GetEnvironmentVariable(SessionVar);
        if (string.IsNullOrWhiteSpace(session))
        {
            Console.WriteLine(Out.Red($"{p.Name}: brak {p.InputPath} i nie ustawiono {SessionVar} (cookie 'session' z adventofcode.com)."));
            return false;
        }

        try
        {
            using var http = new HttpClient(new HttpClientHandler { UseCookies = false });
            using var req = new HttpRequestMessage(HttpMethod.Get, $"https://adventofcode.com/{p.Year}/day/{p.Day}/input");
            req.Headers.Add("Cookie", $"session={session.Trim()}");
            req.Headers.UserAgent.ParseAdd("AoCSolver-local-runner/1.0");
            using var res = http.Send(req);
            if (res.StatusCode != HttpStatusCode.OK)
            {
                Console.WriteLine(Out.Red($"{p.Name}: pobieranie nie powiodło się ({(int)res.StatusCode} {res.StatusCode})."));
                return false;
            }

            Directory.CreateDirectory(p.Dir);
            using (var fs = File.Create(p.InputPath)) res.Content.ReadAsStream().CopyTo(fs);
            Console.WriteLine(Out.Green($"{p.Name}: pobrano input → {p.InputPath}"));
            return true;
        }
        catch (Exception e)
        {
            Console.WriteLine(Out.Red($"{p.Name}: błąd pobierania: {e.Message}"));
            return false;
        }
    }

    public static void Scaffold(int year, int day)
    {
        var p = new Puzzle(year, day, null);
        var file = Path.Combine(p.Dir, $"Day{day:00}.cs");
        Directory.CreateDirectory(p.Dir);

        if (File.Exists(file))
            Console.WriteLine(Out.Dim($"{file} już istnieje"));
        else
        {
            File.WriteAllText(file, $$"""
                namespace AoCSolver._{{year}}.Day{{day:00}};

                public class Day{{day:00}} : Solver<List<string>, long>
                {
                    public override List<string> PrepareData(List<string> input) => input;

                    public override long Part1(List<string> data) => throw new NotImplementedException();

                    public override long Part2(List<string> data) => throw new NotImplementedException();
                }

                """);
            Console.WriteLine(Out.Green($"Utworzono {file}"));
        }

        Fetch(p);
    }
}
