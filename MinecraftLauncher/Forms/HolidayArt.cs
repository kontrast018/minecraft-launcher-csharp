using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MinecraftLauncher.Core;

namespace MinecraftLauncher.Forms;

/// <summary>Векторные праздничные рисунки для баннера, карточки профиля и боковой панели.</summary>
public static class HolidayArt
{
    static readonly Color SnowIce = Color.FromArgb(191, 233, 255);
    static readonly Color SnowWhite = Color.FromArgb(245, 251, 255);
    static readonly Color Gold = Color.FromArgb(255, 209, 102);
    static readonly Color PumpkinBody = Color.FromArgb(255, 138, 31);
    static readonly Color PumpkinStem = Color.FromArgb(98, 184, 88);
    static readonly Color PumpkinFace = Color.FromArgb(42, 20, 10);
    static readonly Color BatLilac = Color.FromArgb(214, 192, 250);

    public static void PaintSidebar(Graphics g, Rectangle area, HolidayTheme holiday)
    {
        if (holiday == HolidayTheme.None || area.Width < 60 || area.Height < 60) return;

        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.SetClip(area);

        float cx = area.X + area.Width / 2f;
        float cy = area.Y + area.Height * 0.46f;
        float s = Math.Clamp(Math.Min(area.Width / 220f, area.Height / 220f), 0.65f, 1.25f);

        switch (holiday)
        {
            case HolidayTheme.NewYear:
            {
                float top = area.Y + area.Height * 0.38f;
                DrawSnowflake(g, cx, top, 36 * s, Color.FromArgb(155, SnowIce), 2.4f * s);
                DrawSnowflake(g, cx - 52 * s, top - 48 * s, 16 * s, Color.FromArgb(140, SnowWhite), 1.6f * s);
                DrawSnowflake(g, cx + 54 * s, top + 44 * s, 14 * s, Color.FromArgb(130, SnowIce), 1.5f * s);
                DrawSparkle(g, cx + 48 * s, top - 42 * s, 7 * s, Color.FromArgb(210, Gold));
                DrawSparkle(g, cx - 44 * s, top + 50 * s, 5 * s, Color.FromArgb(190, Gold));
                break;
            }
            case HolidayTheme.Halloween:
            {
                float size = 78 * s;
                float py = cy + 4 * s;
                DrawBat(g, cx - 56 * s, py - size * 0.62f, 30 * s, Color.FromArgb(205, BatLilac));
                DrawBat(g, cx + 54 * s, py - size * 0.50f, 22 * s, Color.FromArgb(185, BatLilac));
                DrawPumpkin(g, cx, py, size, Color.FromArgb(238, PumpkinBody),
                            Color.FromArgb(232, PumpkinStem), Color.FromArgb(238, PumpkinFace));
                break;
            }
            case HolidayTheme.Valentine:
            {
                float top = area.Y + area.Height * 0.44f;
                DrawHeart(g, cx - 44 * s, top - 30 * s, 12 * s, Color.FromArgb(205, 255, 160, 190));
                DrawHeart(g, cx + 44 * s, top + 34 * s, 14 * s, Color.FromArgb(215, 255, 120, 160));
                DrawHeart(g, cx, top, 25 * s, Color.FromArgb(235, 255, 92, 138));
                DrawSparkle(g, cx + 42 * s, top - 44 * s, 5 * s, Color.FromArgb(200, Gold));
                DrawSparkle(g, cx - 46 * s, top + 30 * s, 4 * s, Color.FromArgb(185, 255, 209, 222));
                break;
            }
            case HolidayTheme.Easter:
            {
                float top = area.Y + area.Height * 0.46f;
                DrawFlower(g, cx - 52 * s, top - 42 * s, 9 * s,
                           Color.FromArgb(230, 255, 190, 220), Color.FromArgb(245, Gold));
                DrawEgg(g, cx - 28 * s, top + 4 * s, 42 * s, 58 * s,
                        Color.FromArgb(232, 255, 224, 138), Color.FromArgb(220, 214, 120, 60));
                DrawEgg(g, cx + 30 * s, top + 14 * s, 34 * s, 46 * s,
                        Color.FromArgb(232, 255, 209, 232), Color.FromArgb(220, 130, 90, 180));
                DrawFlower(g, cx + 46 * s, top - 36 * s, 7 * s,
                           Color.FromArgb(225, 200, 232, 255), Color.FromArgb(240, Gold));
                break;
            }
        }

        g.Restore(state);
    }

