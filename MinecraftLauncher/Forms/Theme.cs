using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MinecraftLauncher.Forms;

public enum UiStyle
{
    Classic,
    Discord,
}

/// <summary>Палитра, шрифты, фабрики контролов и лёгкие кастомные контролы в одном стиле.</summary>
public static class Theme
{
    public static UiStyle Style { get; private set; } = UiStyle.Classic;
    public static bool IsDiscord => Style == UiStyle.Discord;

    // ----- палитра (заполняется в ApplyStyle) -----
    public static Color ColBg;
    public static Color ColSidebar;
    public static Color ColCard;
    public static Color ColCardHover;
    public static Color ColField;
    public static Color ColBorder;
    public static Color ColTrack;
    public static Color ColLog;
    public static Color ColText;
    public static Color ColMuted;
    public static Color ColGreen;
    public static Color ColGreenDim;
    public static Color ColBlue;
    public static Color ColBlueDim;
    public static Color ColAccentSoft;
    public static Color ColRed;
    public static Color ColRail;
    public static Color ColUserPanel;
    public static Color ColChannelActive;

    public static int CardRadius = 12;
    public static int InputRadius = 9;

    // ----- шрифты -----
    public static Font FontTitle;
    public static Font FontBrand;
    public static Font FontSection;
    public static Font FontBody;
    public static Font FontSmall;
    public static Font FontTiny;
    public static Font FontButton;
    public static Font FontMono;

    static Theme() => ApplyStyle(UiStyle.Classic);

    public static void ApplyStyle(UiStyle style)
    {
        Style = style;

        if (style == UiStyle.Discord)
        {
            ColBg = Color.FromArgb(49, 51, 56);       // #313338
            ColSidebar = Color.FromArgb(43, 45, 49);  // #2b2d31
            ColCard = Color.FromArgb(43, 45, 49);
            ColCardHover = Color.FromArgb(53, 55, 60);
            ColField = Color.FromArgb(30, 31, 34);    // #1e1f22
            ColBorder = Color.FromArgb(63, 65, 71);
            ColTrack = Color.FromArgb(78, 80, 88);
            ColLog = Color.FromArgb(30, 31, 34);
            ColText = Color.FromArgb(242, 243, 245);
            ColMuted = Color.FromArgb(181, 186, 193);
            ColGreen = Color.FromArgb(35, 165, 90);
            ColGreenDim = Color.FromArgb(31, 61, 44);
            ColBlue = Color.FromArgb(88, 101, 242);   // #5865f2
            ColBlueDim = Color.FromArgb(61, 66, 112);
            ColAccentSoft = Color.FromArgb(64, 66, 73);
            ColRed = Color.FromArgb(218, 55, 60);
            ColRail = Color.FromArgb(30, 31, 34);
            ColUserPanel = Color.FromArgb(35, 36, 40);
            ColChannelActive = Color.FromArgb(64, 66, 73);
            CardRadius = 8;
            InputRadius = 4;
        }
        else
        {
            ColBg = Color.FromArgb(15, 18, 24);
            ColSidebar = Color.FromArgb(21, 26, 35);
            ColCard = Color.FromArgb(27, 34, 48);
            ColCardHover = Color.FromArgb(34, 43, 60);
            ColField = Color.FromArgb(33, 41, 56);
            ColBorder = Color.FromArgb(43, 54, 72);
            ColTrack = Color.FromArgb(36, 45, 61);
            ColLog = Color.FromArgb(10, 13, 18);
            ColText = Color.FromArgb(237, 241, 247);
            ColMuted = Color.FromArgb(139, 149, 167);
            ColGreen = Color.FromArgb(63, 185, 80);
            ColGreenDim = Color.FromArgb(28, 52, 36);
            ColBlue = Color.FromArgb(79, 140, 255);
            ColBlueDim = Color.FromArgb(28, 42, 70);
            ColAccentSoft = Color.FromArgb(31, 46, 74);
            ColRed = Color.FromArgb(248, 81, 73);
            ColRail = ColSidebar;
            ColUserPanel = ColSidebar;
            ColChannelActive = ColAccentSoft;
            CardRadius = 12;
            InputRadius = 9;
        }

        FontTitle = new Font("Segoe UI", 20f, FontStyle.Bold);
        FontBrand = new Font("Segoe UI", 15f, FontStyle.Bold);
        FontSection = new Font("Segoe UI", 12f, FontStyle.Bold);
        FontBody = new Font("Segoe UI", 10f);
        FontSmall = new Font("Segoe UI", 9f);
        FontTiny = new Font("Segoe UI", 8.25f);
        FontButton = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
        FontMono = new Font("Consolas", 9.25f);
    }

