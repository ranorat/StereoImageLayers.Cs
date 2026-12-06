using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StereoImageLayers.Cs;

public sealed class StereoCanvasElement : FrameworkElement
{
    private readonly IList<StereoLayer> _layers;

    private static readonly Brush BackgroundBrush = CreateFrozenBrush(Color.FromRgb(25, 25, 25));
    private static readonly Brush GuideBorderBrush = CreateFrozenBrush(Color.FromArgb(100, 100, 100, 100));
    private static readonly Brush BandBrush = CreateFrozenBrush(Color.FromRgb(200, 200, 200));
    private static readonly Brush CenterLineBrush = CreateFrozenBrush(Color.FromArgb(180, 50, 50, 50));
    private static readonly Brush DotOuterBrush = Brushes.Black;
    private static readonly Brush DotInnerBrush = Brushes.White;

    private static readonly Pen GuideBorderPen = CreateFrozenPen(GuideBorderBrush, 1.0);
    private static readonly Pen CenterLinePen = CreateFrozenPen(CenterLineBrush, 1.0);

    public StereoCanvasElement(IList<StereoLayer> layers)
    {
        _layers = layers;
        SnapsToDevicePixels = true;
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        double panelW = ActualWidth;
        double panelH = ActualHeight;
        if (panelW <= 0 || panelH <= 0) return;

        dc.DrawRectangle(BackgroundBrush, null, new Rect(0, 0, panelW, panelH));

        double midX = panelW / 2.0;

        int maxImageW = 1, maxImageH = 1;
        foreach (var layer in _layers)
        {
            if (!layer.Visible) continue;

            if (layer.LeftImg is not null)
            {
                maxImageW = Math.Max(maxImageW, layer.LeftImg.PixelWidth);
                maxImageH = Math.Max(maxImageH, layer.LeftImg.PixelHeight);
            }
            if (layer.RightImg is not null)
            {
                maxImageW = Math.Max(maxImageW, layer.RightImg.PixelWidth);
                maxImageH = Math.Max(maxImageH, layer.RightImg.PixelHeight);
            }
        }

        int cx = maxImageW / 2;
        int cy = maxImageH / 2;

        int minWorkX = 0, maxWorkX = maxImageW;
        int minWorkY = 0, maxWorkY = maxImageH;

        foreach (var layer in _layers)
        {
            if (!layer.Visible) continue;

            if (layer.LeftImg is not null)
            {
                int iw = layer.LeftImg.PixelWidth;
                int ih = layer.LeftImg.PixelHeight;
                int x1 = cx - (iw / 2) + layer.OffsetX;
                int x2 = x1 + iw;
                int y1 = cy - (ih / 2) + layer.OffsetY;
                int y2 = y1 + ih;

                minWorkX = Math.Min(minWorkX, x1);
                maxWorkX = Math.Max(maxWorkX, x2);
                minWorkY = Math.Min(minWorkY, y1);
                maxWorkY = Math.Max(maxWorkY, y2);
            }

            if (layer.RightImg is not null)
            {
                int iw = layer.RightImg.PixelWidth;
                int ih = layer.RightImg.PixelHeight;
                int x1 = cx - (iw / 2) + layer.Parallax + layer.OffsetX;
                int x2 = x1 + iw;
                int y1 = cy - (ih / 2) + layer.OffsetY;
                int y2 = y1 + ih;

                minWorkX = Math.Min(minWorkX, x1);
                maxWorkX = Math.Max(maxWorkX, x2);
                minWorkY = Math.Min(minWorkY, y1);
                maxWorkY = Math.Max(maxWorkY, y2);
            }
        }

        int totalWorkW = Math.Max(1, maxWorkX - minWorkX);
        int totalWorkH = Math.Max(1, maxWorkY - minWorkY);

        double availW = Math.Max(1.0, midX - 20.0);
        double availH = Math.Max(1.0, panelH - 80.0);
        double scale = Math.Min(availW / totalWorkW, availH / totalWorkH);

        int finalDrawW = Math.Max(1, (int)(totalWorkW * scale));
        int finalDrawH = Math.Max(1, (int)(totalWorkH * scale));

        double leftAreaOffsetX = midX - finalDrawW;
        double rightAreaOffsetX = midX;
        double offsetY = (panelH - finalDrawH) / 2.0 + 12.0;

        // 左画像描画（背面から）
        for (int i = _layers.Count - 1; i >= 0; i--)
        {
            var layer = _layers[i];
            if (!layer.Visible || layer.LeftImg is null) continue;

            int iw = layer.LeftImg.PixelWidth;
            int ih = layer.LeftImg.PixelHeight;
            double lx = leftAreaOffsetX + (cx - (iw / 2) + layer.OffsetX - minWorkX) * scale;
            double ly = offsetY + (cy - (ih / 2) + layer.OffsetY - minWorkY) * scale;
            dc.DrawImage(layer.LeftImg, new Rect(lx, ly, iw * scale, ih * scale));
        }

        // 右画像描画（背面から）
        for (int i = _layers.Count - 1; i >= 0; i--)
        {
            var layer = _layers[i];
            if (!layer.Visible || layer.RightImg is null) continue;

            int iw = layer.RightImg.PixelWidth;
            int ih = layer.RightImg.PixelHeight;
            double rx = rightAreaOffsetX + (cx - (iw / 2) + layer.Parallax + layer.OffsetX - minWorkX) * scale;
            double ry = offsetY + (cy - (ih / 2) + layer.OffsetY - minWorkY) * scale;
            dc.DrawImage(layer.RightImg, new Rect(rx, ry, iw * scale, ih * scale));
        }

        // ガイド枠
        dc.DrawRectangle(null, GuideBorderPen, new Rect(leftAreaOffsetX, offsetY, finalDrawW, finalDrawH));
        dc.DrawRectangle(null, GuideBorderPen, new Rect(rightAreaOffsetX, offsetY, finalDrawW, finalDrawH));

        // 明るいグレーの補助線帯
        double bandY = offsetY - 24.0;
        dc.DrawRectangle(BandBrush, null, new Rect(leftAreaOffsetX, bandY, finalDrawW * 2.0, 24.0));

        // 二重補助点
        DrawStereoDot(dc, leftAreaOffsetX + finalDrawW / 2.0, bandY + 12.0);
        DrawStereoDot(dc, rightAreaOffsetX + finalDrawW / 2.0, bandY + 12.0);

        // 中央結合境界線
        dc.DrawLine(CenterLinePen, new Point(midX, bandY), new Point(midX, offsetY + finalDrawH));
    }

    public static void DrawStereoDot(DrawingContext dc, double cx, double cy)
    {
        dc.DrawEllipse(DotOuterBrush, null, new Point(cx, cy), 6.0, 6.0);
        dc.DrawEllipse(DotInnerBrush, null, new Point(cx, cy), 3.0, 3.0);
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Pen CreateFrozenPen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }
}
