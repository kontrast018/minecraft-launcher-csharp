using System.Diagnostics;
using System.Text.RegularExpressions;
using MinecraftLauncher.Core;

namespace MinecraftLauncher.Forms;

public class MainForm : Form
{
    readonly Settings settings = Settings.Load();
    readonly AccountStore accounts = AccountStore.Load();
    readonly BuildStore builds = BuildStore.Load();

    // ----- оболочка -----
    Panel sidebar, contentHost;
    Panel serverRail, topBar, pageHost, userPanel;
    NavButton navPlay, navMods, navSettings;
    Control openFolderBtn;
    RoundedButton railLogo, railAdd;
    HolidayBadge holidayBadge;
    Label brandTitle, brandVersion, menuLabel;
    Label channelTitle, channelSubtitle, searchLabel, userName, userStatus;
    AvatarBadge userAvatar;

    // ----- страницы -----
    Panel pagePlay, pageMods, pageSettings;
    SettingsView settingsView;
    ModsView modsView;

    // ----- сборки -----
    BuildInfo currentBuild;
    List<string> releases = new();
    readonly List<RoundedButton> buildButtons = new();
    bool switchingBuild;

    readonly bool appliedHolidayEnabled;
    readonly HolidayTheme appliedHoliday;
    readonly System.Windows.Forms.Timer holidayTimer = new() { Interval = 60_000 };
    Snowfall snowfall;
    public bool RestartRequested { get; private set; }

    // ----- страница «Играть» -----
    RoundedPanel profileCard, versionCard, logCard;
    Label accountName, accountKind, versionLabel, memoryLabel, logTitle, statusLabel, percentLabel;
    AvatarBadge avatar;
    DropDownButton accountsBox, versionBox;
    TextBox logBox;
    RoundedButton msLoginBtn, offlineBtn, removeAccountBtn;
    PillLabel versionBadge;
    RoundedButton installBtn, playBtn, clearLogBtn, newBuildBtn, deleteBuildBtn;
    FlatProgressBar progress;

    List<SavedAccount> accountOrder = new();
    readonly ToolTip tips = new() { BackColor = Theme.ColField, ForeColor = Theme.ColText };
    bool busy;

    public MainForm() : this(DateTime.Today) { }

    public MainForm(DateTime today)
    {
        appliedHolidayEnabled = settings.HolidayThemes;
        appliedHoliday = appliedHolidayEnabled ? HolidayCalendar.ForDate(today) : HolidayTheme.None;
        Theme.ApplyStyle(appliedHoliday);
        Strings.Lang = settings.Language;
        if (accounts.Accounts.Count == 0)
        {
            var offline = Game.OfflineAccount("Player");
            accounts.Accounts.Add(new SavedAccount
            {
                Id = "offline:" + offline.Uuid,
                Username = offline.Username,
                Uuid = offline.Uuid,
                Type = "offline",
            });
            accounts.SelectedId = accounts.Accounts[0].Id;
            accounts.Save();
        }
        Text = "Minecraft Launcher";
        ClientSize = new Size(1000, 720);
        MinimumSize = new Size(900, 660);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.ColBg;
        ForeColor = Theme.ColText;
        Font = Theme.FontBody;
        DoubleBuffered = true;

        BuildSidebar();
        BuildPages();
        EnsureDefaultBuild();
        RefreshBuildsUi();

        Controls.Add(contentHost);
        Controls.Add(sidebar);
        if (serverRail != null) Controls.Add(serverRail);

        ApplyTexts();
        LayoutSidebar();
        ShowPage(pagePlay);
        SetupSnowfall();

        holidayTimer.Tick += (_, _) => CheckHolidayChange();
        Shown += async (_, _) =>
        {
            LayoutHolidayBadge();
            holidayTimer.Start();
            await LoadReleasesAsync();
        };
    }

    void CheckHolidayChange()
    {
        if (busy || !settings.HolidayThemes) return;
        if (HolidayCalendar.ForDate(DateTime.Now) != appliedHoliday)
        {
            holidayTimer.Stop();
            RestartRequested = true;
            Close();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        holidayTimer.Stop();
        holidayTimer.Dispose();
        snowfall?.Dispose();
        snowfall = null;
        base.OnFormClosed(e);
    }

    void EnsureDefaultBuild()
    {
        if (builds.Builds.Count == 0)
        {
            var build = new BuildInfo
            {
                Id = "b-default",
                Name = Strings.T("build_default_name"),
                GameVersion = "",
                Loader = Loaders.Vanilla,
                LoaderVersion = "",
                VersionId = "",
                Directory = "minecraft",
                CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };
            builds.Builds.Add(build);
            builds.SelectedId = build.Id;
            builds.Save();
        }

        currentBuild = builds.Selected ?? builds.Builds[0];
        builds.SelectedId = currentBuild.Id;
        modsView.SetBuild(currentBuild);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkMode.ApplyTitleBar(this);
    }

    // ================= построение =================

    Rectangle SidebarArtArea()
    {
        int w = sidebar?.ClientSize.Width ?? 0;
        int h = sidebar?.ClientSize.Height ?? 0;
        return new Rectangle(0, 236, w, Math.Max(0, h - 236 - 124));
    }

    HolidayBadge CreateHolidayBadge(bool compact, Color surface)
    {
        var badge = new HolidayBadge
        {
            SurfaceColor = surface,
            FillColor = Theme.Blend(Theme.ColBlue, Theme.ColBg, 0.78f),
            BorderColor = Theme.Blend(Theme.ColBlue, Theme.ColBg, 0.32f),
            TextColor = Theme.ColText,
        };
        badge.Configure(Theme.Holiday, compact,
            Strings.T("holiday_" + HolidayCalendar.Key(Theme.Holiday)));
        return badge;
    }

    void LayoutHolidayBadge()
    {
        if (holidayBadge == null || topBar == null) return;
        holidayBadge.Left = Math.Max(8, topBar.ClientSize.Width - holidayBadge.Width - 14);
        holidayBadge.Top = Math.Max(0, (topBar.ClientSize.Height - holidayBadge.Height) / 2);
    }

    void FocusQuickSearch()
    {
        ShowPage(pageMods);
        modsView?.FocusSearch();
    }

    void SetupSnowfall()
    {
        if (Theme.Holiday != HolidayTheme.NewYear) return;

        snowfall = new Snowfall(this);
        snowfall.Attach(sidebar);
        snowfall.Attach(pagePlay);
        snowfall.Attach(modsView);
        snowfall.Attach(settingsView);
        snowfall.Attach(serverRail);
        snowfall.Attach(topBar);
        snowfall.Attach(userPanel);
    }

    void BuildSidebar()
    {
        // Узкая рейка серверов слева, как в Discord.
        serverRail = new BufferedPanel
        {
            Dock = DockStyle.Left,
            Width = 84,
            BackColor = Theme.ColRail,
            AutoScroll = true,
        };
        serverRail.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Blend(Theme.ColBorder, Theme.ColRail, 0.72f));
            e.Graphics.DrawLine(pen, serverRail.ClientSize.Width - 1, 0,
                serverRail.ClientSize.Width - 1, serverRail.ClientSize.Height);
        };

