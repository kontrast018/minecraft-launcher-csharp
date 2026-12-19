using MinecraftLauncher.Core;

namespace MinecraftLauncher.Forms;

/// <summary>Страница модов выбранной сборки: поиск в Modrinth и установленные файлы.</summary>
public class ModsView : Panel
{
    BuildInfo build;

    readonly Label resultsTitle, installedTitle, status;
    readonly Label searchPlaceholder;
    readonly FieldPanel searchField;
    readonly TextBox searchBox;
    readonly RoundedButton searchBtn;
    readonly RoundedPanel resultsCard, installedCard;
    readonly FlowLayoutPanel resultsList, installedList;

    int searchGeneration;
    bool busy;
    readonly ToolTip tips = new() { BackColor = Theme.ColField, ForeColor = Theme.ColText };

    public ModsView()
    {
        DoubleBuffered = true;
        BackColor = Theme.ColBg;
        Font = Theme.FontBody;

        searchField = new FieldPanel { SurfaceColor = Theme.ColBg };
        searchBox = searchField.Box;
        searchBox.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _ = SearchAsync(); } };

        searchPlaceholder = new Label
        {
            AutoSize = false,
            BackColor = Theme.ColField,
            ForeColor = Theme.ColMuted,
            Font = Theme.FontBody,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.IBeam,
        };
        searchPlaceholder.Click += (_, _) => FocusSearch();
        searchField.Controls.Add(searchPlaceholder);
        searchPlaceholder.BringToFront();
        searchBox.TextChanged += (_, _) => UpdatePlaceholder();
        searchBox.Enter += (_, _) => UpdatePlaceholder();
        searchBox.Leave += (_, _) => UpdatePlaceholder();
        searchField.Resize += (_, _) => LayoutPlaceholder();

        searchBtn = Theme.MakeButton("", Theme.ColBlue, new Rectangle(0, 0, 108, 36), Theme.ColBg, 8);
        searchBtn.Click += (_, _) => _ = SearchAsync();

        resultsCard = Theme.MakeCard(new Rectangle(28, 148, 600, 260), Theme.ColBg);
        resultsTitle = Theme.MakeLabel("", Theme.FontCaption, Theme.ColMuted, new Point(16, 11));
        resultsCard.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Blend(Theme.ColBorder, Theme.ColCard, 0.55f));
            e.Graphics.DrawLine(pen, 16, 34, resultsCard.Width - 16, 34);
        };

        resultsList = MakeFlowList();
        resultsList.Bounds = new Rectangle(10, 40, 580, 210);
        resultsCard.Controls.AddRange(new Control[] { resultsTitle, resultsList });

        installedCard = Theme.MakeCard(new Rectangle(28, 424, 600, 160), Theme.ColBg);
        installedTitle = Theme.MakeLabel("", Theme.FontCaption, Theme.ColMuted, new Point(16, 11));
        installedCard.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Blend(Theme.ColBorder, Theme.ColCard, 0.55f));
            e.Graphics.DrawLine(pen, 16, 34, installedCard.Width - 16, 34);
        };

        installedList = MakeFlowList();
        installedList.Bounds = new Rectangle(10, 40, 580, 110);
        installedCard.Controls.AddRange(new Control[] { installedTitle, installedList });

        status = Theme.MakeLabel("", Theme.FontSmall, Theme.ColMuted, new Point(30, 600));
        status.AutoSize = false;
        status.Height = 20;
        status.AutoEllipsis = true;

        Controls.AddRange(new Control[]
        {
            searchField, searchBtn, resultsCard, installedCard, status,
        });

        Resize += (_, _) => LayoutMods();
        LayoutMods();
    }

    static FlowLayoutPanel MakeFlowList()
    {
        var list = new FlowLayoutPanel
        {
            AutoScroll = true,
            WrapContents = false,
            FlowDirection = FlowDirection.TopDown,
            BackColor = Theme.ColCard,
            Padding = new Padding(0),
            Margin = new Padding(0),
        };
        list.HandleCreated += (_, _) => DarkMode.ApplyTo(list);
        return list;
    }

    public void ApplyTexts()
    {
        searchBtn.Text = Strings.T("mods_find");
        searchPlaceholder.Text = Strings.T("mods_search_placeholder");
        resultsTitle.Text = Strings.T("mods_results");
        installedTitle.Text = Strings.T("mods_installed");
        UpdatePlaceholder();
        RefreshInstalledMods();
    }

    void UpdatePlaceholder()
    {
        if (searchPlaceholder == null) return;
        searchPlaceholder.Visible = searchBox.TextLength == 0 && !searchBox.Focused;
    }

    void LayoutPlaceholder()
    {
        if (searchPlaceholder == null) return;
        int y = Math.Max(4, (searchField.Height - 22) / 2);
        searchPlaceholder.SetBounds(12, y, Math.Max(20, searchField.Width - 24), 22);
    }

    public void FocusSearch()
    {
        if (!searchBox.CanFocus) return;
        searchBox.Focus();
        searchBox.SelectAll();
        UpdatePlaceholder();
    }

    public void SetBuild(BuildInfo value)
    {
        build = value;
        ClearResults();
        RefreshInstalledMods();

        bool supports = build != null && Loaders.SupportsMods(build.Loader);
        searchBtn.Enabled = supports && !busy;
        searchBox.Enabled = supports && !busy;

        if (build == null)
            SetStatus(Strings.T("build_need"), false);
        else if (!supports)
            SetStatus(Strings.T("mods_need_loader"), false);
        else
            SetStatus(Strings.T("mods_search_hint"), false);
    }

    public void SetBusy(bool value)
    {
        busy = value;
        bool supports = build != null && Loaders.SupportsMods(build.Loader);
        searchBtn.Enabled = supports && !value;
        searchBox.Enabled = supports && !value;
    }

    void LayoutMods()
    {
        int w = ClientSize.Width;
        int h = ClientSize.Height;
        if (w < 400 || h < 320) return;

        const int pad = 16;
        const int top = 16;

        int searchW = Math.Max(160, w - pad * 2 - searchBtn.Width - 12);
        searchField.SetBounds(pad, top, searchW, 36);
        LayoutPlaceholder();
        searchBtn.Location = new Point(pad + searchW + 12, top);
        searchBtn.Size = new Size(108, 36);

        int contentTop = top + 52;
        int bottom = h - 36;
        int available = Math.Max(220, bottom - contentTop);
        int resultsH = (int)(available * 0.62);
        int installedH = available - resultsH - 12;
        int innerW = w - pad * 2;

        resultsCard.Bounds = new Rectangle(pad, contentTop, innerW, resultsH);
        installedCard.Bounds = new Rectangle(pad, contentTop + resultsH + 12, innerW, installedH);

        resultsList.SetBounds(10, 40, resultsCard.Width - 20, resultsCard.Height - 50);
        installedList.SetBounds(10, 40, installedCard.Width - 20, installedCard.Height - 50);

        status.SetBounds(pad, h - 30, innerW, 20);

        ResizeRows(resultsList);
        ResizeRows(installedList);
        Refresh();
    }

    static void ResizeRows(FlowLayoutPanel list)
    {
        int width = Math.Max(120, list.ClientSize.Width - 26);
        foreach (Control c in list.Controls)
        {
            if (c is ModResultRow row)
            {
                row.Width = width;
                continue;
            }

            c.Width = width;
            foreach (Control child in c.Controls)
                if (child is RoundedButton btn && btn.Anchor.HasFlag(AnchorStyles.Right))
                    btn.Left = c.Width - btn.Width - 10;
        }
    }

    void ClearResults()
    {
        var old = resultsList.Controls.Cast<Control>().ToList();
        resultsList.Controls.Clear();
        foreach (var control in old) control.Dispose();
    }

    void ShowEmpty(string text)
    {
        var label = new Label
        {
            Text = text,
            Font = Theme.FontSmall,
            ForeColor = Theme.ColMuted,
            AutoSize = false,
            Width = Math.Max(120, resultsList.ClientSize.Width - 26),
            Height = 28,
        };
        resultsList.Controls.Add(label);
    }

    async Task SearchAsync()
    {
        if (busy || build == null) return;
        if (!Loaders.SupportsMods(build.Loader))
        {
            SetStatus(Strings.T("mods_need_loader"), false);
            return;
        }

        var query = searchBox.Text.Trim();
        if (query.Length == 0) return;

        int my = ++searchGeneration;
        SetStatus(Strings.T("mods_searching"), false);
        searchBtn.Enabled = false;
        ClearResults();

        try
        {
            var hits = await Modrinth.SearchAsync(build, query);
            if (my != searchGeneration || IsDisposed) return;

            if (hits.Count == 0)
            {
                ShowEmpty(Strings.T("mods_no_results"));
                SetStatus(Strings.T("mods_no_results"), false);
                return;
            }

            foreach (var hit in hits)
                resultsList.Controls.Add(MakeResultRow(hit));

            ResizeRows(resultsList);
            SetStatus(Strings.T("mods_found", hits.Count), false);
        }
        catch (Exception ex)
        {
            if (my != searchGeneration || IsDisposed) return;
            ShowEmpty(ex.Message);
            SetStatus(Strings.T("mods_error", ex.Message), true);
        }
        finally
        {
            if (my == searchGeneration && !IsDisposed)
                searchBtn.Enabled = build != null && Loaders.SupportsMods(build.Loader) && !busy;
        }
    }

    Control MakeResultRow(ModHit hit)
    {
        var row = new ModResultRow(hit, Math.Max(160, resultsList.ClientSize.Width - 26));
        row.InstallButton.Click += async (_, _) => await InstallAsync(hit, row.InstallButton);
        row.ToggleRequested += (_, _) => ToggleResultRow(row);
        row.SetToggleToolTip(tips, Strings.T("mods_show_description"));
        return row;
    }

    void ToggleResultRow(ModResultRow row)
    {
        if (row == null || !row.CanExpand) return;

        bool expand = !row.Expanded;
        if (expand)
        {
            foreach (var other in resultsList.Controls.OfType<ModResultRow>())
            {
                if (other == row || !other.Expanded) continue;
                other.SetExpanded(false);
                other.SetToggleToolTip(tips, Strings.T("mods_show_description"));
            }
        }

        row.SetExpanded(expand);
        row.SetToggleToolTip(tips, Strings.T(expand ? "mods_hide_description" : "mods_show_description"));
        resultsList.PerformLayout();
        if (expand) resultsList.ScrollControlIntoView(row);
    }

    async Task InstallAsync(ModHit hit, RoundedButton button)
    {
        if (build == null || busy) return;

        button.Enabled = false;
        button.Text = "…";
        SetStatus(Strings.T("mods_installing", hit.Title), false);

        try
        {
            int count = await Modrinth.InstallAsync(build, hit.Id, m => SetStatus(m, false));
            RefreshInstalledMods();
            SetStatus(Strings.T("mods_added", count), false);
        }
        catch (Exception ex)
        {
            SetStatus(Strings.T("mods_error", ex.Message), true);
        }
        finally
        {
            if (!button.IsDisposed)
            {
                button.Text = Strings.T("mods_install");
                button.Enabled = true;
            }
        }
    }

    public void RefreshInstalledMods()
    {
        installedList.Controls.Clear();
        if (build == null) return;

        var dir = Path.Combine(BuildStore.DirOf(build), "mods");
        var files = Directory.Exists(dir)
            ? Directory.GetFiles(dir, "*.jar").OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase).ToList()
            : new List<string>();

        if (files.Count == 0)
        {
            installedList.Controls.Add(new Label
            {
                Text = Strings.T("mods_none"),
                Font = Theme.FontSmall,
                ForeColor = Theme.ColMuted,
                AutoSize = false,
                Width = Math.Max(120, installedList.ClientSize.Width - 26),
                Height = 26,
            });
            return;
        }

        foreach (var file in files)
            installedList.Controls.Add(MakeInstalledRow(file));

        ResizeRows(installedList);
    }

    Control MakeInstalledRow(string path)
    {
        var name = Path.GetFileName(path);
        var row = new RoundedPanel
        {
            Width = Math.Max(160, installedList.ClientSize.Width - 26),
            Height = 44,
            Radius = Math.Min(8, Theme.CardRadius),
            BackColor = Theme.ColCard,
            SurfaceColor = Theme.ColCard,
            BorderColor = Theme.ColBorder,
            HoverColor = Theme.ColCardHover,
            HoverBorderColor = Theme.Blend(Theme.ColBorder, Theme.ColText, 0.22f),
            Margin = new Padding(0, 0, 0, 8),
        };

        var label = Theme.MakeLabel(name, Theme.FontSmall, Theme.ColText, new Point(14, 12));
        label.AutoSize = false;
        label.BackColor = Theme.ColCard;
        label.Width = Math.Max(80, row.Width - 114);
        label.Height = 20;
        label.AutoEllipsis = true;

        var remove = Theme.MakeButton(Strings.T("mods_remove"), Theme.ColField,
                                      new Rectangle(row.Width - 90, 8, 78, 28), Theme.ColCard, 7);
        remove.Font = Theme.FontTiny;
        remove.ForeColor = Theme.ColMuted;
        remove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        remove.Click += (_, _) => RemoveMod(path, name);

        void SyncInstalledHover()
        {
            bool on = row.ClientRectangle.Contains(row.PointToClient(Cursor.Position));
            row.SetHover(on);
            remove.SurfaceColor = on ? Theme.ColCardHover : Theme.ColCard;
            remove.Invalidate();
        }

        row.MouseEnter += (_, _) => SyncInstalledHover();
        row.MouseLeave += (_, _) => SyncInstalledHover();
        label.MouseEnter += (_, _) => SyncInstalledHover();
        label.MouseLeave += (_, _) => SyncInstalledHover();
        remove.MouseEnter += (_, _) => SyncInstalledHover();
        remove.MouseLeave += (_, _) => SyncInstalledHover();

        row.Controls.AddRange(new Control[] { label, remove });
        return row;
    }

    void RemoveMod(string path, string name)
    {
        try
        {
            File.Delete(path);
            RefreshInstalledMods();
            SetStatus(Strings.T("mods_removed", name), false);
        }
        catch (Exception ex)
        {
            SetStatus(Strings.T("mods_error", ex.Message), true);
        }
    }

    void SetStatus(string text, bool error)
    {
        status.Text = text;
        status.ForeColor = error ? Theme.ColRed : Theme.ColMuted;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) tips.Dispose();
        base.Dispose(disposing);
    }
}