    public static void PaintProfileMotif(Graphics g, Rectangle bounds, HolidayTheme holiday)
    {
        if (holiday == HolidayTheme.None || bounds.Width < 260) return;

        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int right = bounds.Width - 20;

        switch (holiday)
        {
            case HolidayTheme.NewYear:
                DrawSnowflake(g, right - 28, 34, 20, Color.FromArgb(235, SnowIce), 2.2f);
                DrawSnowflake(g, right - 68, 24, 11, Color.FromArgb(220, SnowWhite), 1.6f);
                DrawSparkle(g, right - 90, 44, 6, Color.FromArgb(235, Gold));
                DrawSparkle(g, right - 8, 14, 4, Color.FromArgb(220, Gold));
                break;

            case HolidayTheme.Halloween:
                DrawBat(g, right - 84, 22, 28, Color.FromArgb(225, BatLilac));
                DrawBat(g, right - 66, 44, 18, Color.FromArgb(200, BatLilac));
                DrawPumpkin(g, right - 28, 33, 40, PumpkinBody, PumpkinStem, PumpkinFace);
                break;

            case HolidayTheme.Valentine:
                DrawHeart(g, right - 26, 33, 17, Color.FromArgb(235, 255, 92, 138));
                DrawHeart(g, right - 62, 24, 11, Color.FromArgb(220, 255, 138, 170));
                DrawHeart(g, right - 84, 44, 8, Color.FromArgb(210, 255, 190, 205));
                DrawSparkle(g, right - 46, 48, 4, Color.FromArgb(200, Gold));
                break;

            case HolidayTheme.Easter:
                DrawFlower(g, right - 88, 24, 8, Color.FromArgb(230, 255, 209, 232), Color.FromArgb(245, Gold));
                DrawEgg(g, right - 62, 35, 24, 32,
                        Color.FromArgb(235, 255, 224, 138), Color.FromArgb(225, 214, 120, 60));
                DrawEgg(g, right - 26, 33, 28, 38,
                        Color.FromArgb(235, 255, 209, 232), Color.FromArgb(225, 130, 90, 180));
                break;
        }

        g.Restore(state);
    }

    public static void PaintBadgeIcon(Graphics g, Rectangle bounds, HolidayTheme holiday)
    {
        if (holiday == HolidayTheme.None) return;

        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = bounds.X + bounds.Width / 2f;
        float cy = bounds.Y + bounds.Height / 2f;
        float s = Math.Min(bounds.Width, bounds.Height);

        switch (holiday)
        {
            case HolidayTheme.NewYear:
                DrawSnowflake(g, cx, cy, s * 0.36f, Color.FromArgb(235, 240, 250, 255), Math.Max(1.7f, s * 0.075f));
                break;
            case HolidayTheme.Halloween:
                DrawPumpkin(g, cx, cy, s * 0.72f, PumpkinBody, PumpkinStem, PumpkinFace);
                break;
            case HolidayTheme.Valentine:
                DrawHeart(g, cx, cy + 1, s * 0.33f, Color.FromArgb(255, 255, 110, 150));
                break;
            case HolidayTheme.Easter:
                DrawEgg(g, cx, cy, s * 0.42f, s * 0.58f,
                        Color.FromArgb(255, 255, 224, 150), Color.FromArgb(255, 150, 100, 200));
                break;
        }

        g.Restore(state);
    }

    // ----- примитивы -----

