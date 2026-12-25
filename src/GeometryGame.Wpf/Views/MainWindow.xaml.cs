using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using GeometryGame.Core.Abstractions;
using GeometryGame.Core.Models;
using GeometryGame.Core.Operations;
using GeometryGame.Core.Services;
using GeometryGame.Wpf.Controls;
using GeometryGame.Wpf.Themes;
using Microsoft.Win32;

namespace GeometryGame.Wpf.Views;

public partial class MainWindow : Window
{
    private readonly IShapeRepository _repository;
    private readonly ISettingsStore _settingsStore;
    private readonly IAppStateStore _stateStore;
    private readonly GameEngine _engine;
    private readonly DispatcherTimer _roundTimer;
    private readonly List<Button> _optionButtons = [];

    private ThemePalette _palette;
    private Brush _shapeFillBrush;
    private string _activeMode = "game";
    private bool _awaitingNextRound;
    private bool _suppressSelectionChanged;

    public MainWindow(
        IShapeRepository repository,
        ISettingsStore settingsStore,
        GuiLaunchOptions? launchOptions = null)
    {
        InitializeComponent();

        _repository = repository;
        _settingsStore = settingsStore;
        _stateStore = new JsonAppStateStore();
        _engine = new GameEngine(_repository, _settingsStore);

        if (launchOptions is not null)
        {
            var s = _engine.Settings.Clone();
            if (launchOptions.Difficulty.HasValue) s.Difficulty = launchOptions.Difficulty.Value;
            if (launchOptions.OperationMode.HasValue) s.OperationMode = launchOptions.OperationMode.Value;
            if (launchOptions.Theme.HasValue) s.Theme = launchOptions.Theme.Value;
            if (launchOptions.Rounds.HasValue) s.TotalRounds = launchOptions.Rounds.Value;
            _engine.UpdateSettings(s);
        }

        _palette = ThemePalette.ForTheme(_engine.Settings.Theme);
        _shapeFillBrush = ThemePalette.GetShapeFillBrush(_engine.Settings.ShapeColor);

        _roundTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _roundTimer.Tick += (_, _) => _engine.TickSecond();

        _engine.QuestionChanged += Engine_QuestionChanged;
        _engine.AnswerEvaluated += Engine_AnswerEvaluated;
        _engine.TimerTicked += Engine_TimerTicked;
        _engine.SessionFinished += Engine_SessionFinished;

        PopulateSettingsControls();
        ApplyTheme();
        RefreshShapeLibrary();

        // Открываем редактор с эталонной фигурой из задания (0b_0011_1111_1111_0000).
        LoadShapeIntoEditor(new GeometryShape(0b_0011_1111_1111_0000), "Скошенный угол (из задания)");

        if (!string.IsNullOrWhiteSpace(launchOptions?.LoadStatePath))
        {
            TryRestoreStateFromPath(launchOptions.LoadStatePath);
        }
        else
        {
            SwitchMode(launchOptions?.InitialMode ?? "game");
            StartGame();
        }
    }

    private void StartGame()
    {
        _awaitingNextRound = false;
        NextRoundButton.IsEnabled = false;
        GameStatusText.Text = "Выберите правильную фигуру мышью или клавишей 1..9";
        _roundTimer.Start();
        _engine.StartNewSession();
    }

    private void SwitchMode(string mode)
    {
        _activeMode = mode.ToLowerInvariant();
        GamePanel.Visibility = Visibility.Collapsed;
        EditorPanel.Visibility = Visibility.Collapsed;
        SettingsCard.Visibility = Visibility.Collapsed;

        switch (_activeMode)
        {
            case "editor":
                EditorPanel.Visibility = Visibility.Visible;
                RefreshShapeLibrary();
                break;
            case "settings":
                PopulateSettingsControls();
                SettingsCard.Visibility = Visibility.Visible;
                break;
            default:
                GamePanel.Visibility = Visibility.Visible;
                break;
        }
    }