        railLogo = new RoundedButton
        {
            Text = "M",
            Bounds = new Rectangle(18, 14, 48, 48),
            Radius = 24,
            BackColor = Theme.ColBlue,
            SurfaceColor = Theme.ColRail,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 16f, FontStyle.Bold),
            HoverColor = Theme.Blend(Theme.ColBlue, Color.White, 0.12f),
            PressColor = Theme.Blend(Theme.ColBlue, Color.Black, 0.15f),
        };
        railLogo.Click += (_, _) => ShowPage(pagePlay);
        tips.SetToolTip(railLogo, "Minecraft Launcher");

        railAdd = MakeRailButton("＋", 82);
        railAdd.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
        railAdd.BackColor = Theme.ColField;
        railAdd.Click += (_, _) => NewBuild();
        tips.SetToolTip(railAdd, Strings.T("build_new"));

        serverRail.Controls.AddRange(new Control[] { railLogo, railAdd });

        // Панель каналов.
        sidebar = new BufferedPanel
        {
            Dock = DockStyle.Left,
            Width = 240,
            BackColor = Theme.ColSidebar,
        };

        brandTitle = Theme.MakeLabel("Minecraft Launcher", Theme.FontBrand, Theme.ColText, new Point(14, 11));
        brandTitle.AutoSize = false;
        brandTitle.Width = 184;
        brandTitle.Height = 26;
        brandTitle.AutoEllipsis = true;

        brandVersion = Theme.MakeLabel("v" + Game.LauncherVersion, Theme.FontTiny, Theme.ColMuted, new Point(198, 17));

        var searchCard = new RoundedPanel
        {
            Bounds = new Rectangle(10, 50, 220, 32),
            Radius = Theme.InputRadius,
            BackColor = Theme.ColField,
            SurfaceColor = Theme.ColSidebar,
            BorderColor = Theme.ColBorder,
            HoverColor = Theme.Blend(Theme.ColField, Color.White, 0.05f),
            HoverBorderColor = Theme.Blend(Theme.ColBorder, Theme.ColBlue, 0.55f),
            Cursor = Cursors.Hand,
        };
        searchLabel = Theme.MakeLabel("", Theme.FontSmall, Theme.ColMuted, new Point(12, 6));
        searchLabel.BackColor = Color.Transparent;
        searchLabel.Cursor = Cursors.Hand;
        searchCard.Controls.Add(searchLabel);
        searchCard.Click += (_, _) => FocusQuickSearch();
        searchLabel.Click += (_, _) => FocusQuickSearch();
        searchLabel.MouseEnter += (_, _) => searchCard.SetHover(true);
        searchLabel.MouseLeave += (_, _) => searchCard.RefreshHover();
        tips.SetToolTip(searchCard, Strings.T("nav_mods"));
        tips.SetToolTip(searchLabel, Strings.T("nav_mods"));

        menuLabel = Theme.MakeLabel("", Theme.FontCaption, Theme.ColMuted, new Point(14, 96));

        navPlay = new NavButton
        {
            Bounds = new Rectangle(8, 116, 224, 34),
            SurfaceColor = Theme.ColSidebar,
            Font = Theme.FontLabel,
            Radius = 6,
            Active = true,
        };
        navMods = new NavButton
        {
            Bounds = new Rectangle(8, 152, 224, 34),
            SurfaceColor = Theme.ColSidebar,
            Font = Theme.FontLabel,
            Radius = 6,
        };
        navSettings = new NavButton
        {
            Bounds = new Rectangle(8, 188, 224, 34),
            SurfaceColor = Theme.ColSidebar,
            Font = Theme.FontLabel,
            Radius = 6,
        };

        openFolderBtn = new NavButton
        {
            Bounds = new Rectangle(8, 0, 224, 34),
            SurfaceColor = Theme.ColSidebar,
            Font = Theme.FontLabel,
            Radius = 6,
        };
        openFolderBtn.Click += (_, _) => OpenFolder();

        navPlay.Click += (_, _) => ShowPage(pagePlay);
        navMods.Click += (_, _) => ShowPage(pageMods);
        navSettings.Click += (_, _) => ShowPage(pageSettings);

        userPanel = new BufferedPanel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            BackColor = Theme.ColUserPanel,
        };
        userPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Blend(Theme.ColUserPanel, Theme.ColBorder, 0.55f));
            e.Graphics.DrawLine(pen, 0, 0, userPanel.ClientSize.Width, 0);
        };
        userAvatar = new AvatarBadge
        {
            Bounds = new Rectangle(10, 13, 34, 34),
            SurfaceColor = Theme.ColUserPanel,
        };
        userName = Theme.MakeLabel("", Theme.FontSmall, Theme.ColText, new Point(52, 10));
        userName.AutoSize = false;
        userName.Width = 142;
        userName.Height = 18;
        userName.AutoEllipsis = true;
        userName.Font = Theme.FontLabel;
        userName.BackColor = Theme.ColUserPanel;
        userStatus = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(52, 29));
        userStatus.AutoSize = false;
        userStatus.Width = 150;
        userStatus.Height = 16;
        userStatus.AutoEllipsis = true;
        userStatus.BackColor = Theme.ColUserPanel;

        var userGear = Theme.MakeButton("⚙", Theme.ColUserPanel,
                                       new Rectangle(202, 16, 28, 28), Theme.ColUserPanel, 6);
        userGear.Font = Theme.FontSmall;
        userGear.ForeColor = Theme.ColMuted;
        userGear.HoverColor = Theme.ColCardHover;
        userGear.PressColor = Theme.ColAccentSoft;
        userGear.BorderColor = Color.Empty;
        userGear.Click += (_, _) => ShowPage(pageSettings);

        userPanel.Controls.AddRange(new Control[] { userAvatar, userName, userStatus, userGear });

        sidebar.Controls.AddRange(new Control[]
        {
            brandTitle, brandVersion, searchCard, menuLabel,
            navPlay, navMods, navSettings, openFolderBtn, userPanel,
        });
        sidebar.Resize += (_, _) => LayoutSidebar();
        sidebar.Paint += (_, e) =>
        {
            var g = e.Graphics;
            using (var border = new Pen(Theme.Blend(Theme.ColBorder, Theme.ColSidebar, 0.6f)))
                g.DrawLine(border, sidebar.ClientSize.Width - 1, 0,
                    sidebar.ClientSize.Width - 1, sidebar.ClientSize.Height);
            int sep = openFolderBtn.Top - 9;
            if (sep > 120)
            {
                using var sepPen = new Pen(Theme.Blend(Theme.ColSidebar, Theme.ColBorder, 0.55f));
                g.DrawLine(sepPen, 14, sep, sidebar.ClientSize.Width - 14, sep);
            }
            if (HolidayArt.HasStaticArt(Theme.Holiday))
                HolidayArt.PaintSidebar(g, SidebarArtArea(), Theme.Holiday);
        };
    }

    RoundedButton MakeRailButton(string text, int top) =>
        new()
        {
            Text = text,
            Bounds = new Rectangle(18, top, 48, 48),
            Radius = 24,
            BackColor = Theme.ColField,
            SurfaceColor = Theme.ColRail,
            ForeColor = Theme.ColText,
            Font = Theme.FontBody,
            HoverColor = Theme.ColCardHover,
            PressColor = Theme.ColAccentSoft,
        };

    void LayoutSidebar()
    {
        int w = sidebar.ClientSize.Width;
        int h = sidebar.ClientSize.Height;

        navPlay.Width = navMods.Width = navSettings.Width = openFolderBtn.Width = w - 16;
        openFolderBtn.Top = h - 60 - 10 - openFolderBtn.Height;
        sidebar.Invalidate();
    }

    void BuildPages()
    {
        contentHost = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Theme.ColBg };

        topBar = new BufferedPanel { Dock = DockStyle.Top, Height = 52, BackColor = Theme.ColBg };
        topBar.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Blend(Theme.ColBg, Theme.ColBorder, 0.8f));
            e.Graphics.DrawLine(pen, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
        };

        channelTitle = Theme.MakeLabel("", Theme.FontSection, Theme.ColText, new Point(18, 15));
        channelSubtitle = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(178, 21));
        topBar.Controls.AddRange(new Control[] { channelTitle, channelSubtitle });

        if (Theme.Holiday != HolidayTheme.None)
        {
            holidayBadge = CreateHolidayBadge(true, Theme.ColBg);
            topBar.Controls.Add(holidayBadge);
            topBar.Resize += (_, _) => LayoutHolidayBadge();
        }

        pageHost = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Theme.ColBg };

        pagePlay = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Theme.ColBg };
        pageMods = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Theme.ColBg, Visible = false };
        pageSettings = new BufferedPanel { Dock = DockStyle.Fill, BackColor = Theme.ColBg, Visible = false };

        modsView = new ModsView { Dock = DockStyle.Fill };
        pageMods.Controls.Add(modsView);

        settingsView = new SettingsView(settings) { Dock = DockStyle.Fill };
        settingsView.Saved += OnSettingsSaved;
        pageSettings.Controls.Add(settingsView);

        BuildPlayPage();

        pageHost.Controls.Add(pagePlay);
        pageHost.Controls.Add(pageMods);
        pageHost.Controls.Add(pageSettings);

        contentHost.Controls.Add(pageHost);
        if (topBar != null) contentHost.Controls.Add(topBar);
    }

    void BuildPlayPage()
    {
        // ----- аккаунт -----
        profileCard = Theme.MakeCard(new Rectangle(16, 16, 600, 124), Theme.ColBg);
        avatar = new AvatarBadge
        {
            Bounds = new Rectangle(20, 18, 46, 46),
            SurfaceColor = Theme.ColCard,
        };
        accountName = Theme.MakeLabel("", Theme.FontSection, Theme.ColText, new Point(80, 18));
        accountKind = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(82, 42));

        accountsBox = new DropDownButton
        {
            Bounds = new Rectangle(20, 78, 250, 36),
            SurfaceColor = Theme.ColCard,
            FieldColor = Theme.ColField,
        };
        msLoginBtn = Theme.MakeButton("Microsoft", Theme.ColBlueDim,
                                      new Rectangle(282, 78, 148, 36), Theme.ColCard, 8);
        msLoginBtn.Font = Theme.FontLabel;
        msLoginBtn.ForeColor = Theme.ColText;
        msLoginBtn.HoverColor = Theme.Blend(Theme.ColBlueDim, Theme.ColBlue, 0.45f);
        msLoginBtn.PressColor = Theme.Blend(Theme.ColBlue, Color.Black, 0.12f);
        msLoginBtn.BorderColor = Theme.Blend(Theme.ColBlue, Theme.ColBlueDim, 0.55f);
        offlineBtn = Theme.MakeButton("", Theme.ColField,
                                      new Rectangle(440, 78, 112, 36), Theme.ColCard, 8);
        offlineBtn.Font = Theme.FontLabel;
        offlineBtn.ForeColor = Theme.ColText;
        removeAccountBtn = Theme.MakeButton("✕", Theme.ColField,
                                            new Rectangle(562, 78, 36, 36), Theme.ColCard, 8);
        removeAccountBtn.Font = Theme.FontSmall;
        removeAccountBtn.ForeColor = Theme.ColMuted;
        removeAccountBtn.HoverColor = Theme.Blend(Theme.ColRed, Theme.ColCard, 0.55f);
        removeAccountBtn.PressColor = Theme.ColRed;

        accountsBox.SelectionChanged += (_, _) => SwitchAccount();
        msLoginBtn.Click += (_, _) => LoginMicrosoft();
        offlineBtn.Click += (_, _) => AddOfflineAccount();
        removeAccountBtn.Click += (_, _) => RemoveAccount();

        profileCard.Controls.AddRange(new Control[]
        {
            avatar, accountName, accountKind, accountsBox, msLoginBtn, offlineBtn, removeAccountBtn,
        });

        // ----- версия и запуск -----
        versionCard = Theme.MakeCard(new Rectangle(16, 152, 600, 152), Theme.ColBg);
        versionLabel = Theme.MakeLabel("", Theme.FontCaption, Theme.ColMuted, new Point(20, 15));
        versionBox = new DropDownButton
        {
            Bounds = new Rectangle(20, 38, 240, 36),
            SurfaceColor = Theme.ColCard,
            FieldColor = Theme.ColField,
        };
        versionBadge = new PillLabel
        {
            Text = "—",
            Bounds = new Rectangle(272, 43, 126, 26),
            SurfaceColor = Theme.ColCard,
            FillColor = Theme.ColField,
            TextColor = Theme.ColMuted,
        };
        newBuildBtn = Theme.MakeButton("＋", Theme.ColField, new Rectangle(500, 10, 30, 28), Theme.ColCard, 7);
        newBuildBtn.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        newBuildBtn.Click += (_, _) => NewBuild();
        tips.SetToolTip(newBuildBtn, Strings.T("build_new"));

        deleteBuildBtn = Theme.MakeButton("✕", Theme.ColField, new Rectangle(536, 10, 30, 28), Theme.ColCard, 7);
        deleteBuildBtn.Font = Theme.FontSmall;
        deleteBuildBtn.ForeColor = Theme.ColMuted;
        deleteBuildBtn.HoverColor = Theme.Blend(Theme.ColRed, Theme.ColCard, 0.55f);
        deleteBuildBtn.PressColor = Theme.ColRed;
        deleteBuildBtn.Click += (_, _) => DeleteBuild();
        tips.SetToolTip(deleteBuildBtn, Strings.T("build_delete"));
        installBtn = Theme.MakeButton("", Theme.ColBlue, new Rectangle(20, 92, 136, 40), Theme.ColCard, 8);
        memoryLabel = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(172, 102));
        memoryLabel.AutoSize = false;
        memoryLabel.AutoEllipsis = true;
        memoryLabel.Height = 20;
        memoryLabel.TextAlign = ContentAlignment.MiddleLeft;
        playBtn = Theme.MakeButton("", Theme.ColGreen, new Rectangle(408, 36, 176, 96), Theme.ColCard, 10);
        playBtn.Font = new Font("Segoe UI Semibold", 14f, FontStyle.Bold);
        playBtn.HoverColor = Theme.Blend(Theme.ColGreen, Color.White, 0.14f);
        playBtn.PressColor = Theme.Blend(Theme.ColGreen, Color.Black, 0.14f);

        installBtn.Click += (_, _) => Install();
        playBtn.Click += (_, _) => Play();
        versionBox.SelectionChanged += (_, _) => OnBuildSelectionChanged();

        versionCard.Controls.AddRange(new Control[]
        {
            versionLabel, versionBox, newBuildBtn, deleteBuildBtn, versionBadge, installBtn, memoryLabel, playBtn,
        });

        // ----- прогресс и статус -----
        progress = new FlatProgressBar
        {
            Bounds = new Rectangle(16, 326, 500, 8),
            SurfaceColor = Theme.ColBg,
            Visible = false,
        };
        percentLabel = new Label
        {
            AutoSize = false,
            Width = 64,
            Height = 20,
            TextAlign = ContentAlignment.MiddleRight,
            Font = Theme.FontSmall,
            ForeColor = Theme.ColMuted,
            BackColor = Theme.ColBg,
        };
        statusLabel = Theme.MakeLabel("", Theme.FontSmall, Theme.ColMuted, new Point(16, 342));
        statusLabel.BackColor = Theme.ColBg;

        // ----- журнал -----
        logCard = Theme.MakeCard(new Rectangle(16, 372, 600, 200), Theme.ColBg);
        logTitle = Theme.MakeLabel("", Theme.FontCaption, Theme.ColMuted, new Point(18, 14));
        clearLogBtn = Theme.MakeButton("", Theme.ColField, new Rectangle(500, 9, 92, 28), Theme.ColCard, 7);
        clearLogBtn.ForeColor = Theme.ColText;
        clearLogBtn.Font = Theme.FontTiny;
        clearLogBtn.Click += (_, _) => { logBox.Clear(); statusLabel.Text = ""; };
        logCard.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Blend(Theme.ColBorder, Theme.ColCard, 0.55f));
            e.Graphics.DrawLine(pen, 16, 42, logCard.Width - 16, 42);
        };

        logBox = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.ColLog,
            ForeColor = Theme.ColText,
            Font = Theme.FontMono,
        };
        logCard.Controls.AddRange(new Control[] { logTitle, clearLogBtn, logBox });
        logBox.HandleCreated += (_, _) => DarkMode.ApplyTo(logBox);

        pagePlay.Controls.AddRange(new Control[]
        {
            profileCard, versionCard,
            progress, percentLabel, statusLabel, logCard,
        });
        if (HolidayArt.HasStaticArt(Theme.Holiday))
            profileCard.Paint += (_, e) =>
                HolidayArt.PaintProfileMotif(e.Graphics, profileCard.ClientRectangle, Theme.Holiday);

        pagePlay.Resize += (_, _) => LayoutPlay();
    }

    // ================= компоновка =================

    void LayoutPlay()
    {
        int w = pagePlay.ClientSize.Width;
        int h = pagePlay.ClientSize.Height;
        if (w < 400 || h < 320) return;

        const int pad = 16;
        int cardW = w - pad * 2;

        int top = 16;
        profileCard.Bounds = new Rectangle(pad, top, cardW, 124);
        versionCard.Bounds = new Rectangle(pad, top + 136, cardW, 152);

        const int rowY = 78;
        const int gap = 10;
        int delX = cardW - 20 - removeAccountBtn.Width;
        int offX = delX - gap - offlineBtn.Width;
        int msX = offX - gap - msLoginBtn.Width;
        accountsBox.SetBounds(20, rowY, Math.Max(140, msX - gap - 20), accountsBox.Height);
        msLoginBtn.Location = new Point(msX, rowY);
        offlineBtn.Location = new Point(offX, rowY);
        removeAccountBtn.Location = new Point(delX, rowY);

        playBtn.Left = cardW - 20 - playBtn.Width;
        playBtn.Top = 36;

        deleteBuildBtn.Left = cardW - 20 - deleteBuildBtn.Width;
        newBuildBtn.Left = deleteBuildBtn.Left - 6 - newBuildBtn.Width;

        versionBox.Width = 210;
        versionBadge.Left = versionBox.Right + 10;
        versionBadge.Top = 43;
        int badgeRoom = playBtn.Left - 12 - versionBadge.Left;
        versionBadge.Width = Math.Max(0, Math.Min(126, badgeRoom));
        versionBadge.Visible = versionBadge.Width >= 96;

        memoryLabel.SetBounds(172, 102, Math.Max(60, playBtn.Left - 12 - 172), 20);

        int progressY = top + 310;
        progress.Bounds = new Rectangle(pad, progressY, cardW - 72, 8);
        percentLabel.Location = new Point(pad + cardW - 64, progressY - 8);
        statusLabel.Location = new Point(pad, progressY + 16);

        int logY = progressY + 46;
        logCard.Bounds = new Rectangle(pad, logY, cardW, Math.Max(120, h - logY - 16));
        logTitle.Location = new Point(18, 14);
        clearLogBtn.Left = logCard.Width - 18 - clearLogBtn.Width;
        clearLogBtn.Top = 9;
        logBox.Bounds = new Rectangle(12, 44, logCard.Width - 24, Math.Max(40, logCard.Height - 56));
    }

    // ================= тексты =================

    void ApplyTexts()
    {
        Text = "Minecraft Launcher";
        brandVersion.Text = "v" + Game.LauncherVersion;

        brandTitle.Text = "Minecraft Launcher";
        menuLabel.Text = Strings.T("channels");
        navPlay.Text = "#   " + Strings.T("nav_play");
        navMods.Text = "#   " + Strings.T("nav_mods");
        navSettings.Text = "#   " + Strings.T("nav_settings");
        openFolderBtn.Text = "📁   " + Strings.T("open_folder");
        searchLabel.Text = "⌕  " + Strings.T("search");

        UpdateChannelHeader();

        msLoginBtn.Text = "Microsoft";
        offlineBtn.Text = Strings.T("account_offline");
        removeAccountBtn.Text = "✕";
        tips.SetToolTip(removeAccountBtn, Strings.T("remove"));
        versionLabel.Text = Strings.T("build");
        installBtn.Text = Strings.T("install");
        playBtn.Text = Strings.T("play");
        logTitle.Text = Strings.T("log_title");
        clearLogBtn.Text = Strings.T("clear");
        statusLabel.Text = Strings.T("status_ready");
        statusLabel.ForeColor = Theme.ColMuted;

        tips.SetToolTip(newBuildBtn, Strings.T("build_new"));
        tips.SetToolTip(deleteBuildBtn, Strings.T("build_delete"));
        if (railAdd != null) tips.SetToolTip(railAdd, Strings.T("build_new"));
        modsView?.ApplyTexts();
        settingsView.ApplyTexts();
        if (holidayBadge != null && Theme.Holiday != HolidayTheme.None)
        {
            holidayBadge.Configure(Theme.Holiday, true,
                Strings.T("holiday_" + HolidayCalendar.Key(Theme.Holiday)));
            LayoutHolidayBadge();
        }
        UpdateMemoryLabel();
        RefreshAccounts();
        RefreshBuildsUi();
    }

    void UpdateChannelHeader()
    {
        if (channelTitle == null) return;
        if (pageMods.Visible)
        {
            channelTitle.Text = "# " + Strings.T("nav_mods");
            channelSubtitle.Text = Strings.T("mods_subtitle");
        }
        else if (pageSettings.Visible)
        {
            channelTitle.Text = "# " + Strings.T("nav_settings");
            channelSubtitle.Text = Strings.T("settings_subtitle");
        }
        else
        {
            channelTitle.Text = "# " + Strings.T("nav_play");
            channelSubtitle.Text = Strings.T("play_subtitle");
        }
        channelSubtitle.Location = new Point(channelTitle.Right + 14, 21);
    }

    void OnSettingsSaved()
    {
        if (settings.HolidayThemes != appliedHolidayEnabled)
        {
            RestartRequested = true;
            Close();
            return;
        }

        Strings.Lang = settings.Language;
        ApplyTexts();
    }

    void UpdateMemoryLabel() =>
        memoryLabel.Text = Strings.T("memory_summary", settings.RamMb) +
                           (settings.Fullscreen ? " · " + Strings.T("memory_fullscreen") : "");

    void UpdateVersionBadge()
    {
        if (currentBuild == null)
        {
            versionBadge.Text = "";
            versionBadge.FillColor = Theme.ColField;
            versionBadge.TextColor = Theme.ColMuted;
            versionLabel.Text = Strings.T("build");
            return;
        }

        bool installed = Loaders.IsInstalled(currentBuild);
        versionBadge.Text = installed ? Strings.T("installed") : Strings.T("not_installed_badge");
        versionBadge.FillColor = installed ? Theme.ColGreenDim : Theme.ColField;
        versionBadge.TextColor = installed ? Theme.ColGreen : Theme.ColMuted;
        versionBadge.Invalidate();

        versionLabel.Text = string.IsNullOrEmpty(currentBuild.GameVersion)
            ? Strings.T("build")
            : Strings.T("build") + " · " + currentBuild.GameLabel;
    }

    // ================= сборки =================

    void RefreshBuildsUi()
    {
        switchingBuild = true;
        try
        {
            var labels = builds.Builds.Select(b => b.FolderDisplay).ToList();
            versionBox.SetItems(labels);
            int index = builds.Builds.FindIndex(b => b.Id == currentBuild?.Id);
            if (index >= 0) versionBox.SelectedIndex = index;
            versionBox.Enabled = !busy && builds.Builds.Count > 0;
        }
        finally
        {
            switchingBuild = false;
        }

        RefreshBuildRail();
        UpdateVersionBadge();
        modsView?.SetBuild(currentBuild);
    }

    void RefreshBuildRail()
    {
        if (serverRail == null) return;

        foreach (var button in buildButtons)
        {
            serverRail.Controls.Remove(button);
            button.Dispose();
        }
        buildButtons.Clear();

        int top = 142;
        foreach (var build in builds.Builds)
        {
            bool active = build.Id == currentBuild?.Id;
            var button = MakeRailButton(build.Initials, top);
            button.BackColor = active ? Theme.ColBlue : Theme.ColField;
            button.ForeColor = active ? Color.White : Theme.ColText;
            button.HoverColor = active
                ? Theme.Blend(Theme.ColBlue, Color.White, 0.12f)
                : Theme.ColCardHover;
            button.Click += (_, _) => SelectBuild(build);
            tips.SetToolTip(button, build.FolderDisplay);

            serverRail.Controls.Add(button);
            buildButtons.Add(button);
            top += 56;
        }
    }

    void OnBuildSelectionChanged()
    {
        if (switchingBuild) return;
        int index = versionBox.SelectedIndex;
        if (index < 0 || index >= builds.Builds.Count) return;
        SelectBuild(builds.Builds[index]);
    }

    void SelectBuild(BuildInfo build)
    {
        if (build == null || busy) return;

        currentBuild = build;
        if (builds.SelectedId != build.Id)
        {
            builds.SelectedId = build.Id;
            builds.Save();
        }

        switchingBuild = true;
        try
        {
            int index = builds.Builds.IndexOf(build);
            if (index >= 0) versionBox.SelectedIndex = index;
        }
        finally
        {
            switchingBuild = false;
        }

        RefreshBuildRail();
        UpdateVersionBadge();
        modsView?.SetBuild(build);
        statusLabel.Text = build.FolderDisplay;
        statusLabel.ForeColor = Theme.ColMuted;
    }

    async void NewBuild()
    {
        if (busy) return;

        if (releases.Count == 0)
        {
            statusLabel.Text = Strings.T("versions_loading");
            statusLabel.ForeColor = Theme.ColMuted;
            try { releases = await Mojang.GetReleasesAsync(); }
            catch (Exception ex)
            {
                Report(Strings.T("versions_error", ex.Message), true);
                return;
            }
        }

        using var dlg = new BuildDialog(releases, Strings.T("build") + " " + (builds.Builds.Count + 1));
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var build = builds.Add(dlg.BuildName, dlg.BuildGameVersion, dlg.BuildLoader, dlg.BuildLoaderVersion);
        builds.Save();
        SelectBuild(build);
        Report(Strings.T("build_created", build.Name));
    }

    void DeleteBuild()
    {
        if (busy || currentBuild == null) return;
        if (builds.Builds.Count <= 1)
        {
            Report(Strings.T("build_last"), true);
            return;
        }

        var doomed = currentBuild;
        using var dlg = new ConfirmDialog(Strings.T("build_delete_title"),
                                          Strings.T("build_delete_text", doomed.Name),
                                          Strings.T("build_delete"));
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        builds.Builds.Remove(doomed);
        BuildStore.DeleteFolder(doomed);

        currentBuild = builds.Builds[0];
        builds.SelectedId = currentBuild.Id;
        builds.Save();

        RefreshBuildsUi();
        Report(Strings.T("build_deleted", doomed.Name));
    }

    // ================= аккаунты =================

    string ClientId => string.IsNullOrWhiteSpace(settings.MicrosoftClientId)
        ? MicrosoftAuth.DefaultClientId
        : settings.MicrosoftClientId.Trim();

    void RefreshAccounts()
    {
        accountOrder = accounts.Accounts
            .OrderBy(a => a.IsMicrosoft ? 0 : 1)
            .ThenBy(a => a.Username, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var labels = accountOrder
            .Select(a => $"{a.Username}  ·  {(a.IsMicrosoft ? Strings.T("account_microsoft") : Strings.T("account_offline"))}")
            .ToList();
        accountsBox.SetItems(labels);

        int index = accountOrder.FindIndex(a => a.Id == accounts.SelectedId);
        if (index < 0 && accountOrder.Count > 0)
        {
            index = 0;
            accounts.SelectedId = accountOrder[0].Id;
            accounts.Save();
        }
        if (index >= 0) accountsBox.SelectedIndex = index;

        UpdateAccountCard();
    }

    void UpdateAccountCard()
    {
        var acc = accounts.Selected;
        if (acc == null || string.IsNullOrEmpty(acc.Username))
        {
            avatar.Initial = "?";
            avatar.FillColor = Theme.ColField;
            avatar.TextColor = Theme.ColMuted;
            accountName.Text = Strings.T("no_account");
            accountKind.Text = Strings.T("no_account_hint");
        }
        else
        {
            avatar.Initial = char.ToUpperInvariant(acc.Username[0]).ToString();
            avatar.FillColor = acc.IsMicrosoft ? Theme.ColBlueDim : Theme.ColGreenDim;
            avatar.TextColor = acc.IsMicrosoft ? Theme.ColBlue : Theme.ColGreen;
            accountName.Text = acc.Username;
            accountKind.Text = acc.IsMicrosoft ? Strings.T("account_microsoft") : Strings.T("account_offline");
        }
        avatar.Invalidate();

        if (userName != null)
        {
            if (acc == null || string.IsNullOrEmpty(acc.Username))
            {
                userAvatar.Initial = "?";
                userAvatar.FillColor = Theme.ColField;
                userAvatar.TextColor = Theme.ColMuted;
                userName.Text = Strings.T("no_account");
                userStatus.Text = Strings.T("no_account_hint");
            }
            else
            {
                userAvatar.Initial = char.ToUpperInvariant(acc.Username[0]).ToString();
                userAvatar.FillColor = acc.IsMicrosoft ? Theme.ColBlueDim : Theme.ColGreenDim;
                userAvatar.TextColor = acc.IsMicrosoft ? Theme.ColBlue : Theme.ColGreen;
                userName.Text = acc.Username;
                userStatus.Text = acc.IsMicrosoft
                    ? Strings.T("account_microsoft") + " · " + Strings.T("online")
                    : Strings.T("account_offline");
            }
            userAvatar.Invalidate();
        }

        removeAccountBtn.Enabled = acc != null && !busy;
    }

    void SwitchAccount()
    {
        int index = accountsBox.SelectedIndex;
        if (index < 0 || index >= accountOrder.Count) return;

        var acc = accountOrder[index];
        if (accounts.SelectedId != acc.Id)
        {
            accounts.SelectedId = acc.Id;
            accounts.Save();
        }
        UpdateAccountCard();
    }

    void AddOfflineAccount()
    {
        if (busy) return;

        using var dlg = new InputDialog(Strings.T("offline_title"), Strings.T("offline_prompt"),
                                        "", Strings.T("add"), ValidateNick);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var offline = Game.OfflineAccount(dlg.Value);
        var saved = accounts.Accounts.FirstOrDefault(a => !a.IsMicrosoft && a.Uuid == offline.Uuid);
        if (saved == null)
        {
            saved = new SavedAccount
            {
                Id = "offline:" + offline.Uuid,
                Username = offline.Username,
                Uuid = offline.Uuid,
                Type = "offline",
            };
            accounts.Accounts.Add(saved);
        }

        accounts.SelectedId = saved.Id;
        accounts.Save();
        RefreshAccounts();
        Report(Strings.T("account_added", saved.Username));
    }

    void LoginMicrosoft()
    {
        if (busy) return;

        using var dlg = new MicrosoftLoginForm(ClientId);
        if (dlg.ShowDialog(this) != DialogResult.OK || dlg.Profile == null) return;

        var profile = dlg.Profile;
        var saved = accounts.Accounts.FirstOrDefault(a => a.IsMicrosoft && a.Uuid == profile.Uuid);
        if (saved == null)
        {
            saved = new SavedAccount { Id = "ms:" + profile.Uuid, Type = "microsoft" };
            accounts.Accounts.Add(saved);
        }

        ApplyMicrosoftProfile(saved, profile);
        accounts.SelectedId = saved.Id;
        accounts.Save();
        RefreshAccounts();
        Report(Strings.T("ms_logged_in", saved.Username));
    }

    void RemoveAccount()
    {
        var acc = accounts.Selected;
        if (acc == null || busy) return;

        using var dlg = new ConfirmDialog(Strings.T("account_remove_title"),
                                          Strings.T("account_remove_text", acc.Username),
                                          Strings.T("remove"));
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        accounts.Accounts.Remove(acc);
        accounts.SelectedId = accounts.Accounts.FirstOrDefault()?.Id ?? "";
        accounts.Save();
        RefreshAccounts();
        Report(Strings.T("account_removed", acc.Username));
    }

    static string ValidateNick(string value) =>
        Regex.IsMatch(value, @"^[A-Za-z0-9_]{3,16}$") ? null : Strings.T("nick_error");

    static void ApplyMicrosoftProfile(SavedAccount acc, MicrosoftProfile profile)
    {
        acc.Username = profile.Name;
        acc.Uuid = profile.Uuid;
        acc.RefreshToken = AccountStore.Protect(profile.RefreshToken);
        acc.AccessToken = AccountStore.Protect(profile.AccessToken);
        acc.ExpiresAt = profile.ExpiresAtUnix;
    }

    // ================= навигация =================

    void ShowPage(Panel page)
    {
        pagePlay.Visible = page == pagePlay;
        pageMods.Visible = page == pageMods;
        pageSettings.Visible = page == pageSettings;
        navPlay.Active = page == pagePlay;
        navMods.Active = page == pageMods;
        navSettings.Active = page == pageSettings;

        if (page == pageMods) modsView?.SetBuild(currentBuild);
        UpdateChannelHeader();
        snowfall?.InvalidateAll();
    }

    void OpenFolder()
    {
        try
        {
            var dir = currentBuild != null ? BuildStore.DirOf(currentBuild) : Paths.GameDir;
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Report(ex.Message, true);
        }
    }

    // ================= журнал и прогресс =================

    /// <summary>Сообщение в журнал и в строку статуса. Безопасно вызывать из любого потока.</summary>
    void Report(string msg) => Report(msg, false);

    void Report(string msg, bool error)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => Report(msg, error));
            return;
        }
        if (logBox.TextLength > 0) logBox.AppendText(Environment.NewLine);
        logBox.AppendText(msg);
        logBox.SelectionStart = logBox.TextLength;
        logBox.ScrollToCaret();

        statusLabel.Text = msg;
        statusLabel.ForeColor = error ? Theme.ColRed : Theme.ColMuted;
    }

    void SetProgress(double fraction)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => SetProgress(fraction));
            return;
        }
        if (fraction < 0)
        {
            progress.Indeterminate = true;
            percentLabel.Text = "";
            return;
        }
        progress.Indeterminate = false;
        progress.Value = fraction * 100.0;
        percentLabel.Text = $"{Math.Round(fraction * 100)}%";
    }

    void SetBusy(bool value)
    {
        busy = value;
        installBtn.Enabled = !value;
        playBtn.Enabled = !value;
        versionBox.Enabled = !value && builds.Builds.Count > 0;
        newBuildBtn.Enabled = !value;
        deleteBuildBtn.Enabled = !value && builds.Builds.Count > 1;
        accountsBox.Enabled = !value;
        msLoginBtn.Enabled = !value;
        offlineBtn.Enabled = !value;
        removeAccountBtn.Enabled = !value && accounts.Selected != null;
        foreach (var button in buildButtons) button.Enabled = !value;

        if (value)
        {
            progress.Indeterminate = true;
            progress.Value = 0;
            progress.Visible = true;
            percentLabel.Text = "";
        }
        else
        {
            progress.Indeterminate = false;
            progress.Value = 0;
            progress.Visible = false;
            percentLabel.Text = "";
            UpdateVersionBadge();
        }
    }

    // ================= действия =================

    async Task LoadReleasesAsync()
    {
        versionBox.Enabled = false;
        statusLabel.Text = Strings.T("versions_loading");
        statusLabel.ForeColor = Theme.ColMuted;
        try
        {
            releases = await Mojang.GetReleasesAsync();

            // Первая сборка создаётся без версии — подставляем установленную или последнюю.
            if (currentBuild != null && string.IsNullOrEmpty(currentBuild.GameVersion))
            {
                var installed = InstalledBaseVersions();
                currentBuild.GameVersion = installed.FirstOrDefault() ?? releases.FirstOrDefault() ?? "";
                currentBuild.VersionId = currentBuild.GameVersion;
                builds.Save();
            }

            RefreshBuildsUi();
            statusLabel.Text = Strings.T("status_ready");
            statusLabel.ForeColor = Theme.ColMuted;
        }
        catch (Exception ex)
        {
            versionBox.Enabled = !busy;
            Report(Strings.T("versions_error", ex.Message), true);
        }
    }

    static List<string> InstalledBaseVersions()
    {
        var result = new List<string>();
        if (!Directory.Exists(Mojang.VersionsDir)) return result;
        foreach (var dir in Directory.GetDirectories(Mojang.VersionsDir))
        {
            var id = Path.GetFileName(dir);
            try
            {
                if (Mojang.IsInstalled(id) && Mojang.BaseVersionId(id) == id)
                    result.Add(id!);
            }
            catch { /* повреждённая версия — пропускаем */ }
        }
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    async void Install()
    {
        var build = currentBuild;
        if (build == null || busy) return;
        if (string.IsNullOrEmpty(build.GameVersion))
        {
            Report(Strings.T("build_need"), true);
            return;
        }

        SetBusy(true);
        try
        {
            await Loaders.InstallAsync(build, settings.JavaPath, Report, SetProgress);
            builds.Save();

            progress.Indeterminate = true;
            percentLabel.Text = "";
            var vjson = Mojang.LoadMergedVersion(build.VersionId);
            var java = await JavaRuntime.EnsureAsync(JavaRuntime.RequiredMajor(vjson), settings.JavaPath, Report);
            Report(Strings.T("java_ready", java));
            Report(Strings.T("build_installed", build.FolderDisplay));
            modsView?.RefreshInstalledMods();
        }
        catch (Exception ex)
        {
            Report(Strings.T("install_error", ex.Message), true);
        }
        finally
        {
            SetBusy(false);
            RefreshBuildsUi();
        }
    }

    async void Play()
    {
        if (busy) return;

        var acc = accounts.Selected;
        var build = currentBuild;
        if (build == null)
        {
            Report(Strings.T("build_need"), true);
            return;
        }
        if (acc == null)
        {
            Report(Strings.T("no_account_play"), true);
            return;
        }
        if (!Loaders.IsInstalled(build))
        {
            Report(Strings.T("not_installed", build.GameLabel), true);
            return;
        }

        SetBusy(true);
        try
        {
            var version = build.VersionId;
            var vjson = Mojang.LoadMergedVersion(version);
            var java = await JavaRuntime.EnsureAsync(JavaRuntime.RequiredMajor(vjson), settings.JavaPath, Report);

            Account runtime;
            if (acc.IsMicrosoft)
            {
                var token = AccountStore.Unprotect(acc.AccessToken);
                bool expired = acc.ExpiresAt <= DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds();
                if (string.IsNullOrEmpty(token) || expired)
                {
                    Report(Strings.T("ms_refreshing"));
                    var profile = await MicrosoftAuth.RefreshAsync(
                        AccountStore.Unprotect(acc.RefreshToken), ClientId);
                    ApplyMicrosoftProfile(acc, profile);
                    accounts.Save();
                    RefreshAccounts();
                    token = profile.AccessToken;
                }
                runtime = new Account(acc.Username, acc.Uuid, token, "microsoft");
            }
            else
            {
                runtime = Game.OfflineAccount(acc.Username);
            }

            var gameDir = BuildStore.DirOf(build);
            Directory.CreateDirectory(gameDir);
            Game.Launch(version, runtime, java, settings.RamMb, settings.Fullscreen, settings.Language, gameDir);
            Report(Strings.T("launched", build.GameLabel, acc.Username));
        }
        catch (Exception ex)
        {
            Report(Strings.T("launch_error", ex.Message), true);
        }
        finally
        {
            SetBusy(false);
        }
    }
}

