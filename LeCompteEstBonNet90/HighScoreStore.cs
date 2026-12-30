using System.IO;
using System.Text.Json;

namespace LeCompteEstBonNet90;

internal sealed record HighScoreEntry(string Name, int Score, DateTime PlayedAt);

internal sealed class HighScoreStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LeCompteEstBonNet90",
        "highscores.json");

    public List<HighScoreEntry> Load()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        var entries = JsonSerializer.Deserialize<List<HighScoreEntry>>(File.ReadAllText(_filePath))
                      ?? throw new InvalidDataException("Le fichier de scores est vide ou invalide.");

        if (entries.Any(entry => string.IsNullOrWhiteSpace(entry.Name) || entry.Score < 0))
        {
            throw new InvalidDataException("Le fichier de scores contient une entrée invalide.");
        }

        return Sort(entries);
    }

    public List<HighScoreEntry> AddScore(
        IReadOnlyCollection<HighScoreEntry> entries,
        string playerName,
        int points)
    {
        var updatedEntries = entries.ToList();
        var existingIndex = updatedEntries.FindIndex(
            entry => string.Equals(entry.Name, playerName, StringComparison.CurrentCultureIgnoreCase));

        if (existingIndex >= 0)
        {
            var existing = updatedEntries[existingIndex];
            updatedEntries[existingIndex] = existing with
            {
                Score = checked(existing.Score + points),
                PlayedAt = DateTime.Now
            };
        }
        else
        {
            updatedEntries.Add(new HighScoreEntry(playerName, points, DateTime.Now));
        }

        var sortedEntries = Sort(updatedEntries);
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        File.WriteAllText(_filePath, JsonSerializer.Serialize(sortedEntries, JsonOptions));
        return sortedEntries;
    }

    private static List<HighScoreEntry> Sort(IEnumerable<HighScoreEntry> entries) =>
        entries.OrderByDescending(entry => entry.Score)
            .ThenBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
}