    private void Engine_QuestionChanged(object? sender, GameQuestion q)
    {
        _awaitingNextRound = false;
        NextRoundButton.IsEnabled = false;
        RoundText.Text = $"Уровень {_engine.CurrentRound} из {_engine.TotalRounds}";
        ScoreText.Text = $"Очки: {_engine.Score}";
        StreakText.Text = $"Серия: {_engine.CurrentStreak}";
        PromptTextBlock.Text = q.PromptText;
        BinaryHintTextBlock.Text = q.FormulaText;
        BinaryHintTextBlock.Visibility = _engine.Settings.ShowBinaryHintInGame
            ? Visibility.Visible
            : Visibility.Collapsed;
        GameStatusText.Text = $"Выберите правильную фигуру (клавиши 1..{q.Options.Count})";

        RenderExpression(q);
        RenderOptions(q);
    }

    private void Engine_TimerTicked(object? sender, int seconds)
    {
        var ts = TimeSpan.FromSeconds(Math.Max(0, seconds));
        TimerText.Text = $"⏱ {ts:mm\\:ss}";
        TimerPill.Background = seconds <= 10
            ? new SolidColorBrush(Color.FromRgb(185, 28, 28))
            : _palette.HudPillBackground;
    }

    private void Engine_AnswerEvaluated(object? sender, RoundEvaluationResult res)
    {
        _awaitingNextRound = true;
        NextRoundButton.IsEnabled = true;
        ScoreText.Text = $"Очки: {res.TotalScore}";
        StreakText.Text = $"Серия: {res.CurrentStreak}";

        for (int i = 0; i < _optionButtons.Count; i++)
        {
            var btn = _optionButtons[i];
            btn.IsHitTestVisible = false;
            btn.Focusable = false;
            if (i == res.CorrectOptionIndex)
            {
                btn.BorderBrush = new SolidColorBrush(Color.FromRgb(22, 163, 74));
                btn.BorderThickness = new Thickness(4);
                btn.Background = new SolidColorBrush(Color.FromRgb(187, 247, 208));
            }
            else if (i == res.SelectedOptionIndex && !res.IsCorrect)
            {
                btn.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 38, 38));
                btn.BorderThickness = new Thickness(4);
                btn.Background = new SolidColorBrush(Color.FromRgb(254, 202, 202));
            }
        }

        if (res.IsTimeout)
        {
            GameStatusText.Text = $"Время вышло! Правильный вариант: №{res.CorrectOptionIndex + 1}. Нажмите Enter.";
            PlayFeedbackSound(false);
        }
        else if (res.IsCorrect)
        {
            GameStatusText.Text = $"Верно! +{res.PointsAwarded} очков (за {res.ElapsedSeconds:F1} с). Нажмите Enter.";
            PlayFeedbackSound(true);
        }
        else
        {
            GameStatusText.Text = $"Неверно. Правильный вариант: №{res.CorrectOptionIndex + 1}. Нажмите Enter.";
            PlayFeedbackSound(false);
        }
    }

    private void Engine_SessionFinished(object? sender, GameSessionSummary summary)
    {
        _roundTimer.Stop();
        _awaitingNextRound = false;
        NextRoundButton.IsEnabled = false;

        string recordNote = summary.IsNewHighScore ? "\n\nНовый личный рекорд!" : "";
        MessageBox.Show(
            $"Партия завершена!\n\n" +
            $"Правильных ответов: {summary.CorrectAnswers} из {summary.TotalRounds} ({summary.AccuracyPercent}%)\n" +
            $"Ошибок: {summary.WrongAnswers}, Тайм-аутов: {summary.Timeouts}\n" +
            $"Лучшая серия: {summary.BestStreak}\n" +
            $"Итоговый счёт: {summary.FinalScore}\n" +
            $"Рекорд: {summary.HighScore}{recordNote}",
            "Итоги игры «Геометрия»",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        GameStatusText.Text = $"Финиш! Счёт: {summary.FinalScore} ({summary.AccuracyPercent}%). Нажмите «Новая игра».";
    }

    private void RenderExpression(GameQuestion q)
    {
        ExpressionStack.Children.Clear();
        for (int i = 0; i < q.Operands.Count; i++)
        {
            if (i > 0)
            {
                string sym = ShapeOperationRegistry.Get(q.Operations[i - 1]).Symbol;
                ExpressionStack.Children.Add(new TextBlock
                {
                    Text = sym,
                    FontSize = 34,
                    FontWeight = FontWeights.Bold,
                    Foreground = _palette.PrimaryText,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(14, 0, 14, 0)
                });
            }

            ExpressionStack.Children.Add(CreateTileBorder(q.Operands[i].Mask, 92));
        }

        ExpressionStack.Children.Add(new TextBlock
        {
            Text = "=",
            FontSize = 34,
            FontWeight = FontWeights.Bold,
            Foreground = _palette.PrimaryText,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(14, 0, 14, 0)
        });

        ExpressionStack.Children.Add(new Border
        {
            Width = 92,
            Height = 92,
            CornerRadius = new CornerRadius(12),
            Background = _palette.EmptySegmentBrush,
            BorderBrush = _palette.CardBorder,
            BorderThickness = new Thickness(2),
            Child = new TextBlock
            {
                Text = "?",
                FontSize = 44,
                FontWeight = FontWeights.Bold,
                Foreground = _palette.AccentBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        });
    }

    private void RenderOptions(GameQuestion q)
    {
        OptionsGrid.Children.Clear();
        _optionButtons.Clear();

        OptionsGrid.Columns = q.Options.Count switch
        {
            4 => 2,
            6 => 3,
            _ => 3
        };

        bool compact = q.Options.Count >= 9;
        double tileSize = compact ? 92 : 112;
        double canvasSize = compact ? 74 : 92;
        double tileMargin = compact ? 6 : 10;

        for (int i = 0; i < q.Options.Count; i++)
        {
            int idx = i;
            var grid = new Grid { Width = tileSize, Height = tileSize };
            var canvas = new ShapeCanvas
            {
                Width = canvasSize,
                Height = canvasSize,
                ShapeMask = q.Options[i].Mask,
                FillBrush = _shapeFillBrush,
                EmptyBrush = _palette.EmptySegmentBrush,
                GridBrush = _palette.GridLineBrush,
                ShowGridLines = false
            };
            grid.Children.Add(canvas);

            var badge = new Border
            {
                Background = _palette.HudPillBackground,
                CornerRadius = new CornerRadius(10),
                Width = 22,
                Height = 22,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(2),
                Child = new TextBlock
                {
                    Text = (i + 1).ToString(),
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            grid.Children.Add(badge);

            var btn = new Button
            {
                Content = grid,
                Margin = new Thickness(tileMargin),
                Padding = new Thickness(compact ? 4 : 6),
                Background = _palette.EmptySegmentBrush,
                BorderBrush = _palette.CardBorder,
                BorderThickness = new Thickness(2),
                Cursor = Cursors.Hand,
                ToolTip = $"Вариант {i + 1}"
            };
            btn.Click += (_, _) => SubmitOption(idx);

            _optionButtons.Add(btn);
            OptionsGrid.Children.Add(btn);
        }
    }

    private Border CreateTileBorder(ushort mask, double size) => new()
    {
        Width = size,
        Height = size,
        CornerRadius = new CornerRadius(12),
        Background = _palette.EmptySegmentBrush,
        BorderBrush = _palette.CardBorder,
        BorderThickness = new Thickness(1.5),
        Padding = new Thickness(8),
        Child = new ShapeCanvas
        {
            ShapeMask = mask,
            FillBrush = _shapeFillBrush,
            EmptyBrush = _palette.EmptySegmentBrush,
            GridBrush = _palette.GridLineBrush,
            ShowGridLines = false
        }
    };

    private void SubmitOption(int index)
    {
        if (!_engine.IsSessionActive || _awaitingNextRound) return;
        _engine.SubmitAnswer(index);
    }

    private void PlayFeedbackSound(bool isCorrect)
    {
        if (!_engine.Settings.EnableSound) return;
        try
        {
            if (isCorrect) SystemSounds.Asterisk.Play();
            else SystemSounds.Hand.Play();
        }
        catch { /* игнорируем отсутствие аудиоустройства */ }
    }

    // =============== РЕДАКТОР ФИГУР ===============

    private void LoadShapeIntoEditor(GeometryShape shape, string? name = null)
    {
        EditorCanvas.ShapeMask = shape.Mask;
        if (!string.IsNullOrWhiteSpace(name))
            ShapeNameTextBox.Text = name;
        UpdateEditorCodeReadouts();
    }

    private void UpdateEditorCodeReadouts()
    {
        var shape = new GeometryShape(EditorCanvas.ShapeMask);
        BinaryCodeTextBox.Text = shape.ToBinaryLiteral();
        HexDecTextBlock.Text = $"{shape.ToHexLiteral()}  |  {shape.Mask}";
        ActiveSegmentsTextBlock.Text = shape.IsEmpty
            ? "(пусто)"
            : string.Join(", ", shape.GetFilledSegments());
    }

    private void RefreshShapeLibrary()
    {
        _suppressSelectionChanged = true;
        var selectedId = (ShapesListBox.SelectedItem as NamedShape)?.Id;
        var shapes = _repository.GetAll();
        ShapesListBox.ItemsSource = shapes;
        if (selectedId is not null)
        {
            ShapesListBox.SelectedItem = shapes.FirstOrDefault(s => s.Id == selectedId);
        }
        _suppressSelectionChanged = false;
    }

    private void EditorCanvas_SegmentToggled(object? sender, int segmentNumber) => UpdateEditorCodeReadouts();

    private void EditorOption_Changed(object sender, RoutedEventArgs e)
    {
        if (EditorCanvas is null) return;
        EditorCanvas.ShowSegmentNumbers = ShowNumbersCheck.IsChecked == true;
        EditorCanvas.ShowGridLines = ShowGridCheck.IsChecked == true;
    }

    private void RotateButton_Click(object sender, RoutedEventArgs e) =>
        LoadShapeIntoEditor(new GeometryShape(EditorCanvas.ShapeMask).RotateClockwise());

    private void FlipHButton_Click(object sender, RoutedEventArgs e) =>
        LoadShapeIntoEditor(new GeometryShape(EditorCanvas.ShapeMask).FlipHorizontal());

    private void FlipVButton_Click(object sender, RoutedEventArgs e) =>
        LoadShapeIntoEditor(new GeometryShape(EditorCanvas.ShapeMask).FlipVertical());

    private void InvertButton_Click(object sender, RoutedEventArgs e) =>
        LoadShapeIntoEditor(new GeometryShape(EditorCanvas.ShapeMask).Invert());

    private void FillAllButton_Click(object sender, RoutedEventArgs e) =>
        LoadShapeIntoEditor(GeometryShape.Full);

    private void ClearButton_Click(object sender, RoutedEventArgs e) =>
        LoadShapeIntoEditor(GeometryShape.Empty);

    private void CopyBinaryButton_Click(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(BinaryCodeTextBox.Text);
        Title = $"Игра «Геометрия» — скопировано: {BinaryCodeTextBox.Text}";
    }

    private void ApplyCodeButton_Click(object sender, RoutedEventArgs e)
    {
        if (GeometryShape.TryParse(BinaryCodeTextBox.Text, out var parsed))
        {
            LoadShapeIntoEditor(parsed);
        }
        else
        {
            MessageBox.Show(
                "Не удалось распознать код.\nДопустимые форматы:\n• 0b_0011_1111_1111_0000\n• 0x3FF0\n• 16368",
                "Ошибка формата",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void SaveNewShapeButton_Click(object sender, RoutedEventArgs e)
    {
        var shape = new NamedShape(
            id: $"custom_{DateTime.Now:HHmmssfff}",
            name: string.IsNullOrWhiteSpace(ShapeNameTextBox.Text) ? $"Фигура {new GeometryShape(EditorCanvas.ShapeMask).ToHexLiteral()}" : ShapeNameTextBox.Text.Trim(),
            category: string.IsNullOrWhiteSpace(ShapeCategoryCombo.Text) ? "Пользовательские" : ShapeCategoryCombo.Text.Trim(),
            mask: EditorCanvas.ShapeMask,
            isBuiltIn: false);

        _repository.Save(shape);
        RefreshShapeLibrary();
        ShapesListBox.SelectedItem = _repository.GetAll().FirstOrDefault(s => s.Id == shape.Id);
    }

    private void UpdateShapeButton_Click(object sender, RoutedEventArgs e)
    {
        if (ShapesListBox.SelectedItem is not NamedShape selected)
        {
            MessageBox.Show("Выберите фигуру в списке справа.", "Обновление", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        selected.Name = string.IsNullOrWhiteSpace(ShapeNameTextBox.Text) ? selected.Name : ShapeNameTextBox.Text.Trim();
        selected.Category = string.IsNullOrWhiteSpace(ShapeCategoryCombo.Text) ? selected.Category : ShapeCategoryCombo.Text.Trim();
        selected.Mask = EditorCanvas.ShapeMask;
        _repository.Save(selected);
        RefreshShapeLibrary();
    }

    private void DeleteShapeButton_Click(object sender, RoutedEventArgs e)
    {
        if (ShapesListBox.SelectedItem is not NamedShape selected) return;
        if (MessageBox.Show($"Удалить фигуру «{selected.Name}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            _repository.Delete(selected.Id);
            RefreshShapeLibrary();
        }
    }

    private void ShapesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelectionChanged) return;
        if (ShapesListBox.SelectedItem is NamedShape selected)
        {
            ShapeNameTextBox.Text = selected.Name;
            ShapeCategoryCombo.Text = selected.Category;
            LoadShapeIntoEditor(selected.Shape);
        }
    }

    private void ExportJsonButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "JSON файлы (*.json)|*.json",
            FileName = "geometry_shapes.json"
        };
        if (dialog.ShowDialog() == true)
        {
            _repository.ExportToFile(dialog.FileName);
            MessageBox.Show($"Экспортировано в:\n{dialog.FileName}", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void ImportJsonButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "JSON файлы (*.json)|*.json" };
        if (dialog.ShowDialog() == true)
        {
            int count = _repository.ImportFromFile(dialog.FileName, overwriteExisting: true);
            RefreshShapeLibrary();
            MessageBox.Show($"Импортировано/обновлено фигур: {count}", "Импорт", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void ResetLibraryButton_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Сбросить библиотеку к встроенному набору?", "Сброс", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
        {
            _repository.ResetToDefaults();
            RefreshShapeLibrary();
        }
    }

    // =============== НАСТРОЙКИ И ТЕМЫ ===============

    private void PopulateSettingsControls()
    {
        ThemeCombo.ItemsSource = Enum.GetValues<AppTheme>();
        ShapeColorCombo.ItemsSource = Enum.GetValues<ShapeColorScheme>();
        DifficultyCombo.ItemsSource = Enum.GetValues<DifficultyLevel>();
        OperationModeCombo.ItemsSource = Enum.GetValues<OperationMode>();

        var s = _engine.Settings;
        ThemeCombo.SelectedItem = s.Theme;
        ShapeColorCombo.SelectedItem = s.ShapeColor;
        DifficultyCombo.SelectedItem = s.Difficulty;
        OperationModeCombo.SelectedItem = s.OperationMode;
        RoundsTextBox.Text = s.TotalRounds.ToString();
        TimerTextBox.Text = s.TimePerRoundSeconds.ToString();
        ThreeOperandsCheck.IsChecked = s.EnableThreeOperandOnHard;
        BinaryHintCheck.IsChecked = s.ShowBinaryHintInGame;
        SoundCheck.IsChecked = s.EnableSound;
        HighScoreText.Text = $"Лучший результат: {s.HighScore} очков";
    }

    private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var s = _engine.Settings.Clone();
        if (ThemeCombo.SelectedItem is AppTheme theme) s.Theme = theme;
        if (ShapeColorCombo.SelectedItem is ShapeColorScheme color) s.ShapeColor = color;
        if (DifficultyCombo.SelectedItem is DifficultyLevel diff) s.Difficulty = diff;
        if (OperationModeCombo.SelectedItem is OperationMode ops) s.OperationMode = ops;
        if (int.TryParse(RoundsTextBox.Text, out int rounds)) s.TotalRounds = rounds;
        if (int.TryParse(TimerTextBox.Text, out int secs)) s.TimePerRoundSeconds = secs;
        s.EnableThreeOperandOnHard = ThreeOperandsCheck.IsChecked == true;
        s.ShowBinaryHintInGame = BinaryHintCheck.IsChecked == true;
        s.EnableSound = SoundCheck.IsChecked == true;

        _engine.UpdateSettings(s);
        _palette = ThemePalette.ForTheme(s.Theme);
        _shapeFillBrush = ThemePalette.GetShapeFillBrush(s.ShapeColor);
        ApplyTheme();
        SwitchMode("game");
        StartGame();
    }

    private void ApplyTheme()
    {
        Resources["ShapeFillBrush"] = _shapeFillBrush;
        RootGrid.Background = _palette.WindowBackground;
        GameBoardBorder.Background = _palette.BoardBackground;
        GameBoardBorder.BorderBrush = _palette.BoardBorder;
        ExpressionCard.Background = _palette.CardBackground;
        ExpressionCard.BorderBrush = _palette.CardBorder;

        EditorCanvasCard.Background = _palette.CardBackground;
        EditorCanvasCard.BorderBrush = _palette.CardBorder;
        EditorLibraryCard.Background = _palette.CardBackground;
        EditorLibraryCard.BorderBrush = _palette.CardBorder;
        SettingsCard.Background = _palette.CardBackground;
        SettingsCard.BorderBrush = _palette.CardBorder;

        foreach (var pill in new[] { RoundPill, TimerPill, ScorePill, StreakPill })
            pill.Background = _palette.HudPillBackground;
        foreach (var txt in new[] { RoundText, TimerText, ScoreText, StreakText })
            txt.Foreground = _palette.HudPillText;

        var isLight = _palette.Theme == AppTheme.Light;
        PromptTextBlock.Foreground = isLight ? _palette.PrimaryText : Brushes.White;
        GameStatusText.Foreground = isLight ? _palette.PrimaryText : Brushes.White;
        BinaryHintTextBlock.Foreground = isLight
            ? _palette.SecondaryText
            : new SolidColorBrush(Color.FromRgb(253, 230, 138));

        foreach (var lbl in new[]
        {
            EditorTitleText, LibraryTitleText, SettingsTitleText, HighScoreText,
            LblTheme, LblShapeColor, LblDifficulty, LblOps, LblRounds, LblTimer
        })
        {
            lbl.Foreground = _palette.PrimaryText;
        }

        ShowNumbersCheck.Foreground = _palette.PrimaryText;
        ShowGridCheck.Foreground = _palette.PrimaryText;
        ThreeOperandsCheck.Foreground = _palette.PrimaryText;
        BinaryHintCheck.Foreground = _palette.PrimaryText;
        SoundCheck.Foreground = _palette.PrimaryText;

        EditorCanvas.FillBrush = _shapeFillBrush;
        EditorCanvas.EmptyBrush = _palette.EmptySegmentBrush;
        EditorCanvas.GridBrush = _palette.GridLineBrush;
        EditorCanvas.NumberBrush = _palette.NumberLabelBrush;

        if (_engine.CurrentQuestion is not null)
        {
            RenderExpression(_engine.CurrentQuestion);
            RenderOptions(_engine.CurrentQuestion);
        }
    }

    // =============== НАВИГАЦИЯ И ГОРЯЧИЕ КЛАВИШИ ===============

    private void NavGameButton_Click(object sender, RoutedEventArgs e) => SwitchMode("game");
    private void NavEditorButton_Click(object sender, RoutedEventArgs e) => SwitchMode("editor");
    private void NavSettingsButton_Click(object sender, RoutedEventArgs e) => SwitchMode("settings");
    private void HelpButton_Click(object sender, RoutedEventArgs e) => OpenHelp();
    private void NewGameButton_Click(object sender, RoutedEventArgs e) => StartGame();
    private void NextRoundButton_Click(object sender, RoutedEventArgs e) => _engine.NextRound();
    private void SaveStateButton_Click(object sender, RoutedEventArgs e) => SaveAppStateInteractive();
    private void LoadStateButton_Click(object sender, RoutedEventArgs e) => LoadAppStateInteractive();

    private void SaveAppStateInteractive()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Сохранить состояние приложения",
            Filter = "Состояние игры (*.json)|*.json",
            FileName = "geometry_game_state.json"
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            var snapshot = new AppStateSnapshot
            {
                ActiveMode = _activeMode,
                EditorShapeMask = EditorCanvas.ShapeMask,
                EditorShapeName = ShapeNameTextBox.Text,
                EditorShapeCategory = ShapeCategoryCombo.Text,
                GameState = _engine.ExportState()
            };
            _stateStore.SaveToFile(snapshot, dialog.FileName);
            GameStatusText.Text = $"Состояние сохранено: {System.IO.Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось сохранить состояние:\n{ex.Message}", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadAppStateInteractive()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Загрузить состояние приложения",
            Filter = "Состояние игры (*.json)|*.json"
        };
        if (dialog.ShowDialog() != true) return;
        TryRestoreStateFromPath(dialog.FileName);
    }

    private void TryRestoreStateFromPath(string filePath)
    {
        try
        {
            var snapshot = _stateStore.LoadFromFile(filePath);
            _roundTimer.Stop();

            // Восстанавливаем настройки и тему
            _engine.RestoreState(snapshot.GameState);
            _palette = ThemePalette.ForTheme(_engine.Settings.Theme);
            _shapeFillBrush = ThemePalette.GetShapeFillBrush(_engine.Settings.ShapeColor);
            PopulateSettingsControls();
            ApplyTheme();

            // Восстанавливаем состояние редактора
            ShapeCategoryCombo.Text = snapshot.EditorShapeCategory;
            LoadShapeIntoEditor(new GeometryShape(snapshot.EditorShapeMask), snapshot.EditorShapeName);

            // Восстанавливаем UI-состояние раунда
            _awaitingNextRound = snapshot.GameState.RoundAnswered;
            NextRoundButton.IsEnabled = _awaitingNextRound && _engine.IsSessionActive;
            SwitchMode(snapshot.ActiveMode);

            if (_engine.IsSessionActive && !_awaitingNextRound)
                _roundTimer.Start();

            GameStatusText.Text = $"Состояние загружено из {System.IO.Path.GetFileName(filePath)} (раунд {_engine.CurrentRound}, очки: {_engine.Score})";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось загрузить состояние:\n{ex.Message}", "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenHelp()
    {
        var help = new HelpWindow { Owner = this };
        help.ShowDialog();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F1)
        {
            OpenHelp();
            e.Handled = true;
            return;
        }

        bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
        if (ctrl)
        {
            switch (e.Key)
            {
                case Key.N:
                    SwitchMode("game");
                    StartGame();
                    e.Handled = true;
                    return;
                case Key.S:
                    SaveAppStateInteractive();
                    e.Handled = true;
                    return;
                case Key.O:
                    LoadAppStateInteractive();
                    e.Handled = true;
                    return;
                case Key.D1:
                    SwitchMode("game");
                    e.Handled = true;
                    return;
                case Key.D2:
                case Key.E:
                    SwitchMode("editor");
                    e.Handled = true;
                    return;
                case Key.D3:
                    SwitchMode("settings");
                    e.Handled = true;
                    return;
                case Key.R when EditorPanel.Visibility == Visibility.Visible:
                    RotateButton_Click(this, new RoutedEventArgs());
                    e.Handled = true;
                    return;
                case Key.L when EditorPanel.Visibility == Visibility.Visible:
                    ClearButton_Click(this, new RoutedEventArgs());
                    e.Handled = true;
                    return;
            }
        }

        if (GamePanel.Visibility == Visibility.Visible && Keyboard.FocusedElement is not TextBox)
        {
            if (_awaitingNextRound && e.Key is Key.Enter or Key.Space)
            {
                _engine.NextRound();
                e.Handled = true;
                return;
            }

            int digit = e.Key switch
            {
                Key.D1 or Key.NumPad1 => 0,
                Key.D2 or Key.NumPad2 => 1,
                Key.D3 or Key.NumPad3 => 2,
                Key.D4 or Key.NumPad4 => 3,
                Key.D5 or Key.NumPad5 => 4,
                Key.D6 or Key.NumPad6 => 5,
                Key.D7 or Key.NumPad7 => 6,
                Key.D8 or Key.NumPad8 => 7,
                Key.D9 or Key.NumPad9 => 8,
                _ => -1
            };

            if (digit >= 0 && digit < _optionButtons.Count && !_awaitingNextRound && _engine.IsSessionActive)
            {
                SubmitOption(digit);
                e.Handled = true;
            }
        }
    }
}
