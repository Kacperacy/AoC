using AoCSolver;

const string usage = """
    Użycie: dotnet run -c Release -- [komenda] [rok|all] [dzień] [opcje]

      run   [rok] [dzień]   rozwiązuje (domyślnie: najnowszy dzień; sam rok = cały rok; all = wszystko)
            --save          zapisuje odpowiedzi do DayNN/answers.txt
      test  [rok] [dzień]   sprawdza odpowiedzi z answers.txt (domyślnie: wszystko), exit code 1 przy błędzie
      bench [rok] [dzień]   benchmark: warmup + wiele iteracji, mediana/σ/min/alokacje
            -n <int>        max iteracji (domyślnie 1000)
            -t <sek>        budżet czasu na dzień (domyślnie 3)
            -w <int>        iteracje rozgrzewki (domyślnie 3)
      new   <rok> <dzień>   tworzy szablon DayNN.cs i pobiera input
      fetch <rok> <dzień>   pobiera input (wymaga AOC_SESSION)

    Przykłady: run | run 2024 | run 2024 5 --save | bench 2024 -t 1 | test
    """;

string[] commands = ["run", "test", "bench", "new", "fetch", "help"];
var cmd = args.Length > 0 && commands.Contains(args[0]) ? args[0] : "run";
var rest = args.Length > 0 && args[0] == cmd ? args[1..] : args;

int? year = null, day = null;
bool all = false, save = false;
int n = 1000, warmup = 3;
double budget = 3;

for (var i = 0; i < rest.Length; i++)
{
    var a = rest[i];
    string Next() => ++i < rest.Length ? rest[i] : throw new ArgumentException($"Brak wartości dla {a}");
    switch (a)
    {
        case "all": all = true; break;
        case "--save": save = true; break;
        case "-n": n = int.Parse(Next()); break;
        case "-t": budget = double.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture); break;
        case "-w": warmup = int.Parse(Next()); break;
        case "-h" or "--help": cmd = "help"; break;
        default:
            if (!int.TryParse(a, out var v)) { Console.Error.WriteLine($"Nieznany argument: {a}\n\n{usage}"); return 2; }
            if (year is null) year = v < 100 ? 2000 + v : v;
            else day = v;
            break;
    }
}

List<Puzzle> Pick(bool defaultAll)
{
    if (year is null && !all && !defaultAll)
        return PuzzleRegistry.Latest is { } l ? [l] : [];
    var list = PuzzleRegistry.Select(year, day);
    if (list.Count == 0) Console.Error.WriteLine("Nie znaleziono pasujących rozwiązań.");
    return list;
}

switch (cmd)
{
    case "help":
        Console.WriteLine(usage);
        return 0;
    case "run":
        return Runner.Run(Pick(false), save) > 0 ? 1 : 0;
    case "test":
        return Runner.Run(Pick(true), save: false, onlyWithAnswers: true) > 0 ? 1 : 0;
    case "bench":
        Runner.Bench(Pick(false), new BenchOptions(n, TimeSpan.FromSeconds(budget), warmup));
        return 0;
    case "new" or "fetch" when year is null || day is null:
        Console.Error.WriteLine($"{cmd} wymaga roku i dnia.");
        return 2;
    case "new":
        Inputs.Scaffold(year.Value, day.Value);
        return 0;
    case "fetch":
        return Inputs.Fetch(new Puzzle(year.Value, day.Value, null)) ? 0 : 1;
}
return 0;
