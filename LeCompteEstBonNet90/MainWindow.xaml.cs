using System.Globalization;
using System.IO;
using System.Diagnostics;
using System.Text.Json;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace LeCompteEstBonNet90;

public partial class MainWindow : Window
{
    private static readonly IReadOnlyDictionary<string, CultureInfo> LanguageCultures =
        new Dictionary<string, CultureInfo>(StringComparer.Ordinal)
        {
            ["fr"] = CultureInfo.GetCultureInfo("fr-FR"),
            ["en"] = CultureInfo.GetCultureInfo("en-US"),
            ["es"] = CultureInfo.GetCultureInfo("es-ES"),
            ["de"] = CultureInfo.GetCultureInfo("de-DE")
        };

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
    private CultureInfo _currentCulture = CultureInfo.GetCultureInfo("fr-FR");
    private string _languageCode = "fr";
    private string? _feedbackKey;
    private object?[] _feedbackArguments = [];
    private bool _usingDefaultPlayerName = true;
    private bool _updatingPlayerName;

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
                FormatText("settingsLoadError", exception.Message),
                Text("settingsLoadTitle"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        TimerEnabledCheckBox.Checked += TimerEnabledCheckBox_Changed;
        TimerEnabledCheckBox.Unchecked += TimerEnabledCheckBox_Changed;
        ThemeComboBox.SelectionChanged += ThemeComboBox_SelectionChanged;
        LanguageComboBox.SelectionChanged += LanguageComboBox_SelectionChanged;
        PlayerNameTextBox.TextChanged += PlayerNameTextBox_TextChanged;
        ApplyLanguage();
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
                FormatText("scoresLoadError", exception.Message),
                Text("scoresLoadTitle"),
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
        _usingDefaultPlayerName = string.IsNullOrWhiteSpace(settings.PlayerName) ||
                                  new[] { "Joueur", "Player", "Jugador", "Spieler" }
                                      .Contains(settings.PlayerName, StringComparer.OrdinalIgnoreCase);
        if (!_usingDefaultPlayerName)
        {
            PlayerNameTextBox.Text = settings.PlayerName!;
        }

        TimerEnabledCheckBox.IsChecked = settings.TimerEnabled ?? true;
        ThemeComboBox.SelectedIndex = settings.Theme == "Dark" ? 1 : 0;
        LanguageComboBox.SelectedIndex = settings.Language switch
        {
            "en" => 1,
            "es" => 2,
            "de" => 3,
            _ => 0
        };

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
                    PlayerName = _usingDefaultPlayerName ? null : PlayerNameTextBox.Text.Trim(),
                    TimerEnabled = TimerEnabledCheckBox.IsChecked == true,
                    Theme = ThemeComboBox.SelectedIndex == 1 ? "Dark" : "Light",
                    Language = _languageCode
                });
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            MessageBox.Show(
                FormatText("settingsSaveError", exception.Message),
                Text("settingsSaveTitle"),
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

    private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyLanguage();
        if (IsLoaded)
        {
            _windowSaveTimer.Stop();
            _windowSaveTimer.Start();
        }
    }

    private void PlayerNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_updatingPlayerName)
        {
            _usingDefaultPlayerName = false;
        }
    }

    private void ApplyLanguage()
    {
        _languageCode = (LanguageComboBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "fr";
        _currentCulture = LanguageCultures[_languageCode];
        Language = XmlLanguage.GetLanguage(_currentCulture.IetfLanguageTag);

        var version = GetType().Assembly.GetName().Version;
        Title = version is null
            ? Text("appName")
            : $"{Text("appName")} - v{version.Major}.{version.Minor}.{version.Build}";
        BrandTextBlock.Text = Text("brand");
        WelcomeTextBlock.Text = Text("welcome");
        LanguageLabelTextBlock.Text = Text("languageLabel");
        ThemeLabelTextBlock.Text = Text("themeLabel");
        ((ComboBoxItem)ThemeComboBox.Items[0]).Content = Text("themeLight");
        ((ComboBoxItem)ThemeComboBox.Items[1]).Content = Text("themeDark");
        PlayerNameLabelTextBlock.Text = Text("playerLabel");
        if (_usingDefaultPlayerName)
        {
            _updatingPlayerName = true;
            PlayerNameTextBox.Text = Text("defaultPlayer");
            _updatingPlayerName = false;
        }

        TargetLabelTextBlock.Text = Text("target");
        TimerEnabledCheckBox.Content = Text("enableTimer");
        NumbersLabelTextBlock.Text = Text("numbers");
        UndoButton.Content = Text("undo");
        HistoryHeadingTextBlock.Text = Text("historyTitle");
        ValidateButton.Content = Text("validateSolution");
        RulesTextBlock.Text = Text("rules");
        ChallengeHeadingTextBlock.Text = Text("challengeEyebrow");
        ChallengeTitleTextBlock.Text = Text("challengeTitle");
        HighScoreHeadingTextBlock.Text = Text("highScoreTitle");
        HighScoreSubtitleTextBlock.Text = Text("highScoreSubtitle");
        HighScoreEmptyTextBlock.Text = Text("highScoreEmpty");
        NewRoundButton.Content = _round?.HasFinished == true ? Text("replay") : Text("startRound");

        RefreshClockDisplay();
        RefreshRoundStatus();
        RefreshComputerSolutionDisplay();
        if (_round?.HasFinished == true)
        {
            RenderRoundResult();
        }

        UpdateSelectionText();
        RenderHistory();
        FeedbackTextBlock.Text = _feedbackKey is null
            ? string.Empty
            : FormatText(_feedbackKey, _feedbackArguments);
        RenderHighScores();
    }

    private void RefreshRoundStatus()
    {
        RoundStatusTextBlock.Text = _round switch
        {
            null => Text("roundIntro"),
            { ComputerSolution: null } => Text("computerPreparing"),
            { IsActive: true, TimerEnabled: true } => Text("timedPrompt"),
            { IsActive: true } => Text("trainingPrompt"),
            { HasFinished: true, WasTimedOut: true } => Text("timedOut"),
            { HasFinished: true } => Text("roundFinished"),
            _ => Text("roundIntro")
        };
    }

    private void RefreshComputerSolutionDisplay()
    {
        if (_round is null)
        {
            ComputerSolutionHeadingTextBlock.Text = Text("bestSolution");
            ComputerSolutionTextBlock.Text = Text("solutionInitial");
            return;
        }

        if (_round.ComputerSolution is null)
        {
            ComputerSolutionHeadingTextBlock.Text = Text("bestSolution");
            ComputerSolutionTextBlock.Text = Text("computerSearching");
            return;
        }

        if (!_round.HasFinished)
        {
            ComputerSolutionHeadingTextBlock.Text = Text("solutionFound");
            ComputerSolutionTextBlock.Text = FormatText(
                "computerFound",
                _round.ComputerSolveSeconds.ToString("0.00", _currentCulture));
            return;
        }

        var computerDistance = _round.ComputerSolution.DistanceTo(_round.Target);
        ComputerSolutionHeadingTextBlock.Text = Text(
            computerDistance == 0 ? "exactHeading" : "closestHeading");
        ComputerSolutionTextBlock.Text = computerDistance == 0
            ? FormatText(
                "exactSolution",
                Format(_round.ComputerSolution.Value),
                _round.ComputerSolution.Expression)
            : FormatText(
                "closestSolution",
                Format(_round.Target),
                Format(_round.ComputerSolution.Value),
                Format(computerDistance),
                _round.ComputerSolution.Expression);
    }

    private void RenderRoundResult()
    {
        if (_round is null || !_round.HasFinished)
        {
            ResultTextBlock.Text = string.Empty;
            return;
        }

        var outcome = GetRoundOutcome(_round);
        var resultKey = outcome.Points switch
        {
            10 => "playerWon",
            5 => "tie",
            _ => "computerWon"
        };
        ResultTextBlock.Text = FormatText(
            "playerResult",
            Text(resultKey),
            Format(outcome.PlayerAnswer.Value),
            Format(outcome.PlayerDistance));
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

    private string Text(string key) => UiText.Get(_languageCode, key);

    private string FormatText(string key, params object?[] arguments) =>
        string.Format(_currentCulture, Text(key), arguments);

    private void RefreshClockDisplay()
    {
        var timerEnabled = _round is { IsActive: true } activeRound
            ? activeRound.TimerEnabled
            : TimerEnabledCheckBox.IsChecked == true;
        TimerHeadingTextBlock.Text = Text(timerEnabled ? "timerRemaining" : "trainingMode");
        TimerTextBlock.Text = !timerEnabled
            ? "∞"
            : _round is { } round
                ? TimeSpan.FromSeconds(Math.Max(0, round.SecondsRemaining))
                    .ToString(@"mm\:ss", _currentCulture)
                : "01:00";
    }

    private async void NewRoundButton_Click(object sender, RoutedEventArgs e)
    {
        var playerName = PlayerNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(playerName))
        {
            ShowFeedback("nameRequired");
            PlayerNameTextBox.Focus();
            return;
        }

        _timer.Stop();
        NewRoundButton.IsEnabled = false;
        ClearFeedback();
        ResultTextBlock.Text = string.Empty;
        NewRoundButton.Content = Text("startRound");

        var (target, tiles) = GameEngine.CreateRound();
        var round = new RoundState(target, tiles);
        round.TimerEnabled = TimerEnabledCheckBox.IsChecked == true;
        _round = round;
        TimerEnabledCheckBox.IsEnabled = false;
        TargetTextBlock.Text = target.ToString(_currentCulture);
        RefreshClockDisplay();
        RefreshRoundStatus();
        RefreshComputerSolutionDisplay();
        UpdateSelectionText();
        RenderHistory();
        RenderNumbers();
        SetInputEnabled(false);
        UndoButton.IsEnabled = false;
        ValidateButton.IsEnabled = false;

        var solutionStopwatch = Stopwatch.StartNew();
        round.ComputerSolution = await Task.Run(
            () => GameEngine.FindBestSolution(round.Target, round.Tiles));
        solutionStopwatch.Stop();
        round.ComputerSolveSeconds = solutionStopwatch.Elapsed.TotalSeconds;

        round.IsActive = true;
        RefreshRoundStatus();
        RefreshComputerSolutionDisplay();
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

        ClearFeedback();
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
            ShowFeedback("selectTwo");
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
            ShowFeedback(operation switch
            {
                "-" => "positiveSubtraction",
                "/" => "exactDivision",
                _ => "numberTooLarge"
            });
            return;
        }

        var resultTile = new NumberTile(round.NextTileId++, result);
        var insertionIndex = Math.Min(leftIndex, rightIndex);
        round.UndoSteps.Push(new UndoStep(
            leftTile,
            rightTile,
            resultTile.Id,
            leftIndex,
            rightIndex));

        round.Tiles.RemoveAt(Math.Max(leftIndex, rightIndex));
        round.Tiles.RemoveAt(insertionIndex);
        round.Tiles.Insert(insertionIndex, resultTile);
        round.SelectedTileIds.Clear();
        round.History.Add(new OperationHistory(leftTile.Value, operation, rightTile.Value, result));
        ClearFeedback();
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
        ClearFeedback();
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
        NewRoundButton.Content = Text("replay");
        round.HasFinished = true;
        round.WasTimedOut = timedOut;
        if (timedOut)
        {
            round.SecondsRemaining = 0;
        }

        RefreshClockDisplay();

        RefreshRoundStatus();
        RefreshComputerSolutionDisplay();
        ClearFeedback();
        var outcome = GetRoundOutcome(round);
        RenderRoundResult();

        if (outcome.Points > 0)
        {
            try
            {
                _highScores = _highScoreStore.AddScore(
                    _highScores,
                    PlayerNameTextBox.Text.Trim(),
                    outcome.Points);
                RenderHighScores();
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or JsonException)
            {
                MessageBox.Show(
                    FormatText("scoreSaveError", exception.Message),
                    Text("scoreSaveTitle"),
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
                Text = FormatText("tileNumber", index + 1),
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
            ? string.Join(
                Environment.NewLine,
                round.History.Select(operation =>
                    $"{Format(operation.LeftValue)} {GetOperationSymbol(operation.Operation)} " +
                    $"{Format(operation.RightValue)} = {Format(operation.Result)}"))
            : Text("historyEmpty");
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
                Text = (index + 1).ToString("00", _currentCulture),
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
                Text = entry.PlayedAt.ToString("d", _currentCulture),
                FontSize = 10,
                Margin = new Thickness(0, 2, 0, 0)
            };
            playedDate.SetResourceReference(TextBlock.ForegroundProperty, "HighScoreMutedBrush");
            playerDetails.Children.Add(playedDate);
            Grid.SetColumn(playerDetails, 1);
            row.Children.Add(playerDetails);

            var score = new TextBlock
            {
                Text = FormatText("points", entry.Score),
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
            SelectionTextBlock.Text = Text("selectNumbers");
            return;
        }

        var selectedValues = round.SelectedTileIds
            .Select(id => round.Tiles.FirstOrDefault(tile => tile.Id == id)?.Value)
            .Where(value => value.HasValue)
            .Select(value => Format(value!.Value))
            .ToArray();
        SelectionTextBlock.Text = selectedValues.Length switch
        {
            0 => Text("selectNumbers"),
            1 => FormatText("selectionOne", selectedValues[0]),
            _ => FormatText("selectionTwo", selectedValues[0], selectedValues[1])
        };
    }

    private void ShowFeedback(string key, params object?[] arguments)
    {
        _feedbackKey = key;
        _feedbackArguments = arguments;
        FeedbackTextBlock.Text = FormatText(key, arguments);
    }

    private void ClearFeedback()
    {
        _feedbackKey = null;
        _feedbackArguments = [];
        FeedbackTextBlock.Text = string.Empty;
    }

    private static (int Points, NumberTile PlayerAnswer, long PlayerDistance, long ComputerDistance)
        GetRoundOutcome(RoundState round)
    {
        var computerSolution = round.ComputerSolution
                               ?? throw new InvalidOperationException("L’ordinateur n’a pas calculé de solution.");
        var playerAnswer = round.Tiles
            .OrderBy(tile => Math.Abs(tile.Value - round.Target))
            .First();
        var playerDistance = Math.Abs(playerAnswer.Value - round.Target);
        var computerDistance = computerSolution.DistanceTo(round.Target);
        var points = playerDistance < computerDistance ? 10 :
            playerDistance == computerDistance ? 5 : 0;
        return (points, playerAnswer, playerDistance, computerDistance);
    }

    private static string GetOperationSymbol(string operation) => operation switch
    {
        "*" => "×",
        "/" => "÷",
        "-" => "−",
        _ => "+"
    };

    private string Format(long value) => value.ToString("N0", _currentCulture);

    private sealed class RoundState(int target, List<NumberTile> tiles)
    {
        public int Target { get; } = target;
        public List<NumberTile> Tiles { get; } = tiles;
        public List<int> SelectedTileIds { get; } = [];
        public Stack<UndoStep> UndoSteps { get; } = new();
        public List<OperationHistory> History { get; } = [];
        public int NextTileId { get; set; } = tiles.Max(tile => tile.Id) + 1;
        public int SecondsRemaining { get; set; } = 60;
        public bool IsActive { get; set; }
        public bool HasFinished { get; set; }
        public bool WasTimedOut { get; set; }
        public bool TimerEnabled { get; set; } = true;
        public double ComputerSolveSeconds { get; set; }
        public ComputerSolution? ComputerSolution { get; set; }
    }

    private sealed record OperationHistory(long LeftValue, string Operation, long RightValue, long Result);

    private sealed record UndoStep(
        NumberTile LeftTile,
        NumberTile RightTile,
        int ResultTileId,
        int LeftIndex,
        int RightIndex);
}
