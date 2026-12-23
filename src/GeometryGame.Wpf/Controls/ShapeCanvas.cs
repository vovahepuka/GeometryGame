using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using GeometryGame.Core.Models;

namespace GeometryGame.Wpf.Controls;

/// <summary>
/// Интерактивный векторный компонент отрисовки 16-сегментной фигуры (сетка 2×2 квадратов,
/// каждый разбит двумя диагоналями на 4 треугольника).
/// </summary>
public sealed class ShapeCanvas : FrameworkElement
{
    public static readonly DependencyProperty ShapeMaskProperty =
        DependencyProperty.Register(nameof(ShapeMask), typeof(ushort), typeof(ShapeCanvas),
            new FrameworkPropertyMetadata((ushort)0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillBrushProperty =
        DependencyProperty.Register(nameof(FillBrush), typeof(Brush), typeof(ShapeCanvas),
            new FrameworkPropertyMetadata(Brushes.OrangeRed, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty EmptyBrushProperty =
        DependencyProperty.Register(nameof(EmptyBrush), typeof(Brush), typeof(ShapeCanvas),
            new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty GridBrushProperty =
        DependencyProperty.Register(nameof(GridBrush), typeof(Brush), typeof(ShapeCanvas),
            new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty NumberBrushProperty =
        DependencyProperty.Register(nameof(NumberBrush), typeof(Brush), typeof(ShapeCanvas),
            new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowGridLinesProperty =
        DependencyProperty.Register(nameof(ShowGridLines), typeof(bool), typeof(ShapeCanvas),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowSegmentNumbersProperty =
        DependencyProperty.Register(nameof(ShowSegmentNumbers), typeof(bool), typeof(ShapeCanvas),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsInteractiveProperty =
        DependencyProperty.Register(nameof(IsInteractive), typeof(bool), typeof(ShapeCanvas),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    private int _hoveredSegment;

    public ushort ShapeMask
    {
        get => (ushort)GetValue(ShapeMaskProperty);
        set => SetValue(ShapeMaskProperty, value);
    }

    public Brush FillBrush
    {
        get => (Brush)GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    public Brush EmptyBrush
    {
        get => (Brush)GetValue(EmptyBrushProperty);
        set => SetValue(EmptyBrushProperty, value);
    }

    public Brush GridBrush
    {
        get => (Brush)GetValue(GridBrushProperty);
        set => SetValue(GridBrushProperty, value);
    }

    public Brush NumberBrush
    {
        get => (Brush)GetValue(NumberBrushProperty);
        set => SetValue(NumberBrushProperty, value);
    }

    public bool ShowGridLines
    {
        get => (bool)GetValue(ShowGridLinesProperty);
        set => SetValue(ShowGridLinesProperty, value);
    }

    public bool ShowSegmentNumbers
    {
        get => (bool)GetValue(ShowSegmentNumbersProperty);
        set => SetValue(ShowSegmentNumbersProperty, value);
    }

    public bool IsInteractive
    {
        get => (bool)GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    public event EventHandler<int>? SegmentToggled;

    public ShapeCanvas()
    {
        ClipToBounds = true;
        Cursor = Cursors.Arrow;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!IsInteractive)
        {
            if (_hoveredSegment != 0)
            {
                _hoveredSegment = 0;
                InvalidateVisual();
            }
            return;
        }

        Cursor = Cursors.Hand;
        int seg = HitTestSegment(e.GetPosition(this));
        if (seg != _hoveredSegment)
        {
            _hoveredSegment = seg;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hoveredSegment != 0)
        {
            _hoveredSegment = 0;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (!IsInteractive) return;

        int seg = HitTestSegment(e.GetPosition(this));
        if (seg >= 1 && seg <= GeometryShape.SegmentCount)
        {
            var next = new GeometryShape(ShapeMask).ToggleSegment(seg);
            ShapeMask = next.Mask;
            SegmentToggled?.Invoke(this, seg);
            e.Handled = true;
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var bounds = GetSquareBounds();
        if (bounds.Width <= 2 || bounds.Height <= 2) return;

        // Прозрачный фон для перехвата кликов по всей области.
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));

        var shape = new GeometryShape(ShapeMask);
        double cellSize = bounds.Width / 2.0;

        Pen? filledEdgePen = ShowGridLines
            ? new Pen(GridBrush, Math.Max(0.8, bounds.Width / 200.0))
            : new Pen(FillBrush, 0.6);
        filledEdgePen.Freeze();

        Pen? emptyEdgePen = ShowGridLines
            ? new Pen(GridBrush, Math.Max(0.8, bounds.Width / 200.0))
            : null;
        emptyEdgePen?.Freeze();

        Pen hoverPen = new(Brushes.Gold, Math.Max(1.6, bounds.Width / 110.0));
        hoverPen.Freeze();

        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double fontSize = Math.Max(9.0, cellSize * 0.17);
        var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        for (int seg = 1; seg <= GeometryShape.SegmentCount; seg++)
        {
            var (p1, p2, p3, centroid) = GetTrianglePoints(bounds, seg);
            var geom = BuildTriangleGeometry(p1, p2, p3);
            bool filled = shape.GetSegment(seg);

            Brush brush = filled ? FillBrush : EmptyBrush;
            Pen? pen = filled ? filledEdgePen : emptyEdgePen;
            dc.DrawGeometry(brush, pen, geom);

            if (IsInteractive && seg == _hoveredSegment)
            {
                var overlay = new SolidColorBrush(Color.FromArgb(70, 255, 220, 0));
                overlay.Freeze();
                dc.DrawGeometry(overlay, hoverPen, geom);
            }

            if (ShowSegmentNumbers && cellSize >= 48)
            {
                Brush textBrush = filled ? Brushes.White : NumberBrush;
                var formatted = new FormattedText(
                    seg.ToString(CultureInfo.InvariantCulture),
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    fontSize,
                    textBrush,
                    dpi);
                dc.DrawText(formatted, new Point(centroid.X - formatted.Width / 2, centroid.Y - formatted.Height / 2));
            }
        }

        if (ShowGridLines)
        {
            var outerPen = new Pen(GridBrush, Math.Max(1.4, bounds.Width / 120.0));
            outerPen.Freeze();
            dc.DrawRectangle(null, outerPen, bounds);
            // Центральные оси
            dc.DrawLine(outerPen, new Point(bounds.Left + cellSize, bounds.Top), new Point(bounds.Left + cellSize, bounds.Bottom));
            dc.DrawLine(outerPen, new Point(bounds.Left, bounds.Top + cellSize), new Point(bounds.Right, bounds.Top + cellSize));
        }
    }

    private Rect GetSquareBounds()
    {
        double pad = ShowGridLines ? 4.0 : 2.0;
        double size = Math.Max(0, Math.Min(ActualWidth, ActualHeight) - pad * 2);
        double x = (ActualWidth - size) / 2.0;
        double y = (ActualHeight - size) / 2.0;
        return new Rect(x, y, size, size);
    }

    private static (Point P1, Point P2, Point P3, Point Centroid) GetTrianglePoints(Rect bounds, int segmentNumber)
    {
        var (row, col, pos) = GeometryShape.FromSegmentNumber(segmentNumber);
        double cellSize = bounds.Width / 2.0;
        double x0 = bounds.Left + col * cellSize;
        double y0 = bounds.Top + row * cellSize;
        double x1 = x0 + cellSize;
        double y1 = y0 + cellSize;
        double cx = x0 + cellSize / 2.0;
        double cy = y0 + cellSize / 2.0;

        Point tl = new(x0, y0);
        Point tr = new(x1, y0);
        Point br = new(x1, y1);
        Point bl = new(x0, y1);
        Point c = new(cx, cy);

        var (p1, p2, p3) = pos switch
        {
            TrianglePosition.Left => (tl, c, bl),
            TrianglePosition.Top => (tl, tr, c),
            TrianglePosition.Right => (tr, br, c),
            TrianglePosition.Bottom => (bl, br, c),
            _ => (tl, c, bl)
        };

        Point centroid = new((p1.X + p2.X + p3.X) / 3.0, (p1.Y + p2.Y + p3.Y) / 3.0);
        return (p1, p2, p3, centroid);
    }

    private static StreamGeometry BuildTriangleGeometry(Point p1, Point p2, Point p3)
    {
        var geom = new StreamGeometry();
        using var ctx = geom.Open();
        ctx.BeginFigure(p1, isFilled: true, isClosed: true);
        ctx.LineTo(p2, isStroked: true, isSmoothJoin: false);
        ctx.LineTo(p3, isStroked: true, isSmoothJoin: false);
        geom.Freeze();
        return geom;
    }

    private int HitTestSegment(Point pt)
    {
        var bounds = GetSquareBounds();
        if (!bounds.Contains(pt)) return 0;

        double cellSize = bounds.Width / 2.0;
        int col = pt.X - bounds.Left < cellSize ? 0 : 1;
        int row = pt.Y - bounds.Top < cellSize ? 0 : 1;

        double localX = (pt.X - bounds.Left) - col * cellSize;
        double localY = (pt.Y - bounds.Top) - row * cellSize;
        double nx = localX / cellSize; // 0..1
        double ny = localY / cellSize; // 0..1

        bool aboveMain = ny < nx;           // выше главной диагонали (\)
        bool aboveAnti = ny < (1.0 - nx);   // выше побочной диагонали (/)

        TrianglePosition pos = (aboveMain, aboveAnti) switch
        {
            (true, true) => TrianglePosition.Top,
            (true, false) => TrianglePosition.Right,
            (false, true) => TrianglePosition.Left,
            (false, false) => TrianglePosition.Bottom
        };

        return GeometryShape.ToSegmentNumber(row, col, pos);
    }
}
