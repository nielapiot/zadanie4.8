using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace NotatnikV2;

public sealed record Note(DateTime CreatedAt, string Title, string Body)
{
    public string Heading => $"## {CreatedAt:yyyy-MM-dd HH:mm} — {Title}";
}

public sealed record SaveResult(bool Success, string Message);

public sealed class NoteStore
{
    private static readonly Regex HeadingRegex = new(
        @"^## (?<date>\d{4}-\d{2}-\d{2} \d{2}:\d{2}) — (?<title>.+)$",
        RegexOptions.Multiline | RegexOptions.Compiled);

    public NoteStore(string notesPath)
    {
        NotesPath = notesPath;
    }

    public string NotesPath { get; }

    public IReadOnlyList<Note> Load()
    {
        if (!File.Exists(NotesPath))
        {
            return Array.Empty<Note>();
        }

        var content = File.ReadAllText(NotesPath, Encoding.UTF8);
        var headings = HeadingRegex.Matches(content);
        var notes = new List<Note>(headings.Count);

        for (var index = 0; index < headings.Count; index++)
        {
            var heading = headings[index];
            var bodyStart = heading.Index + heading.Length;
            var bodyEnd = index + 1 < headings.Count
                ? headings[index + 1].Index
                : content.Length;
            var body = content[bodyStart..bodyEnd].Trim('\r', '\n');

            if (DateTime.TryParseExact(
                heading.Groups["date"].Value,
                "yyyy-MM-dd HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var createdAt))
            {
                notes.Add(new Note(createdAt, heading.Groups["title"].Value, body));
            }
        }

        return notes;
    }

    public IReadOnlyList<Note> Search(string phrase)
    {
        var notes = Load();
        if (string.IsNullOrWhiteSpace(phrase))
        {
            return notes;
        }

        return notes
            .Where(note =>
                note.Title.Contains(phrase, StringComparison.OrdinalIgnoreCase)
                || note.Body.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }

    public void Save(string title, string body)
    {
        title = title.Trim().Replace("\r", " ").Replace("\n", " ");
        body = body.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Tytuł notatki nie może być pusty.");
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("Treść notatki nie może być pusta.");
        }

        var existingContent = File.Exists(NotesPath)
            ? File.ReadAllText(NotesPath, Encoding.UTF8)
            : string.Empty;

        var note = new Note(DateTime.Now, title, body);
        var separator = string.IsNullOrEmpty(existingContent)
            ? string.Empty
            : $"{Environment.NewLine}{Environment.NewLine}";
        var newEntry = $"{note.Heading}{Environment.NewLine}{Environment.NewLine}{body}";
        var directory = Path.GetDirectoryName(Path.GetFullPath(NotesPath));

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporaryPath = $"{NotesPath}.{Guid.NewGuid():N}.tmp";

        try
        {
            File.WriteAllText(temporaryPath, newEntry + separator + existingContent, new UTF8Encoding(false));
            File.Move(temporaryPath, NotesPath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public SaveResult TrySave(string title, string body)
    {
        try
        {
            Save(title, body);
            return new SaveResult(true, $"Zapisano notatkę. Plik: {NotesPath}");
        }
        catch (Exception exception)
        {
            return new SaveResult(false, $"Nie udało się zapisać notatki: {exception.Message}");
        }
    }
}
