using NotatnikV2;

var options = ParseArguments(args);
var notesPath = options.GetValueOrDefault("notes-path", Path.Combine(Directory.GetCurrentDirectory(), "notatki.md"));
var store = new NoteStore(notesPath);

if (options.ContainsKey("help"))
{
    PrintHelp();
    return;
}

if (options.ContainsKey("add"))
{
    var title = options.GetValueOrDefault("title", string.Empty);
    var body = options.GetValueOrDefault("body", string.Empty);
    var result = store.TrySave(title, body);
    Console.WriteLine(result.Message);
    return;
}

if (options.ContainsKey("search"))
{
    PrintNotes(store.Search(options.GetValueOrDefault("search", string.Empty)));
    return;
}

if (options.ContainsKey("list"))
{
    try
    {
        PrintNotes(store.Load());
    }
    catch (Exception exception)
    {
        Console.WriteLine($"Nie udało się odczytać notatek: {exception.Message}");
    }

    return;
}

RunInteractive(store);

static Dictionary<string, string> ParseArguments(string[] args)
{
    var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    for (var index = 0; index < args.Length; index++)
    {
        if (!args[index].StartsWith("--", StringComparison.Ordinal))
        {
            continue;
        }

        var name = args[index][2..];
        if (name is "help" or "add" or "list")
        {
            result[name] = "true";
            continue;
        }

        if (index + 1 < args.Length)
        {
            result[name] = args[++index];
        }
    }

    return result;
}

static void PrintHelp()
{
    Console.WriteLine("Notatnik-v2");
    Console.WriteLine("  --list");
    Console.WriteLine("  --add --title \"Tytuł\" --body \"Treść\"");
    Console.WriteLine("  --search \"fraza\"");
    Console.WriteLine("  --notes-path \"ścieżka-do/notatki.md\"");
}

static void PrintNotes(IReadOnlyList<Note> notes)
{
    if (notes.Count == 0)
    {
        Console.WriteLine("Brak pasujących notatek.");
        return;
    }

    foreach (var note in notes)
    {
        Console.WriteLine(note.Heading);
        Console.WriteLine(note.Body);
        Console.WriteLine();
    }
}

static void RunInteractive(NoteStore store)
{
    while (true)
    {
        Console.WriteLine();
        Console.WriteLine("1. Zapisz notatkę");
        Console.WriteLine("2. Pokaż notatki");
        Console.WriteLine("3. Wyszukaj");
        Console.WriteLine("4. Zakończ");
        Console.Write("Wybór: ");

        switch (Console.ReadLine()?.Trim())
        {
            case "1":
                Console.Write("Tytuł: ");
                var title = Console.ReadLine() ?? string.Empty;
                Console.WriteLine("Treść (Enter, aby zakończyć):");
                var body = Console.ReadLine() ?? string.Empty;
                Console.WriteLine(store.TrySave(title, body).Message);
                break;
            case "2":
                PrintNotes(store.Load());
                break;
            case "3":
                Console.Write("Fraza: ");
                PrintNotes(store.Search(Console.ReadLine() ?? string.Empty));
                break;
            case "4":
                return;
            default:
                Console.WriteLine("Nieznana opcja.");
                break;
        }
    }
}
