using System.Windows.Media;
using GeometryGame.Core.Models;

namespace GeometryGame.Wpf.Themes;

/// <summary>
/// Палитра оформления приложения для разных тем и цветовых схем фигур.
/// </summary>
public sealed class ThemePalette
{
    public required AppTheme Theme { get; init; }
    public required Brush WindowBackground { get; init; }
    public required Brush BoardBackground { get; init; }
    public required Brush BoardBorder { get; init; }
    public required Brush CardBackground { get; init; }
    public required Brush CardBorder { get; init; }
    public required Brush HudPillBackground { get; init; }
    public required Brush HudPillText { get; init; }
    public required Brush PrimaryText { get; init; }
    public required Brush SecondaryText { get; init; }
    public required Brush AccentBrush { get; init; }
    public required Brush ButtonBackground { get; init; }
    public required Brush ButtonText { get; init; }
    public required Brush InputBackground { get; init; }
    public required Brush EmptySegmentBrush { get; init; }
    public required Brush GridLineBrush { get; init; }
    public required Brush NumberLabelBrush { get; init; }

    public static Brush GetShapeFillBrush(ShapeColorScheme scheme) => CreateFrozenBrush(scheme switch
    {
        ShapeColorScheme.Terracotta => "#D94F04",
        ShapeColorScheme.Cobalt => "#2563EB",
        ShapeColorScheme.Emerald => "#059669",
        ShapeColorScheme.Amber => "#D97706",
        ShapeColorScheme.Violet => "#7C3AED",
        _ => "#D94F04"
    });

    public static ThemePalette ForTheme(AppTheme theme) => theme switch
    {
        AppTheme.Light => new ThemePalette
        {
            Theme = AppTheme.Light,
            WindowBackground = CreateFrozenBrush("#F1F5F9"),
            BoardBackground = CreateFrozenBrush("#E2E8F0"),
            BoardBorder = CreateFrozenBrush("#CBD5E1"),
            CardBackground = CreateFrozenBrush("#FFFFFF"),
            CardBorder = CreateFrozenBrush("#CBD5E1"),
            HudPillBackground = CreateFrozenBrush("#1E293B"),
            HudPillText = CreateFrozenBrush("#F8FAFC"),
            PrimaryText = CreateFrozenBrush("#0F172A"),
            SecondaryText = CreateFrozenBrush("#475569"),
            AccentBrush = CreateFrozenBrush("#2563EB"),
            ButtonBackground = CreateFrozenBrush("#2563EB"),
            ButtonText = CreateFrozenBrush("#FFFFFF"),
            InputBackground = CreateFrozenBrush("#FFFFFF"),
            EmptySegmentBrush = CreateFrozenBrush("#FFFFFF"),
            GridLineBrush = CreateFrozenBrush("#94A3B8"),
            NumberLabelBrush = CreateFrozenBrush("#334155")
        },
        AppTheme.Dark => new ThemePalette
        {
            Theme = AppTheme.Dark,
            WindowBackground = CreateFrozenBrush("#0F172A"),
            BoardBackground = CreateFrozenBrush("#1E293B"),
            BoardBorder = CreateFrozenBrush("#334155"),
            CardBackground = CreateFrozenBrush("#1E293B"),
            CardBorder = CreateFrozenBrush("#475569"),
            HudPillBackground = CreateFrozenBrush("#020617"),
            HudPillText = CreateFrozenBrush("#E2E8F0"),
            PrimaryText = CreateFrozenBrush("#F8FAFC"),
            SecondaryText = CreateFrozenBrush("#94A3B8"),
            AccentBrush = CreateFrozenBrush("#38BDF8"),
            ButtonBackground = CreateFrozenBrush("#0284C7"),
            ButtonText = CreateFrozenBrush("#FFFFFF"),
            InputBackground = CreateFrozenBrush("#0F172A"),
            EmptySegmentBrush = CreateFrozenBrush("#273549"),
            GridLineBrush = CreateFrozenBrush("#64748B"),
            NumberLabelBrush = CreateFrozenBrush("#E2E8F0")
        },
        _ => new ThemePalette // WarmWood — вдохновлена референсом «Викиум»
        {
            Theme = AppTheme.WarmWood,
            WindowBackground = CreateFrozenBrush("#A46B33"),
            BoardBackground = CreateFrozenBrush("#8CC4CF"),
            BoardBorder = CreateFrozenBrush("#5F9BA7"),
            CardBackground = CreateFrozenBrush("#F8F6F1"),
            CardBorder = CreateFrozenBrush("#D7D0C4"),
            HudPillBackground = CreateFrozenBrush("#5D3B1D"),
            HudPillText = CreateFrozenBrush("#FFF8EB"),
            PrimaryText = CreateFrozenBrush("#2E1D0E"),
            SecondaryText = CreateFrozenBrush("#614732"),
            AccentBrush = CreateFrozenBrush("#D94F04"),
            ButtonBackground = CreateFrozenBrush("#5D3B1D"),
            ButtonText = CreateFrozenBrush("#FFF8EB"),
            InputBackground = CreateFrozenBrush("#FFFFFF"),
            EmptySegmentBrush = CreateFrozenBrush("#FFFFFF"),
            GridLineBrush = CreateFrozenBrush("#6B7280"),
            NumberLabelBrush = CreateFrozenBrush("#1F2937")
        }
    };

    private static SolidColorBrush CreateFrozenBrush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}
