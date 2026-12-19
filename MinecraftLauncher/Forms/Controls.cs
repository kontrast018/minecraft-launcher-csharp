using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MinecraftLauncher.Forms;

/// <summary>Тёмное текстовое поле со скруглённой рамкой.</summary>
public class FieldPanel : RoundedPanel
{
    public TextBox Box { get; private set; }

    bool focused, hovered;

    public FieldPanel()
    {
        Radius = Theme.InputRadius;
        BackColor = Theme.ColField;
        BorderColor = Theme.ColBorder;
        SurfaceColor = Theme.ColCard;

        Box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = Theme.ColField,
            ForeColor = Theme.ColText,
            Font = Theme.FontBody,
        };
        Box.GotFocus += (_, _) => { focused = true; UpdateBorder(); };
        Box.LostFocus += (_, _) => { focused = false; UpdateBorder(); };
        Box.MouseEnter += (_, _) => { hovered = true; UpdateBorder(); };
        Box.MouseLeave += (_, _) => { hovered = false; UpdateBorder(); };
        MouseEnter += (_, _) => { hovered = true; UpdateBorder(); };
        MouseLeave += (_, _) => { hovered = false; UpdateBorder(); };
        Controls.Add(Box);
    }

    void UpdateBorder()
    {
        BorderColor = focused ? Theme.ColBlue
            : hovered ? Theme.Blend(Theme.ColBorder, Theme.ColText, 0.28f)
            : Theme.ColBorder;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Box == null) return;
        Box.SetBounds(12, Math.Max(5, (Height - Box.PreferredHeight) / 2),
                      Math.Max(20, Width - 24), Box.PreferredHeight);
    }
}

/// <summary>Выпадающий список в стиле темы: поле-кнопка и собственный попап.</summary>
public class DropDownButton : Control
{
    readonly List<string> items = new();
    int selectedIndex = -1;
    bool hover, open, pendingOpen;

    public event EventHandler SelectionChanged;

    public Color SurfaceColor { get; set; } = Theme.ColCard;
    public Color FieldColor { get; set; } = Theme.ColField;
    public Color BorderColor { get; set; } = Theme.ColBorder;
    public int Radius { get; set; } = Theme.InputRadius;

