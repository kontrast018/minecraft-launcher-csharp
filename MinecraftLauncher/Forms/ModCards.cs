using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MinecraftLauncher.Core;

namespace MinecraftLauncher.Forms;

/// <summary>Круглая аватарка мода: иконка с Modrinth или первая буква названия как запасной вариант.</summary>
public sealed class ModAvatar : Control
{
    Image icon;

    public Color SurfaceColor { get; set; } = Theme.ColCard;
    public Color FillColor { get; set; } = Theme.ColBlueDim;
    public Color TextColor { get; set; } = Theme.ColBlue;

    string initial = "?";
    public string Initial
    {
        get => initial;
        set { initial = string.IsNullOrEmpty(value) ? "?" : value; Invalidate(); }
    }

    public bool HasIcon => icon != null;

    public ModAvatar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        TabStop = false;
    }

    public void SetIcon(Image image)
    {
        if (image == null || ReferenceEquals(icon, image)) return;
        icon = image;
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(SurfaceColor);

        int d = Math.Min(Width, Height) - 1;
        var circle = new Rectangle((Width - d) / 2, (Height - d) / 2, d, d);

        using (var fill = new SolidBrush(FillColor))
            g.FillEllipse(fill, circle);

        if (icon != null)
        {
            using var clip = new GraphicsPath();
            clip.AddEllipse(circle);
            var state = g.Save();
            g.SetClip(clip);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(icon, circle);
            g.Restore(state);
        }
        else
        {
            using var initialFont = new Font("Segoe UI Semibold", Math.Max(7f, d * 0.38f), FontStyle.Bold);
            TextRenderer.DrawText(g, initial, initialFont, circle, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        using var pen = new Pen(icon != null
            ? Theme.Blend(Theme.ColBorder, Theme.ColText, 0.18f)
            : Theme.Blend(FillColor, TextColor, 0.35f));
        g.DrawEllipse(pen, circle);
    }
}

/// <summary>Карточка результата поиска мода: аватарка, название, загрузки и раскрываемое по клику описание.</summary>
public sealed class ModResultRow : RoundedPanel
{
    public const int HeaderHeight = 68;
    const int AvatarSize = 44;
    const int TextLeft = 68;
    const int DescTop = 78;
    const int DescBottomPad = 12;
    const int InstallWidth = 112;
    const int InstallHeight = 32;
    const int ArrowWidth = 18;

    readonly string description;
    readonly bool canExpand;
    readonly ModAvatar avatar;
    readonly Label name, downloads, arrow, desc;
    readonly RoundedButton install;
    bool expanded;

    public ModHit Hit { get; }
    public ModAvatar Avatar => avatar;
    public RoundedButton InstallButton => install;
    public bool CanExpand => canExpand;
    public bool Expanded => expanded;
    public string DescriptionText => desc.Text;

    public event EventHandler ToggleRequested;

    public ModResultRow(ModHit hit, int width)
    {
        Hit = hit;
        description = hit.Description ?? "";
        canExpand = !string.IsNullOrWhiteSpace(description);

        Width = Math.Max(160, width);
        Height = HeaderHeight;
        Radius = Theme.CardRadius;
        BackColor = Theme.ColCard;
        SurfaceColor = Theme.ColCard;
        BorderColor = Theme.ColBorder;
        HoverColor = Theme.ColCardHover;
        HoverBorderColor = Theme.Blend(Theme.ColBorder, Theme.ColText, 0.22f);

        avatar = new ModAvatar
        {
            Bounds = new Rectangle(12, (HeaderHeight - AvatarSize) / 2, AvatarSize, AvatarSize),
            SurfaceColor = Theme.ColCard,
            FillColor = Theme.ColBlueDim,
            TextColor = Theme.ColBlue,
            Initial = string.IsNullOrEmpty(hit.Title) ? "?" : char.ToUpperInvariant(hit.Title[0]).ToString(),
        };

        name = Theme.MakeLabel(hit.Title ?? "", Theme.FontLabel, Theme.ColText, new Point(TextLeft, 12));
        name.AutoSize = false;
        name.Height = 20;
        name.AutoEllipsis = true;
        name.BackColor = Theme.ColCard;

        downloads = Theme.MakeLabel(Strings.T("mods_downloads", hit.Downloads), Theme.FontTiny,
                                    Theme.ColMuted, new Point(TextLeft, 34));
        downloads.AutoSize = false;
        downloads.Height = 17;
        downloads.AutoEllipsis = true;
        downloads.BackColor = Theme.ColCard;

        arrow = new Label
        {
            Text = "▾",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = Theme.ColMuted,
            BackColor = Theme.ColCard,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Visible = canExpand,
        };

        desc = new Label
        {
            Text = description,
            Font = Theme.FontSmall,
            ForeColor = Theme.ColMuted,
            BackColor = Theme.ColCard,
            AutoSize = true,
            Visible = false,
            Location = new Point(TextLeft, DescTop),
            MaximumSize = new Size(Math.Max(80, Width - TextLeft - 16), 0),
        };

        install = Theme.MakeButton(Strings.T("mods_install"), Theme.ColBlue,
                                   new Rectangle(Width - 10 - InstallWidth, (HeaderHeight - InstallHeight) / 2,
                                                 InstallWidth, InstallHeight), Theme.ColCard, 8);
        install.Font = new Font(Theme.FontTiny, FontStyle.Bold);

        Controls.AddRange(new Control[] { avatar, name, downloads, arrow, desc, install });

        foreach (var target in new Control[] { this, avatar, name, downloads, arrow, desc, install })
        {
            target.MouseEnter += (_, _) => SetHover(true);
            target.MouseLeave += (_, _) => RefreshHover();
        }

        if (canExpand)
        {
            foreach (var target in new Control[] { this, avatar, name, downloads, arrow, desc })
            {
                target.Cursor = Cursors.Hand;
                target.Click += OnToggleClick;
            }
        }

        LayoutContents();
        if (!string.IsNullOrWhiteSpace(hit.IconUrl))
            _ = LoadIconAsync(hit.IconUrl);
    }

    public override void SetHover(bool value)
    {
        base.SetHover(value);
        bool expandedSurface = Hovered;
        var surface = expandedSurface ? Theme.ColCardHover : Theme.ColCard;
        if (avatar.SurfaceColor == surface) return;

        avatar.SurfaceColor = surface;
        avatar.Invalidate();
        name.BackColor = surface;
        downloads.BackColor = surface;
        arrow.BackColor = surface;
        desc.BackColor = surface;
        install.SurfaceColor = surface;
        install.Invalidate();
    }

    public void SetExpanded(bool value)
    {
        if (!canExpand || expanded == value) return;
        expanded = value;
        desc.Visible = expanded;
        arrow.Text = expanded ? "▴" : "▾";
        LayoutContents();
        Invalidate();
    }

    public void SetToggleToolTip(ToolTip tips, string text)
    {
        if (!canExpand || tips == null) return;
        tips.SetToolTip(this, text);
        tips.SetToolTip(avatar, text);
        tips.SetToolTip(name, text);
        tips.SetToolTip(downloads, text);
        tips.SetToolTip(arrow, text);
        tips.SetToolTip(desc, text);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutContents();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!expanded) return;

        using var pen = new Pen(Theme.Blend(Theme.ColBorder, Theme.ColCard, 0.30f));
        e.Graphics.DrawLine(pen, TextLeft, HeaderHeight, Width - 16, HeaderHeight);
    }

    void LayoutContents()
    {
        if (avatar == null || install == null) return;

        int w = Math.Max(160, Width);
        avatar.SetBounds(12, (HeaderHeight - AvatarSize) / 2, AvatarSize, AvatarSize);

        int installLeft = Math.Max(TextLeft + 84, w - 10 - InstallWidth);
        install.SetBounds(installLeft, (HeaderHeight - InstallHeight) / 2, InstallWidth, InstallHeight);

        int arrowLeft = Math.Max(TextLeft + 50, installLeft - 22);
        arrow.SetBounds(arrowLeft, (HeaderHeight - 18) / 2, ArrowWidth, 18);

        int textWidth = Math.Max(40, arrowLeft - TextLeft - 4);
        name.SetBounds(TextLeft, 12, textWidth, 20);
        downloads.SetBounds(TextLeft, 34, textWidth, 17);

        int descWidth = Math.Max(80, w - TextLeft - 16);
        desc.MaximumSize = new Size(descWidth, 0);
        desc.Location = new Point(TextLeft, DescTop);
        int descHeight = Math.Max(18, desc.PreferredSize.Height);

        if (expanded)
        {
            int targetHeight = DescTop + descHeight + DescBottomPad;
            if (Height != targetHeight) Height = targetHeight;
        }
        else if (Height != HeaderHeight)
        {
            Height = HeaderHeight;
        }
    }

    void OnToggleClick(object sender, EventArgs e) => ToggleRequested?.Invoke(this, EventArgs.Empty);

    async Task LoadIconAsync(string url)
    {
        var image = await ModIcons.GetAsync(url);
        if (image == null || IsDisposed || avatar.IsDisposed) return;

        void Apply()
        {
            if (!IsDisposed && !avatar.IsDisposed)
                avatar.SetIcon(image);
        }

        if (avatar.InvokeRequired)
        {
            try { avatar.BeginInvoke((Action)Apply); } catch { /* форма уже закрывается */ }
        }
        else
        {
            Apply();
        }
    }
}