    static void DrawSnowflake(Graphics g, float cx, float cy, float r, Color color, float width)
    {
        using var pen = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var branchPen = new Pen(color, Math.Max(1f, width * 0.75f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };

        for (int i = 0; i < 6; i++)
        {
            double a = i * Math.PI / 3;
            float ex = cx + (float)Math.Cos(a) * r;
            float ey = cy + (float)Math.Sin(a) * r;
            g.DrawLine(pen, cx, cy, ex, ey);

            float bx = cx + (float)Math.Cos(a) * r * 0.58f;
            float by = cy + (float)Math.Sin(a) * r * 0.58f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double ba = a + sign * Math.PI / 3;
                float tx = bx + (float)Math.Cos(ba) * r * 0.32f;
                float ty = by + (float)Math.Sin(ba) * r * 0.32f;
                g.DrawLine(branchPen, bx, by, tx, ty);
            }
        }
    }

    static void DrawSparkle(Graphics g, float cx, float cy, float r, Color color)
    {
        using var pen = new Pen(color, Math.Max(1.2f, r * 0.24f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };
        g.DrawLine(pen, cx - r, cy, cx + r, cy);
        g.DrawLine(pen, cx, cy - r, cx, cy + r);
        g.DrawLine(pen, cx - r * 0.45f, cy - r * 0.45f, cx + r * 0.45f, cy + r * 0.45f);
        g.DrawLine(pen, cx - r * 0.45f, cy + r * 0.45f, cx + r * 0.45f, cy - r * 0.45f);
    }

    static GraphicsPath HeartPath(float cx, float cy, float s)
    {
        var path = new GraphicsPath();
        path.AddBezier(
            cx, cy + s * 0.90f,
            cx - s * 1.40f, cy - s * 0.10f,
            cx - s * 0.85f, cy - s * 1.00f,
            cx, cy - s * 0.35f);
        path.AddBezier(
            cx, cy - s * 0.35f,
            cx + s * 0.85f, cy - s * 1.00f,
            cx + s * 1.40f, cy - s * 0.10f,
            cx, cy + s * 0.90f);
        path.CloseFigure();
        return path;
    }

    static void DrawHeart(Graphics g, float cx, float cy, float size, Color color)
    {
        using var path = HeartPath(cx, cy, size);
        using (var brush = new SolidBrush(color))
            g.FillPath(brush, path);

        using var highlight = new SolidBrush(Color.FromArgb(color.A < 120 ? color.A : 120, 255, 255, 255));
        g.FillEllipse(highlight, cx - size * 0.52f, cy - size * 0.46f, size * 0.30f, size * 0.20f);
    }

    static void DrawPumpkin(Graphics g, float cx, float cy, float size, Color body, Color stem, Color face)
    {
        float rx = size * 0.62f;
        float ry = size * 0.50f;

        // Черешок.
        using (var stemBrush = new SolidBrush(stem))
        {
            var stemRect = new RectangleF(cx - size * 0.065f, cy - ry * 1.22f, size * 0.13f, size * 0.26f);
            g.FillRectangle(stemBrush, stemRect);
            g.FillEllipse(stemBrush, cx + size * 0.02f, cy - ry * 1.20f, size * 0.20f, size * 0.10f);
        }

        // Дольки тыквы.
        Color side = Theme.Blend(body, Color.Black, 0.14f);
        using (var sideBrush = new SolidBrush(side))
        {
            g.FillEllipse(sideBrush, cx - rx * 0.95f, cy - ry * 0.85f, rx * 1.15f, ry * 1.70f);
            g.FillEllipse(sideBrush, cx - rx * 0.20f, cy - ry * 0.85f, rx * 1.15f, ry * 1.70f);
        }
        using (var bodyBrush = new SolidBrush(body))
            g.FillEllipse(bodyBrush, cx - rx * 0.58f, cy - ry * 0.95f, rx * 1.16f, ry * 1.90f);

        using (var ribPen = new Pen(Color.FromArgb(95, Theme.Blend(body, Color.Black, 0.5f)),
                                    Math.Max(1f, size * 0.022f)))
        {
            g.DrawArc(ribPen, cx - rx * 0.58f, cy - ry * 0.95f, rx * 1.16f, ry * 1.90f, 0, 360);
            g.DrawArc(ribPen, cx - rx * 0.92f, cy - ry * 0.82f, rx * 1.0f, ry * 1.64f, 55, 250);
            g.DrawArc(ribPen, cx - rx * 0.08f, cy - ry * 0.82f, rx * 1.0f, ry * 1.64f, 235, 250);
        }

        // Глаза, нос и зубастая улыбка.
        using var faceBrush = new SolidBrush(face);
        var leftEye = new[]
        {
            new PointF(cx - rx * 0.48f, cy - ry * 0.18f),
            new PointF(cx - rx * 0.32f, cy - ry * 0.58f),
            new PointF(cx - rx * 0.16f, cy - ry * 0.18f),
        };
        var rightEye = new[]
        {
            new PointF(cx + rx * 0.16f, cy - ry * 0.18f),
            new PointF(cx + rx * 0.32f, cy - ry * 0.58f),
            new PointF(cx + rx * 0.48f, cy - ry * 0.18f),
        };
        var nose = new[]
        {
            new PointF(cx - rx * 0.09f, cy + ry * 0.06f),
            new PointF(cx + rx * 0.09f, cy + ry * 0.06f),
            new PointF(cx, cy - ry * 0.10f),
        };
        g.FillPolygon(faceBrush, leftEye);
        g.FillPolygon(faceBrush, rightEye);
        g.FillPolygon(faceBrush, nose);

        float mx = cx, my = cy + ry * 0.28f;
        var mouth = new[]
        {
            new PointF(mx - rx * 0.56f, my),
            new PointF(mx - rx * 0.38f, my + ry * 0.16f),
            new PointF(mx - rx * 0.24f, my),
            new PointF(mx - rx * 0.08f, my + ry * 0.18f),
            new PointF(mx + rx * 0.08f, my),
            new PointF(mx + rx * 0.24f, my + ry * 0.18f),
            new PointF(mx + rx * 0.38f, my),
            new PointF(mx + rx * 0.52f, my + ry * 0.14f),
            new PointF(mx + rx * 0.56f, my - ry * 0.02f),
            new PointF(mx + rx * 0.46f, my + ry * 0.34f),
            new PointF(mx + rx * 0.24f, my + ry * 0.42f),
            new PointF(mx, my + ry * 0.46f),
            new PointF(mx - rx * 0.24f, my + ry * 0.42f),
            new PointF(mx - rx * 0.46f, my + ry * 0.34f),
        };
        g.FillPolygon(faceBrush, mouth);
    }

    static void DrawBat(Graphics g, float cx, float cy, float span, Color color)
    {
        float half = span / 2f;
        PointF P(float x, float y) => new(cx + x * half, cy + y * half);

        var left = new[]
        {
            P(0f, -0.10f), P(-0.18f, -0.36f), P(-0.45f, -0.48f), P(-0.95f, -0.38f),
            P(-0.70f, -0.12f), P(-0.86f, 0.06f), P(-0.58f, -0.04f), P(-0.62f, 0.22f),
            P(-0.36f, 0.02f), P(-0.32f, 0.26f), P(-0.12f, 0.06f), P(0f, 0.10f),
        };
        var right = new PointF[left.Length];
        for (int i = 0; i < left.Length; i++)
            right[i] = new PointF(cx - (left[i].X - cx), left[i].Y);

        using var brush = new SolidBrush(color);
        g.FillPolygon(brush, left);
        g.FillPolygon(brush, right);
        g.FillEllipse(brush, cx - 0.12f * half, cy - 0.22f * half, 0.24f * half, 0.42f * half);
        g.FillEllipse(brush, cx - 0.16f * half, cy - 0.42f * half, 0.32f * half, 0.28f * half);

        var earL = new[] { P(-0.16f, -0.34f), P(-0.14f, -0.60f), P(-0.02f, -0.40f) };
        var earR = new[] { P(0.16f, -0.34f), P(0.14f, -0.60f), P(0.02f, -0.40f) };
        g.FillPolygon(brush, earL);
        g.FillPolygon(brush, earR);
    }

    static void DrawEgg(Graphics g, float cx, float cy, float w, float h, Color fill, Color pattern)
    {
        using var path = new GraphicsPath();
        path.AddBezier(
            cx, cy - h / 2,
            cx + w * 0.72f, cy - h * 0.42f,
            cx + w * 0.62f, cy + h * 0.42f,
            cx, cy + h / 2);
        path.AddBezier(
            cx, cy + h / 2,
            cx - w * 0.62f, cy + h * 0.42f,
            cx - w * 0.72f, cy - h * 0.42f,
            cx, cy - h / 2);
        path.CloseFigure();

        using (var brush = new SolidBrush(fill))
            g.FillPath(brush, path);

        var state = g.Save();
        g.SetClip(path);
        using (var pen = new Pen(pattern, Math.Max(1.6f, w * 0.10f)))
        {
            var zigzag = new PointF[7];
            float topY = cy - h * 0.11f;
            float bottomY = cy + h * 0.11f;
            for (int i = 0; i < zigzag.Length; i++)
            {
                float x = cx - w + 2 * w * i / (zigzag.Length - 1);
                zigzag[i] = new PointF(x, i % 2 == 0 ? bottomY : topY);
            }
            g.DrawLines(pen, zigzag);
        }
        using (var dotBrush = new SolidBrush(pattern))
        {
            float d = Math.Max(2f, w * 0.11f);
            g.FillEllipse(dotBrush, cx - w * 0.18f - d / 2, cy - h * 0.34f - d / 2, d, d);
            g.FillEllipse(dotBrush, cx + w * 0.05f - d / 2, cy - h * 0.27f - d / 2, d, d);
            g.FillEllipse(dotBrush, cx - w * 0.02f - d / 2, cy + h * 0.30f - d / 2, d, d);
        }
        g.Restore(state);

        using var outline = new Pen(Color.FromArgb(105, Theme.Blend(fill, Color.Black, 0.35f)),
                                    Math.Max(1f, w * 0.045f));
        g.DrawPath(outline, path);
    }

    static void DrawFlower(Graphics g, float cx, float cy, float r, Color petal, Color center)
    {
        using var petalBrush = new SolidBrush(petal);
        for (int i = 0; i < 5; i++)
        {
            double a = i * 2 * Math.PI / 5 - Math.PI / 2;
            float px = cx + (float)Math.Cos(a) * r * 0.60f;
            float py = cy + (float)Math.Sin(a) * r * 0.60f;
            float d = r * 0.92f;
            g.FillEllipse(petalBrush, px - d / 2, py - d / 2, d, d);
        }
        using var centerBrush = new SolidBrush(center);
        g.FillEllipse(centerBrush, cx - r * 0.34f, cy - r * 0.34f, r * 0.68f, r * 0.68f);
    }
}

/// <summary>Праздничный баннер: иконка и поздравление (в Discord — компактная иконка).</summary>
public sealed class HolidayBadge : Control
{
    HolidayTheme holiday;
    bool compact;
    string greeting = "";

