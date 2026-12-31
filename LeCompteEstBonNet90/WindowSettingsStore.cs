using System.IO;
using System.Text.Json;
using System.Windows;

namespace LeCompteEstBonNet90;

internal sealed record WindowSettings(double Left, double Top, double Width, double Height, WindowState State)
{
    public string? PlayerName { get; init; }
    public bool? TimerEnabled { get; init; }
    public string? Theme { get; init; }
    public string? Language { get; init; }
}

internal sealed class WindowSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath = Path.Combine(AppContext.BaseDirectory, "window-settings.json");

    public WindowSettings? Load()
    {
        if (!File.Exists(_filePath))
        {
            return null;
        }

        var settings = JsonSerializer.Deserialize<WindowSettings>(File.ReadAllText(_filePath))
                       ?? throw new InvalidDataException("Les paramètres de fenêtre sont vides ou invalides.");

        if (!double.IsFinite(settings.Left) ||
            !double.IsFinite(settings.Top) ||
            !double.IsFinite(settings.Width) ||
            !double.IsFinite(settings.Height) ||
            settings.Width <= 0 ||
            settings.Height <= 0 ||
            settings.State is not (WindowState.Normal or WindowState.Maximized))
        {
            throw new InvalidDataException("Les paramètres de fenêtre contiennent des valeurs invalides.");
        }

        return settings;
    }

    public void Save(WindowSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        File.WriteAllText(_filePath, JsonSerializer.Serialize(settings, JsonOptions));
    }
}
