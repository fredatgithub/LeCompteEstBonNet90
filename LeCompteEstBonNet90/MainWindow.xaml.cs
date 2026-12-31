using System.Globalization;
using System.IO;
using System.Diagnostics;
using System.Text.Json;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace LeCompteEstBonNet90;

public partial class MainWindow : Window
{
    private static readonly CultureInfo FrenchCulture = CultureInfo.GetCultureInfo("fr-FR");
    private static readonly Dictionary<string, Color> DarkThemePalette = new()
    {
        ["WindowBackgroundBrush"] = Color.FromRgb(18, 24, 34),
        ["SurfaceBrush"] = Color.FromRgb(28, 37, 50),
        ["HistoryBackgroundBrush"] = Color.FromRgb(36, 46, 61),
        ["DarkPanelBrush"] = Color.FromRgb(16, 27, 44),
        ["InsetPanelBrush"] = Color.FromRgb(36, 53, 76),
        ["HeadingTextBrush"] = Color.FromRgb(241, 245, 249),
        ["BodyTextBrush"] = Color.FromRgb(199, 210, 224),
        ["MutedTextBrush"] = Color.FromRgb(166, 180, 199),
        ["HighScoreMutedBrush"] = Color.FromRgb(153, 168, 188),
        ["BorderBrush"] = Color.FromRgb(54, 69, 88),
        ["AccentBrush"] = Color.FromRgb(49, 179, 159),
        ["AccentSoftBrush"] = Color.FromRgb(28, 57, 54),
        ["AccentTextBrush"] = Color.FromRgb(187, 225, 215),
        ["TimerBackgroundBrush"] = Color.FromRgb(66, 55, 36),
        ["TimerTextBrush"] = Color.FromRgb(255, 214, 145),
        ["HistoryTextBrush"] = Color.FromRgb(203, 213, 225),
        ["ErrorTextBrush"] = Color.FromRgb(255, 144, 144),
        ["DarkPanelMutedTextBrush"] = Color.FromRgb(177, 194, 215),
        ["InsetMutedTextBrush"] = Color.FromRgb(202, 215, 232),
        ["ResultTextBrush"] = Color.FromRgb(185, 230, 220),
        ["SecondaryButtonBackgroundBrush"] = Color.FromRgb(51, 66, 86),
        ["SecondaryButtonTextBrush"] = Color.FromRgb(241, 245, 249),
        ["HighScoreAccentBrush"] = Color.FromRgb(72, 198, 178)
    };

    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _windowSaveTimer;
    private readonly Dictionary<string, Brush> _lightThemeBrushes = [];
    private readonly HighScoreStore _highScoreStore = new();
    private readonly WindowSettingsStore _windowSettingsStore = new();
    private List<HighScoreEntry> _highScores = [];
    private RoundState? _round;