    // ----- фабрики -----
    public static Label MakeLabel(string text, Font font, Color color, Point at) =>
        new() { Text = text, Font = font, ForeColor = color, AutoSize = true, Location = at };

    public static RoundedPanel MakeCard(Rectangle bounds, Color surface, int radius = 12) =>
        new()
        {
            Bounds = bounds,
            Radius = IsDiscord ? Math.Min(radius, CardRadius) : radius,
            BackColor = ColCard,
            SurfaceColor = surface,
            BorderColor = ColBorder,
        };

    public static RoundedButton MakeButton(string text, Color back, Rectangle bounds,
                                           Color surface, int radius = 10)
    {
        var b = new RoundedButton
        {
            Text = text,
            Bounds = bounds,
            Radius = IsDiscord ? Math.Min(radius, 8) : radius,
            BackColor = back,
            SurfaceColor = surface,
            ForeColor = Color.White,
            Font = FontButton,
        };
        b.HoverColor = Blend(back, Color.White, 0.10f);
        b.PressColor = Blend(back, Color.Black, 0.12f);
        return b;
    }

    public static TextBox MakeTextBox(Rectangle bounds) =>
        new()
        {
            Font = FontBody,
            BackColor = ColField,
            ForeColor = ColText,
            BorderStyle = BorderStyle.FixedSingle,
            Bounds = bounds,
        };

    public static ComboBox MakeCombo(Rectangle bounds) =>
        new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = ColField,
            ForeColor = ColText,
            Font = FontBody,
            Bounds = bounds,
        };

    // ----- утилиты -----
    public static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)Math.Round(a.R + (b.R - a.R) * t),
        (int)Math.Round(a.G + (b.G - a.G) * t),
        (int)Math.Round(a.B + (b.B - a.B) * t));

    public static GraphicsPath RoundRect(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0 || r.Width <= 1 || r.Height <= 1)
        {
            path.AddRectangle(r);
            return path;
        }
        int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

/// <summary>Панель со скруглёнными углами и тонкой рамкой.</summary>
public class RoundedPanel : Panel
{
    public int Radius { get; set; } = 12;
    public Color SurfaceColor { get; set; } = Theme.ColBg;
    public Color BorderColor { get; set; } = Color.Transparent;

    public RoundedPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.ColCard;
    }

    protected override void OnPaintBackground(PaintEventArgs e) { /* фон рисуется в OnPaint */ }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.RoundRect(r, Radius);
        using var fill = new SolidBrush(BackColor);
        g.FillPath(fill, path);
        if (BorderColor.A > 0)
        {
            using var pen = new Pen(BorderColor);
            g.DrawPath(pen, path);
        }
        base.OnPaint(e);
    }
}

/// <summary>Кнопка со скруглёнными углами, наведением и нажатием.</summary>
public class RoundedButton : Button
{
    public int Radius { get; set; } = 10;
    public Color SurfaceColor { get; set; } = Theme.ColBg;
    public Color HoverColor { get; set; }
    public Color PressColor { get; set; }

    bool hover, press;

    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
        Font = Theme.FontButton;
        ForeColor = Color.White;
        TabStop = false;
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        Color face = press && PressColor.A > 0 ? PressColor
                   : hover && HoverColor.A > 0 ? HoverColor
                   : BackColor;
        Color text = ForeColor;