    public Color SurfaceColor { get; set; } = Theme.ColBg;
    public Color FillColor { get; set; } = Theme.ColCard;
    public Color BorderColor { get; set; } = Theme.ColBorder;
    public Color TextColor { get; set; } = Theme.ColText;

    public HolidayBadge()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Font = new Font(Theme.FontSmall, FontStyle.Bold);
        TabStop = false;
        Cursor = Cursors.Default;
    }

    public void Configure(HolidayTheme value, bool isCompact, string text)
    {
        holiday = value;
        compact = isCompact;
        greeting = text ?? "";
        Text = greeting;
        AccessibleName = greeting;

        if (compact)
        {
            Size = new Size(38, 36);
        }
        else
        {
            var measured = TextRenderer.MeasureText(greeting, Font);
            Size = new Size(12 + 26 + 8 + measured.Width + 12, 38);
        }
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        if (holiday == HolidayTheme.None) return;

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.RoundRect(r, Height / 2);
        using (var fill = new SolidBrush(FillColor))
            g.FillPath(fill, path);
        using (var border = new Pen(BorderColor))
            g.DrawPath(border, path);

        if (compact)
        {
            HolidayArt.PaintBadgeIcon(g, ClientRectangle, holiday);
            return;
        }

        var iconRect = new Rectangle(10, (Height - 26) / 2, 26, 26);
        HolidayArt.PaintBadgeIcon(g, iconRect, holiday);

        var textRect = new Rectangle(44, 0, Width - 44 - 10, Height);
        TextRenderer.DrawText(g, greeting, Font, textRect, TextColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}