    public DropDownButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 34;
        Font = Theme.FontBody;
        ForeColor = Theme.ColText;
        Cursor = Cursors.Hand;
    }

    public string SelectedItem =>
        selectedIndex >= 0 && selectedIndex < items.Count ? items[selectedIndex] : null;

    public int ItemCount => items.Count;

    public int SelectedIndex
    {
        get => selectedIndex;
        set
        {
            int next = value < 0 || value >= items.Count ? -1 : value;
            if (next == selectedIndex) return;
            selectedIndex = next;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetItems(IEnumerable<string> values)
    {
        items.Clear();
        items.AddRange(values);
        selectedIndex = -1;
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Theme.RoundRect(r, Radius);

        var fieldFill = hover || open ? Theme.Blend(FieldColor, Color.White, 0.04f) : FieldColor;
        using (var fill = new SolidBrush(fieldFill))
            g.FillPath(fill, path);

        Color border = !Enabled ? Theme.ColBorder
                     : open || hover ? Theme.ColBlue
                     : BorderColor;
        using (var pen = new Pen(border))
            g.DrawPath(pen, path);

        var textRect = new Rectangle(12, 0, Width - 44, Height);
        TextRenderer.DrawText(g, SelectedItem ?? "", Font, textRect,
            Enabled ? Theme.ColText : Theme.ColMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        var chevron = new Rectangle(Width - 30, 0, 20, Height);
        Color chevronColor = !Enabled ? Theme.ColBorder
                           : open || hover ? Theme.ColText
                           : Theme.ColMuted;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var pen = new Pen(chevronColor, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            float cx = chevron.X + chevron.Width / 2f;
            float cy = chevron.Y + chevron.Height / 2f;
            float dy = open ? -2.5f : 2.5f;
            g.DrawLines(pen, new[]
            {
                new PointF(cx - 4f, cy - dy),
                new PointF(cx, cy + dy),
                new PointF(cx + 4f, cy - dy),
            });
        }
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnabledChanged(EventArgs e) { hover = false; Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled) pendingOpen = true;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || !pendingOpen) return;
        pendingOpen = false;
        // Показываем попап после завершения обработки клика, иначе он тут же закрывается.
        BeginInvoke(new Action(TogglePopup));
    }

    void TogglePopup()
    {
        if (open || IsDisposed || !Enabled) return;
        if (items.Count == 0) return;

        var list = new ListBox
        {
            Width = Math.Max(Width, 220),
            Height = Math.Min(340, Math.Max(56, items.Count * 30 + 10)),
            BorderStyle = BorderStyle.None,
            BackColor = Theme.ColField,
            ForeColor = Theme.ColText,
            Font = Theme.FontBody,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 30,
            IntegralHeight = false,
        };
        list.Items.AddRange(items.Cast<object>().ToArray());
        list.SelectedIndex = selectedIndex;
        list.DrawItem += (_, de) => DrawListItem(list, de);

        var host = new ToolStripControlHost(list)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false,
            Size = list.Size,
        };
        var dropDown = new ToolStripDropDown
        {
            Padding = Padding.Empty,
            AutoSize = false,
            DropShadowEnabled = true,
            BackColor = Theme.ColField,
            Renderer = new DarkMenuRenderer(),
        };
        dropDown.Items.Add(host);
        dropDown.Size = new Size(list.Width + 2, list.Height + 2);

        list.SelectedIndexChanged += (_, _) =>
        {
            if (list.SelectedIndex < 0) return;
            SelectedIndex = list.SelectedIndex;
            dropDown.Close();
        };

        list.KeyDown += (_, ke) =>
        {
            if (ke.KeyCode != Keys.Enter || list.SelectedIndex < 0) return;
            SelectedIndex = list.SelectedIndex;
            dropDown.Close();
        };

        dropDown.Closed += (_, _) =>
        {
            open = false;
            Invalidate();
            // Нельзя удалять попап внутри Closed: Windows ещё завершает его закрытие.
            BeginInvoke(new Action(() =>
            {
                if (!dropDown.IsDisposed) dropDown.Dispose();
            }));
        };

        open = true;
        Invalidate();
        dropDown.Show(this, new Point(0, Height + 4));
        DarkMode.ApplyTo(list);
        list.Focus();
    }

    static void DrawListItem(ListBox list, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var bg = new SolidBrush(Theme.ColField))
            g.FillRectangle(bg, e.Bounds);

        var row = new Rectangle(4, e.Bounds.Y + 2, list.ClientSize.Width - 9, e.Bounds.Height - 4);
        if (selected)
        {
            using var path = Theme.RoundRect(row, 5);
            using var fill = new SolidBrush(Theme.ColBlueDim);
            g.FillPath(fill, path);
        }

        var textRect = new Rectangle(16, e.Bounds.Y, list.ClientSize.Width - 46, e.Bounds.Height);
        TextRenderer.DrawText(g, list.Items[e.Index]?.ToString(), list.Font, textRect,
            selected ? Theme.ColText : Theme.ColMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (selected)
        {
            var markRect = new Rectangle(list.ClientSize.Width - 30, e.Bounds.Y, 18, e.Bounds.Height);
            TextRenderer.DrawText(g, "✓", list.Font, markRect, Theme.ColBlue,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix);
        }
    }
}

/// <summary>Слайдер в стиле темы.</summary>
public class FlatSlider : Control
{
    int minimum, maximum = 10, value;
    bool dragging;

    public event EventHandler ValueChanged;

    public Color SurfaceColor { get; set; } = Theme.ColCard;
    public Color TrackColor { get; set; } = Theme.ColTrack;
    public Color BarColor { get; set; } = Theme.ColBlue;

