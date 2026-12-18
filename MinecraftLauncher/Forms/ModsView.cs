using MinecraftLauncher.Core;

namespace MinecraftLauncher.Forms;

/// <summary>Страница модов выбранной сборки: поиск в Modrinth и установленные файлы.</summary>
public class ModsView : Panel
{
    BuildInfo build;

    readonly Label title, subtitle, resultsTitle, installedTitle, status;
    readonly FieldPanel searchField;
    readonly TextBox searchBox;
    readonly RoundedButton searchBtn;
    readonly RoundedPanel resultsCard, installedCard;
    readonly FlowLayoutPanel resultsList, installedList;

    int searchGeneration;
    bool busy;

    public ModsView()
    {
        DoubleBuffered = true;
        BackColor = Theme.ColBg;
        Font = Theme.FontBody;

        title = Theme.MakeLabel("", Theme.FontTitle, Theme.ColText, new Point(28, 22));
        subtitle = Theme.MakeLabel("", Theme.FontSmall, Theme.ColMuted, new Point(30, 60));
        title.Visible = !Theme.IsDiscord;
        subtitle.Visible = !Theme.IsDiscord;

        searchField = new FieldPanel { SurfaceColor = Theme.ColBg };
        searchBox = searchField.Box;
        searchBox.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _ = SearchAsync(); } };

        searchBtn = Theme.MakeButton("", Theme.ColBlue, new Rectangle(0, 0, 104, 36), Theme.ColBg, 9);
        searchBtn.Font = Theme.FontSmall;
        searchBtn.Click += (_, _) => _ = SearchAsync();

        resultsCard = Theme.MakeCard(new Rectangle(28, 148, 600, 260), Theme.ColBg);
        resultsTitle = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(16, 10));

        resultsList = MakeFlowList();
        resultsList.Bounds = new Rectangle(10, 34, 580, 216);
        resultsCard.Controls.AddRange(new Control[] { resultsTitle, resultsList });

        installedCard = Theme.MakeCard(new Rectangle(28, 424, 600, 160), Theme.ColBg);
        installedTitle = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(16, 10));

        installedList = MakeFlowList();
        installedList.Bounds = new Rectangle(10, 34, 580, 116);
        installedCard.Controls.AddRange(new Control[] { installedTitle, installedList });

        status = Theme.MakeLabel("", Theme.FontSmall, Theme.ColMuted, new Point(30, 600));
        status.AutoSize = false;
        status.Height = 20;
        status.AutoEllipsis = true;

        Controls.AddRange(new Control[]
        {
            title, subtitle, searchField, searchBtn, resultsCard, installedCard, status,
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
        title.Text = Strings.T("mods_title");
        searchBtn.Text = Strings.T("mods_find");
        resultsTitle.Text = Strings.T("mods_results");
        installedTitle.Text = Strings.T("mods_installed");
        UpdateSubtitle();
        RefreshInstalledMods();
    }

    public void SetBuild(BuildInfo value)
    {
        build = value;
        UpdateSubtitle();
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

    void UpdateSubtitle()
    {
        subtitle.Text = build == null ? "" : build.FolderDisplay;
    }

    void LayoutMods()
    {
        int w = ClientSize.Width;
        int h = ClientSize.Height;
        if (w < 400 || h < 320) return;

        bool discord = Theme.IsDiscord;
        int pad = discord ? 16 : 28;
        int top = discord ? 16 : 96;

        if (!discord)
        {
            title.Location = new Point(pad, 22);
            subtitle.Location = new Point(pad + 2, 60);
        }

        int searchW = Math.Max(160, w - pad * 2 - 116);
        searchField.SetBounds(pad, top, searchW, 36);
        searchBtn.Location = new Point(pad + searchW + 12, top);
        searchBtn.Size = new Size(104, 36);

        int contentTop = top + 52;
        int bottom = h - 36;
        int available = Math.Max(220, bottom - contentTop);
        int resultsH = (int)(available * 0.62);
        int installedH = available - resultsH - 12;
        int innerW = w - pad * 2;

        resultsCard.Bounds = new Rectangle(pad, contentTop, innerW, resultsH);
        installedCard.Bounds = new Rectangle(pad, contentTop + resultsH + 12, innerW, installedH);

        resultsList.SetBounds(10, 34, resultsCard.Width - 20, resultsCard.Height - 44);
        installedList.SetBounds(10, 34, installedCard.Width - 20, installedCard.Height - 44);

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
            if (c is Label) { c.Width = width; continue; }
            c.Width = width;
            foreach (Control child in c.Controls)
                if (child is RoundedButton btn && btn.Anchor.HasFlag(AnchorStyles.Right))
                    btn.Left = c.Width - btn.Width - 10;
        }
    }

    void ClearResults()
    {
        resultsList.Controls.Clear();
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
        var row = new RoundedPanel
        {
            Width = Math.Max(160, resultsList.ClientSize.Width - 26),
            Height = 76,
            Radius = Math.Min(8, Theme.CardRadius),
            BackColor = Theme.ColCard,
            SurfaceColor = Theme.ColCard,
            BorderColor = Theme.ColBorder,
            Margin = new Padding(0, 0, 0, 8),
        };

        var badge = new AvatarBadge
        {
            Bounds = new Rectangle(10, 10, 36, 36),
            SurfaceColor = Theme.ColCard,
            Initial = string.IsNullOrEmpty(hit.Title) ? "?" : char.ToUpperInvariant(hit.Title[0]).ToString(),
            FillColor = Theme.ColBlueDim,
            TextColor = Theme.ColBlue,
        };

        var name = Theme.MakeLabel(hit.Title, Theme.FontSmall, Theme.ColText, new Point(56, 8));
        name.AutoSize = false;
        name.Width = Math.Max(80, row.Width - 56 - 132);
        name.Height = 20;
        name.AutoEllipsis = true;
        name.Font = new Font(Theme.FontSmall, FontStyle.Bold);

        var desc = Theme.MakeLabel(hit.Description, Theme.FontTiny, Theme.ColMuted, new Point(56, 28));
        desc.AutoSize = false;
        desc.Width = Math.Max(80, row.Width - 56 - 132);
        desc.Height = 18;
        desc.AutoEllipsis = true;

        var downloads = Theme.MakeLabel(Strings.T("mods_downloads", hit.Downloads), Theme.FontTiny,
                                        Theme.ColMuted, new Point(56, 48));

        var install = Theme.MakeButton(Strings.T("mods_install"), Theme.ColBlue,
                                       new Rectangle(row.Width - 122, 21, 112, 32), Theme.ColCard, 8);
        install.Font = new Font(Theme.FontTiny, FontStyle.Bold);
        install.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        install.Click += async (_, _) => await InstallAsync(hit, install);

        row.Controls.AddRange(new Control[] { badge, name, desc, downloads, install });
        return row;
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
            Margin = new Padding(0, 0, 0, 6),
        };

        var label = Theme.MakeLabel(name, Theme.FontSmall, Theme.ColText, new Point(12, 12));
        label.AutoSize = false;
        label.Width = Math.Max(80, row.Width - 110);
        label.Height = 20;
        label.AutoEllipsis = true;

        var remove = Theme.MakeButton(Strings.T("mods_remove"), Theme.ColField,
                                      new Rectangle(row.Width - 88, 8, 78, 28), Theme.ColCard, 7);
        remove.Font = Theme.FontTiny;
        remove.ForeColor = Theme.ColMuted;
        remove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        remove.Click += (_, _) => RemoveMod(path, name);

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
}