        if (!Enabled)
        {
            face = Theme.Blend(BackColor, SurfaceColor, 0.55f);
            text = Theme.ColMuted;
        }

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Theme.RoundRect(r, Radius))
        using (var brush = new SolidBrush(face))
            g.FillPath(brush, path);

        TextRenderer.DrawText(g, Text, Font, r, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; press = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { press = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { press = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
}

/// <summary>Пункт бокового меню с подсветкой активного состояния.</summary>
public class NavButton : Control
{
    public Color SurfaceColor { get; set; } = Theme.ColSidebar;
    public int Radius { get; set; } = 10;

    bool active, hover;

    public bool Active
    {
        get => active;
        set { active = value; Invalidate(); }
    }

    public NavButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        Font = Theme.FontBody;
        ForeColor = Theme.ColMuted;
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.RoundRect(r, Radius);

        if (Active)
        {
            using var brush = new SolidBrush(Theme.IsDiscord ? Theme.ColChannelActive : Theme.ColAccentSoft);
            g.FillPath(brush, path);
        }
        else if (hover)
        {
            using var brush = new SolidBrush(Theme.IsDiscord ? Theme.ColCardHover : Theme.ColCard);
            g.FillPath(brush, path);
        }

        if (Active && !Theme.IsDiscord)
        {
            var bar = new Rectangle(7, 13, 3, Height - 26);
            using var barPath = Theme.RoundRect(bar, 2);
            using var barBrush = new SolidBrush(Theme.ColBlue);
            g.FillPath(barBrush, barPath);
        }

        int left = Theme.IsDiscord ? 10 : 22;
        var textRect = new Rectangle(left, 0, Width - left - 10, Height);
        TextRenderer.DrawText(g, Text, Font, textRect,
            Active ? Theme.ColText : Theme.ColMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
}

/// <summary>Маленькая «таблетка» — бейдж статуса.</summary>
public class PillLabel : Control
{
    public Color SurfaceColor { get; set; } = Theme.ColBg;
    public Color FillColor { get; set; } = Theme.ColField;
    public Color TextColor { get; set; } = Theme.ColMuted;

    public PillLabel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Font = new Font(Theme.FontTiny, FontStyle.Bold);
        Height = 26;
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        if (!string.IsNullOrEmpty(Text))
        {
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using var path = Theme.RoundRect(r, Height / 2);
            using var brush = new SolidBrush(FillColor);
            g.FillPath(brush, path);
        }

        TextRenderer.DrawText(g, Text, Font, ClientRectangle, TextColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}

/// <summary>Круглый аватар с первой буквой ника.</summary>
public class AvatarBadge : Control
{
    public Color SurfaceColor { get; set; } = Theme.ColCard;
    public Color FillColor { get; set; } = Theme.ColBlueDim;
    public Color TextColor { get; set; } = Theme.ColBlue;

    string initial = "?";
    public string Initial
    {
        get => initial;
        set { initial = string.IsNullOrEmpty(value) ? "?" : value; Invalidate(); }
    }

    public AvatarBadge()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Size = new Size(44, 44);
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        int d = Math.Min(Width, Height) - 1;
        var circle = new Rectangle((Width - d) / 2, (Height - d) / 2, d, d);
        using (var brush = new SolidBrush(FillColor))
            g.FillEllipse(brush, circle);

        using var pen = new Pen(Theme.Blend(FillColor, TextColor, 0.35f));
        g.DrawEllipse(pen, circle);

        using var initialFont = new Font("Segoe UI Semibold", Math.Max(7f, d * 0.38f), FontStyle.Bold);
        TextRenderer.DrawText(g, Initial, initialFont, circle, TextColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPrefix);
    }
}

/// <summary>Прогресс-бар с плавным заполнением и неопределённым режимом.</summary>
public class FlatProgressBar : Control
{
    readonly System.Windows.Forms.Timer timer = new() { Interval = 25 };
    double value;
    bool indeterminate;
    int step;
    const int Steps = 40;

    public Color SurfaceColor { get; set; } = Theme.ColBg;
    public Color TrackColor { get; set; } = Theme.ColTrack;
    public Color BarColor { get; set; } = Theme.ColBlue;

    public double Value
    {
        get => value;
        set { this.value = Math.Clamp(value, 0, 100); Invalidate(); }
    }

    public bool Indeterminate
    {
        get => indeterminate;
        set
        {
            if (indeterminate == value) return;
            indeterminate = value;
            step = 0;
            if (value) timer.Start(); else timer.Stop();
            Invalidate();
        }
    }

    public FlatProgressBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 8;
        timer.Tick += (_, _) =>
        {
            step = (step + 1) % (Steps + 1);
            Invalidate();
        };
        Disposed += (_, _) => timer.Dispose();
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var track = Theme.RoundRect(r, Height / 2);
        using (var brush = new SolidBrush(TrackColor))
            g.FillPath(brush, track);

        g.SetClip(track);
        using var brush2 = new SolidBrush(BarColor);

        if (indeterminate)
        {
            int segW = Math.Max(28, (int)(Width * 0.30));
            double t = step / (double)Steps;
            int x = (int)(-segW + (Width + segW) * t);
            var seg = new Rectangle(x, 0, segW, Height - 1);
            using var segPath = Theme.RoundRect(seg, Height / 2);
            g.FillPath(brush2, segPath);
        }
        else if (value > 0)
        {
            int w = (int)Math.Round((Width - 1) * Math.Clamp(value / 100.0, 0, 1));
            var fill = new Rectangle(0, 0, Math.Max(w, Height), Height - 1);
            using var fillPath = Theme.RoundRect(fill, Height / 2);
            g.FillPath(brush2, fillPath);
        }
    }
}