    public MainWindow()
    {
        InitializeComponent();

        foreach (var key in DarkThemePalette.Keys)
        {
            _lightThemeBrushes.Add(key, (Brush)Resources[key]);
        }

        var version = GetType().Assembly.GetName().Version;
        if (version is not null)
        {
            Title = $"Le compte est bon - v{version.Major}.{version.Minor}.{version.Build}";
        }

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += Timer_Tick;

        _windowSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _windowSaveTimer.Tick += WindowSaveTimer_Tick;

        try
        {
            var settings = _windowSettingsStore.Load();
            if (settings is not null)
            {
                RestoreWindowSettings(settings);
            }
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            MessageBox.Show(
                $"Les préférences de fenêtre et le prénom n’ont pas pu être restaurés : {exception.Message}",
                "Paramètres de fenêtre indisponibles",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        TimerEnabledCheckBox.Checked += TimerEnabledCheckBox_Changed;
        TimerEnabledCheckBox.Unchecked += TimerEnabledCheckBox_Changed;
        ThemeComboBox.SelectionChanged += ThemeComboBox_SelectionChanged;
        ApplyTheme(ThemeComboBox.SelectedIndex == 1);
        RefreshClockDisplay();

        LocationChanged += WindowPlacementChanged;
        SizeChanged += WindowPlacementChanged;
        StateChanged += WindowPlacementChanged;
        Closing += MainWindow_Closing;

        try
        {
            _highScores = _highScoreStore.Load();
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            MessageBox.Show(
                $"Le classement n’a pas pu être chargé : {exception.Message}",
                "Classement indisponible",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        RenderHighScores();
        SetInputEnabled(false);
        UndoButton.IsEnabled = false;
        ValidateButton.IsEnabled = false;
    }

    private void RestoreWindowSettings(WindowSettings settings)
    {
        PlayerNameTextBox.Text = settings.PlayerName ?? "Joueur";
        TimerEnabledCheckBox.IsChecked = settings.TimerEnabled ?? true;
        ThemeComboBox.SelectedIndex = settings.Theme == "Dark" ? 1 : 0;

        var virtualLeft = SystemParameters.VirtualScreenLeft;
        var virtualTop = SystemParameters.VirtualScreenTop;
        var virtualWidth = SystemParameters.VirtualScreenWidth;
        var virtualHeight = SystemParameters.VirtualScreenHeight;
        if (virtualWidth <= 0 || virtualHeight <= 0)
        {
            return;
        }

        var width = Math.Clamp(settings.Width, MinWidth, Math.Max(MinWidth, virtualWidth));
        var height = Math.Clamp(settings.Height, MinHeight, Math.Max(MinHeight, virtualHeight));
        var visibleWidth = Math.Min(100, width);
        var visibleHeight = Math.Min(100, height);
        var left = Math.Clamp(
            settings.Left,
            virtualLeft - width + visibleWidth,
            virtualLeft + virtualWidth - visibleWidth);
        var top = Math.Clamp(
            settings.Top,
            virtualTop - height + visibleHeight,
            virtualTop + virtualHeight - visibleHeight);

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = left;
        Top = top;
        Width = width;
        Height = height;
        WindowState = settings.State;
    }

    private void WindowPlacementChanged(object? sender, EventArgs e)
    {
        if (IsLoaded)
        {
            _windowSaveTimer.Stop();
            _windowSaveTimer.Start();
        }
    }

    private void WindowSaveTimer_Tick(object? sender, EventArgs e)
    {
        _windowSaveTimer.Stop();
        SaveWindowSettings();
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        _windowSaveTimer.Stop();
        SaveWindowSettings();
    }

    private void SaveWindowSettings()
    {
        var bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;
        if (bounds.IsEmpty)
        {
            bounds = new Rect(Left, Top, Width, Height);
        }

        var state = WindowState == WindowState.Maximized
            ? WindowState.Maximized
            : WindowState.Normal;
        try
        {
            _windowSettingsStore.Save(
                new WindowSettings(bounds.Left, bounds.Top, bounds.Width, bounds.Height, state)
                {
                    PlayerName = PlayerNameTextBox.Text.Trim(),
                    TimerEnabled = TimerEnabledCheckBox.IsChecked == true,
                    Theme = ThemeComboBox.SelectedIndex == 1 ? "Dark" : "Light"
                });
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            MessageBox.Show(
                $"Les préférences de l’application n’ont pas pu être enregistrées : {exception.Message}",
                "Enregistrement des préférences impossible",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void TimerEnabledCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        RefreshClockDisplay();
        if (IsLoaded)
        {
            _windowSaveTimer.Stop();
            _windowSaveTimer.Start();
        }
    }

    private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyTheme(ThemeComboBox.SelectedIndex == 1);
        if (IsLoaded)
        {
            _windowSaveTimer.Stop();
            _windowSaveTimer.Start();
        }
    }

    private void ApplyTheme(bool useDarkTheme)
    {
        foreach (var (key, darkColor) in DarkThemePalette)
        {
            Resources[key] = useDarkTheme
                ? new SolidColorBrush(darkColor)
                : _lightThemeBrushes[key];
        }

        RenderNumbers();
        RenderHighScores();
    }

    private void RefreshClockDisplay()
    {
        var timerEnabled = _round is { IsActive: true } activeRound
            ? activeRound.TimerEnabled
            : TimerEnabledCheckBox.IsChecked == true;
        TimerHeadingTextBlock.Text = timerEnabled ? "TEMPS RESTANT" : "MODE ENTRAÎNEMENT";
        TimerTextBlock.Text = !timerEnabled
            ? "∞"
            : _round is { } round
                ? TimeSpan.FromSeconds(Math.Max(0, round.SecondsRemaining)).ToString(@"mm\:ss")
                : "01:00";
    }

    private async void NewRoundButton_Click(object sender, RoutedEventArgs e)
    {
        var playerName = PlayerNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(playerName))
        {
            FeedbackTextBlock.Text = "Saisissez votre prénom avant de commencer.";
            PlayerNameTextBox.Focus();
            return;
        }

        _timer.Stop();
        NewRoundButton.IsEnabled = false;
        FeedbackTextBlock.Text = string.Empty;
        ResultTextBlock.Text = string.Empty;
        ComputerSolutionHeadingTextBlock.Text = "MEILLEURE SOLUTION";
        ComputerSolutionTextBlock.Text = "L’ordinateur cherche la meilleure solution…";

        var (target, tiles) = GameEngine.CreateRound();
        var round = new RoundState(target, tiles);
        round.TimerEnabled = TimerEnabledCheckBox.IsChecked == true;
        _round = round;
        TimerEnabledCheckBox.IsEnabled = false;
        TargetTextBlock.Text = target.ToString(FrenchCulture);
        RefreshClockDisplay();
        RoundStatusTextBlock.Text = "L’ordinateur prépare sa solution…";
        SelectionTextBlock.Text = "Sélectionnez deux nombres.";
        HistoryTextBlock.Text = "Les opérations apparaîtront ici.";
        RenderNumbers();
        SetInputEnabled(false);
        UndoButton.IsEnabled = false;
        ValidateButton.IsEnabled = false;

        var solutionStopwatch = Stopwatch.StartNew();
        round.ComputerSolution = await Task.Run(
            () => GameEngine.FindBestSolution(round.Target, round.Tiles));
        solutionStopwatch.Stop();
        ComputerSolutionHeadingTextBlock.Text = "SOLUTION TROUVÉE";
        ComputerSolutionTextBlock.Text =
            $"L’ordinateur a trouvé une solution en " +
            $"{solutionStopwatch.Elapsed.TotalSeconds.ToString("0.00", FrenchCulture)} seconde(s). " +
            "Validez votre solution pour afficher son résultat.";

        round.IsActive = true;
        RoundStatusTextBlock.Text = round.TimerEnabled
            ? "Vous avez 60 secondes. À vous de trouver le bon compte !"
            : "Mode entraînement : prenez le temps de trouver le bon compte !";
        SetInputEnabled(true);
        if (round.TimerEnabled)
        {
            _timer.Start();
        }
    }

    private void NumberTile_Click(object sender, RoutedEventArgs e)
    {
        if (_round is not { IsActive: true } round ||
            sender is not Button { Tag: int tileId })
        {
            return;
        }

        if (!round.SelectedTileIds.Remove(tileId))
        {
            if (round.SelectedTileIds.Count == 2)
            {
                round.SelectedTileIds.Clear();
            }

            round.SelectedTileIds.Add(tileId);
        }

        FeedbackTextBlock.Text = string.Empty;
        RenderNumbers();
        UpdateSelectionText();
    }

    private void OperationButton_Click(object sender, RoutedEventArgs e)
    {
        if (_round is not { IsActive: true } round)
        {
            return;
        }

        if (round.SelectedTileIds.Count != 2)
        {
            FeedbackTextBlock.Text = "Sélectionnez d’abord deux nombres.";
            return;
        }

        if (sender is not Button button || button.Tag is not string operation)
        {
            return;
        }

        var selectedIds = round.SelectedTileIds.ToArray();
        var leftIndex = round.Tiles.FindIndex(tile => tile.Id == selectedIds[0]);
        var rightIndex = round.Tiles.FindIndex(tile => tile.Id == selectedIds[1]);
        if (leftIndex < 0 || rightIndex < 0)
        {
            round.SelectedTileIds.Clear();
            RenderNumbers();
            UpdateSelectionText();
            return;
        }

        var leftTile = round.Tiles[leftIndex];
        var rightTile = round.Tiles[rightIndex];
        if (!GameEngine.TryCalculate(leftTile.Value, rightTile.Value, operation, out var result))
        {
            FeedbackTextBlock.Text = operation switch
            {
                "-" => "La soustraction doit donner un résultat positif.",
                "/" => "La division doit tomber juste.",
                _ => "Ce calcul donne un nombre trop grand."
            };
            return;
        }

        var resultTile = new NumberTile(round.NextTileId++, result);
        var insertionIndex = Math.Min(leftIndex, rightIndex);
        round.UndoSteps.Push(new UndoStep(
            leftTile,
            rightTile,
            resultTile.Id,
            leftIndex,
            rightIndex,
            $"{Format(leftTile.Value)} {GetOperationSymbol(operation)} {Format(rightTile.Value)} = {Format(result)}"));

        round.Tiles.RemoveAt(Math.Max(leftIndex, rightIndex));
        round.Tiles.RemoveAt(insertionIndex);
        round.Tiles.Insert(insertionIndex, resultTile);
        round.SelectedTileIds.Clear();
        round.History.Add(round.UndoSteps.Peek().Description);
        FeedbackTextBlock.Text = string.Empty;
        RenderNumbers();
        RenderHistory();
        UpdateSelectionText();
        UndoButton.IsEnabled = round.UndoSteps.Count > 0;
    }

    private void UndoButton_Click(object sender, RoutedEventArgs e)
    {
        if (_round is not { IsActive: true } round || round.UndoSteps.Count == 0)
        {
            return;
        }

        var step = round.UndoSteps.Pop();
        var resultIndex = round.Tiles.FindIndex(tile => tile.Id == step.ResultTileId);
        if (resultIndex >= 0)
        {
            round.Tiles.RemoveAt(resultIndex);
        }

        var firstTile = step.LeftIndex < step.RightIndex ? step.LeftTile : step.RightTile;
        var secondTile = step.LeftIndex < step.RightIndex ? step.RightTile : step.LeftTile;
        var firstIndex = Math.Min(step.LeftIndex, step.RightIndex);
        var secondIndex = Math.Max(step.LeftIndex, step.RightIndex);
        round.Tiles.Insert(firstIndex, firstTile);
        round.Tiles.Insert(secondIndex, secondTile);
        round.History.RemoveAt(round.History.Count - 1);
        round.SelectedTileIds.Clear();
        FeedbackTextBlock.Text = string.Empty;
        RenderNumbers();
        RenderHistory();
        UpdateSelectionText();
        UndoButton.IsEnabled = round.UndoSteps.Count > 0;
    }

    private void ValidateButton_Click(object sender, RoutedEventArgs e)
    {
        if (_round is { IsActive: true })
        {
            FinishRound(timedOut: false);
        }
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (_round is not { IsActive: true, TimerEnabled: true } round)
        {
            return;
        }

        round.SecondsRemaining--;
        RefreshClockDisplay();
        if (round.SecondsRemaining <= 0)
        {
            FinishRound(timedOut: true);
        }
    }

    private void FinishRound(bool timedOut)
    {
        if (_round is not { IsActive: true } round || round.ComputerSolution is null)
        {
            return;
        }

        _timer.Stop();
        round.IsActive = false;
        SetInputEnabled(false);
        UndoButton.IsEnabled = false;
        ValidateButton.IsEnabled = false;
        TimerEnabledCheckBox.IsEnabled = true;
        NewRoundButton.IsEnabled = true;
        NewRoundButton.Content = "Rejouer";
        if (timedOut)
        {
            round.SecondsRemaining = 0;
        }

        RefreshClockDisplay();

        var playerAnswer = round.Tiles
            .OrderBy(tile => Math.Abs(tile.Value - round.Target))
            .First();
        var playerDistance = Math.Abs(playerAnswer.Value - round.Target);
        var computerDistance = round.ComputerSolution.DistanceTo(round.Target);
        var points = playerDistance < computerDistance ? 10 :
            playerDistance == computerDistance ? 5 : 0;
        var resultMessage = points switch
        {
            10 => "Bravo, vous battez l’ordinateur : +10 points !",
            5 => "Égalité avec l’ordinateur : +5 points.",
            _ => "L’ordinateur remporte cette manche. Retentez votre chance !"
        };

        RoundStatusTextBlock.Text = timedOut
            ? "Temps écoulé ! Voici les résultats de la manche."
            : "Manche terminée. Voici les résultats.";
        ResultTextBlock.Text =
            $"{resultMessage}\nVotre résultat : {Format(playerAnswer.Value)} " +
            $"(écart de {Format(playerDistance)}).";
        ComputerSolutionHeadingTextBlock.Text = computerDistance == 0
            ? "COMPTE EXACT"
            : "NOMBRE LE PLUS PROCHE";
        ComputerSolutionTextBlock.Text = computerDistance == 0
            ? $"{Format(round.ComputerSolution.Value)} : {round.ComputerSolution.Expression}"
            : $"Cible impossible à atteindre. Le nombre le plus proche est " +
              $"{Format(round.ComputerSolution.Value)} (écart de {Format(computerDistance)}).\n" +
              round.ComputerSolution.Expression;
        FeedbackTextBlock.Text = string.Empty;

        if (points > 0)
        {
            try
            {
                _highScores = _highScoreStore.AddScore(_highScores, PlayerNameTextBox.Text.Trim(), points);
                RenderHighScores();
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or JsonException)
            {
                MessageBox.Show(
                    $"Votre score n’a pas pu être enregistré : {exception.Message}",
                    "Enregistrement impossible",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
    }

    private void RenderNumbers()
    {
        NumberTilesPanel.Children.Clear();
        if (_round is not { } round)
        {
            return;
        }

        for (var index = 0; index < round.Tiles.Count; index++)
        {
            var tile = round.Tiles[index];
            var isSelected = round.SelectedTileIds.Contains(tile.Id);
            var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var tileLabel = new TextBlock
            {
                Text = $"NOMBRE {index + 1}",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            tileLabel.SetResourceReference(TextBlock.ForegroundProperty, "MutedTextBrush");
            content.Children.Add(tileLabel);

            var tileValue = new TextBlock
            {
                Text = Format(tile.Value),
                FontSize = 26,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            tileValue.SetResourceReference(TextBlock.ForegroundProperty, "HeadingTextBrush");
            content.Children.Add(tileValue);

            var tileButton = new Button
            {
                Content = content,
                Tag = tile.Id,
                Style = (Style)FindResource("NumberTileButton"),
                IsEnabled = round.IsActive
            };
            tileButton.SetResourceReference(
                Control.BorderBrushProperty,
                isSelected ? "AccentBrush" : "BorderBrush");
            tileButton.SetResourceReference(
                Control.BackgroundProperty,
                isSelected ? "AccentSoftBrush" : "SurfaceBrush");
            tileButton.Click += NumberTile_Click;
            NumberTilesPanel.Children.Add(tileButton);
        }
    }

    private void RenderHistory()
    {
        HistoryTextBlock.Text = _round is { History.Count: > 0 } round
            ? string.Join(Environment.NewLine, round.History)
            : "Les opérations apparaîtront ici.";
    }

    private void RenderHighScores()
    {
        HighScoresPanel.Children.Clear();
        HighScoreEmptyTextBlock.Visibility = _highScores.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        foreach (var (entry, index) in _highScores.Take(5).Select((entry, index) => (entry, index)))
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var rank = new TextBlock
            {
                Text = (index + 1).ToString("00", FrenchCulture),
                FontWeight = FontWeights.Bold,
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center
            };
            rank.SetResourceReference(
                TextBlock.ForegroundProperty,
                index == 0 ? "HighScoreAccentBrush" : "HighScoreMutedBrush");
            Grid.SetColumn(rank, 0);
            row.Children.Add(rank);

            var playerDetails = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var playerName = new TextBlock
            {
                Text = entry.Name,
                FontWeight = FontWeights.SemiBold,
                FontSize = 14
            };
            playerName.SetResourceReference(TextBlock.ForegroundProperty, "HeadingTextBrush");
            playerDetails.Children.Add(playerName);

            var playedDate = new TextBlock
            {
                Text = entry.PlayedAt.ToString("dd/MM/yyyy", FrenchCulture),
                FontSize = 10,
                Margin = new Thickness(0, 2, 0, 0)
            };
            playedDate.SetResourceReference(TextBlock.ForegroundProperty, "HighScoreMutedBrush");
            playerDetails.Children.Add(playedDate);
            Grid.SetColumn(playerDetails, 1);
            row.Children.Add(playerDetails);

            var score = new TextBlock
            {
                Text = $"{entry.Score} pts",
                FontWeight = FontWeights.Bold,
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center
            };
            score.SetResourceReference(TextBlock.ForegroundProperty, "HeadingTextBrush");
            Grid.SetColumn(score, 2);
            row.Children.Add(score);
            HighScoresPanel.Children.Add(row);
        }
    }

    private void SetInputEnabled(bool isEnabled)
    {
        AddButton.IsEnabled = isEnabled;
        SubtractButton.IsEnabled = isEnabled;
        MultiplyButton.IsEnabled = isEnabled;
        DivideButton.IsEnabled = isEnabled;
        ValidateButton.IsEnabled = isEnabled;
        UndoButton.IsEnabled = isEnabled && _round?.UndoSteps.Count > 0;
        foreach (var tileButton in NumberTilesPanel.Children.OfType<Button>())
        {
            tileButton.IsEnabled = isEnabled;
        }
    }

    private void UpdateSelectionText()
    {
        if (_round is not { } round || round.SelectedTileIds.Count == 0)
        {
            SelectionTextBlock.Text = "Sélectionnez deux nombres.";
            return;
        }

        var selectedValues = round.SelectedTileIds
            .Select(id => round.Tiles.FirstOrDefault(tile => tile.Id == id)?.Value)
            .Where(value => value.HasValue)
            .Select(value => Format(value!.Value));
        SelectionTextBlock.Text = $"{string.Join(" et ", selectedValues)} sélectionné(s)";
    }

    private static string GetOperationSymbol(string operation) => operation switch
    {
        "*" => "×",
        "/" => "÷",
        "-" => "−",
        _ => "+"
    };

    private static string Format(long value) => value.ToString("N0", FrenchCulture);

    private sealed class RoundState(int target, List<NumberTile> tiles)
    {
        public int Target { get; } = target;
        public List<NumberTile> Tiles { get; } = tiles;
        public List<int> SelectedTileIds { get; } = [];
        public Stack<UndoStep> UndoSteps { get; } = new();
        public List<string> History { get; } = [];
        public int NextTileId { get; set; } = tiles.Max(tile => tile.Id) + 1;
        public int SecondsRemaining { get; set; } = 60;
        public bool IsActive { get; set; }
        public bool TimerEnabled { get; set; } = true;
        public ComputerSolution? ComputerSolution { get; set; }
    }

    private sealed record UndoStep(
        NumberTile LeftTile,
        NumberTile RightTile,
        int ResultTileId,
        int LeftIndex,
        int RightIndex,
        string Description);
}