    public FlatSlider()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 26;
        Cursor = Cursors.Hand;
    }

    public int Minimum
    {
        get => minimum;
        set { minimum = value; Value = this.value; Invalidate(); }
    }

    public int Maximum
    {
        get => maximum;
        set { maximum = Math.Max(value, minimum); Value = this.value; Invalidate(); }
    }

    public int Value
    {
        get => value;
        set
        {
            int next = Math.Clamp(value, minimum, maximum);
            if (next == this.value) return;
            this.value = next;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    int TrackX0 => 9;
    int TrackX1 => Math.Max(TrackX0 + 1, Width - 9);

    int KnobX =>
        maximum == minimum
            ? TrackX0
            : TrackX0 + (int)Math.Round((value - minimum) / (double)(maximum - minimum) * (TrackX1 - TrackX0));

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        int cy = Height / 2;
        var track = new Rectangle(TrackX0, cy - 3, TrackX1 - TrackX0, 6);
        using (var path = Theme.RoundRect(track, 3))
        using (var brush = new SolidBrush(TrackColor))
            g.FillPath(brush, path);

        int kx = KnobX;
        if (kx > TrackX0)
        {
            var fill = new Rectangle(TrackX0, cy - 3, kx - TrackX0, 6);
            using var path = Theme.RoundRect(fill, 3);
            using var brush = new SolidBrush(BarColor);
            g.FillPath(brush, path);
        }

        bool hot = dragging || hover;
        int d = hot ? 20 : 18;
        var knob = new Rectangle(kx - d / 2, cy - d / 2, d, d);
        using (var shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            g.FillEllipse(shadow, new Rectangle(knob.X, knob.Y + 1, knob.Width, knob.Height));
        using (var brush = new SolidBrush(hot ? Theme.ColText : Color.White))
            g.FillEllipse(brush, knob);
        using (var pen = new Pen(BarColor, 2f))
            g.DrawEllipse(pen, new Rectangle(knob.X + 1, knob.Y + 1, knob.Width - 2, knob.Height - 2));
        var dot = new Rectangle(kx - 3, cy - 3, 7, 7);
        using (var brush = new SolidBrush(BarColor))
            g.FillEllipse(brush, dot);
    }

    bool hover;

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

    void SetFromX(int x)
    {
        double t = Math.Clamp((x - TrackX0) / (double)(TrackX1 - TrackX0), 0, 1);
        Value = minimum + (int)Math.Round(t * (maximum - minimum));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        dragging = true;
        Capture = true;
        SetFromX(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (dragging) SetFromX(e.X);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        dragging = false;
        Capture = false;
    }
}

/// <summary>Флажок в стиле темы.</summary>
public class FlatCheckBox : Control
{
    static readonly Font TickFont = new("Segoe UI", 9f, FontStyle.Bold);

    bool check;

    public event EventHandler CheckedChanged;

    public Color SurfaceColor { get; set; } = Theme.ColCard;

    public FlatCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Height = 24;
        Font = Theme.FontBody;
        ForeColor = Theme.ColText;
        Cursor = Cursors.Hand;
    }

    public bool Checked
    {
        get => check;
        set
        {
            if (check == value) return;
            check = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        var box = new Rectangle(0, (Height - 18) / 2, 18, 18);
        using var path = Theme.RoundRect(box, 5);
        using (var brush = new SolidBrush(check ? Theme.ColGreen : Theme.ColField))
            g.FillPath(brush, path);
        using (var pen = new Pen(check ? Theme.Blend(Theme.ColGreen, Color.White, 0.22f)
                                       : hover ? Theme.ColBlue : Theme.ColBorder))
            g.DrawPath(pen, path);

        TextRenderer.DrawText(g, Text, Font, new Rectangle(28, 0, Width - 30, Height), ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (check)
        {
            var tick = new Rectangle(box.X + 3, box.Y + 1, 12, 14);
            TextRenderer.DrawText(g, "✓", TickFont, tick,
                Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    bool hover;

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnClick(EventArgs e)
    {
        Checked = !Checked;
        base.OnClick(e);
    }
}

/// <summary>Тёмная палитра для попапа списка версий.</summary>
sealed class DarkColorTable : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground => Theme.ColField;
    public override Color ToolStripBorder => Theme.ColBorder;
    public override Color MenuBorder => Theme.ColBorder;
    public override Color MenuItemSelected => Theme.ColAccentSoft;
    public override Color MenuItemSelectedGradientBegin => Theme.ColAccentSoft;
    public override Color MenuItemSelectedGradientEnd => Theme.ColAccentSoft;
    public override Color MenuItemBorder => Theme.ColAccentSoft;
    public override Color ImageMarginGradientBegin => Theme.ColField;
    public override Color ImageMarginGradientMiddle => Theme.ColField;
    public override Color ImageMarginGradientEnd => Theme.ColField;
}

/// <summary>Рисует границу попапа цветом темы.</summary>
sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkColorTable()) { }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var pen = new Pen(Theme.ColBorder);
        e.Graphics.DrawRectangle(pen, new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1));
    }
}
