using MinecraftLauncher.Core;

namespace MinecraftLauncher.Forms;

/// <summary>Диалог создания сборки: имя, версия игры и загрузчик.</summary>
public sealed class BuildDialog : DarkDialogBase
{
    readonly IReadOnlyList<string> gameVersions;

    readonly FieldPanel nameField;
    readonly DropDownButton versionBox, loaderBox, loaderVersionBox;
    readonly Label status;
    readonly RoundedButton createBtn;

    int generation;
    bool ready;

    public string BuildName { get; private set; } = "";
    public string BuildGameVersion { get; private set; } = "";
    public string BuildLoader { get; private set; } = Loaders.Vanilla;
    public string BuildLoaderVersion { get; private set; } = "";

    public BuildDialog(IReadOnlyList<string> versions, string suggestedName)
        : base(Strings.T("build_title"), new Size(500, 424))
    {
        gameVersions = versions;

        var heading = Theme.MakeLabel(Strings.T("build_title"), Theme.FontSection, Theme.ColText, new Point(24, 18));

        var nameLabel = Theme.MakeLabel(Strings.T("build_name"), Theme.FontSmall, Theme.ColMuted, new Point(24, 60));
        nameField = new FieldPanel { Bounds = new Rectangle(24, 82, 452, 36), SurfaceColor = Theme.ColBg };
        nameField.Box.Text = suggestedName;

        var versionLabel = Theme.MakeLabel(Strings.T("build_version"), Theme.FontSmall, Theme.ColMuted, new Point(24, 134));
        versionBox = new DropDownButton
        {
            Bounds = new Rectangle(24, 156, 216, 34),
            SurfaceColor = Theme.ColBg,
            FieldColor = Theme.ColField,
        };

        var loaderLabel = Theme.MakeLabel(Strings.T("build_loader"), Theme.FontSmall, Theme.ColMuted, new Point(260, 134));
        loaderBox = new DropDownButton
        {
            Bounds = new Rectangle(260, 156, 216, 34),
            SurfaceColor = Theme.ColBg,
            FieldColor = Theme.ColField,
        };

        var loaderVersionLabel = Theme.MakeLabel(Strings.T("build_loader_ver"), Theme.FontSmall, Theme.ColMuted, new Point(24, 206));
        loaderVersionBox = new DropDownButton
        {
            Bounds = new Rectangle(24, 228, 452, 34),
            SurfaceColor = Theme.ColBg,
            FieldColor = Theme.ColField,
        };

        status = new Label
        {
            AutoSize = false,
            Bounds = new Rectangle(24, 274, 452, 56),
            Font = Theme.FontTiny,
            ForeColor = Theme.ColMuted,
        };

        var cancel = Theme.MakeButton(Strings.T("cancel"), Theme.ColField,
                                      new Rectangle(244, 352, 100, 38), Theme.ColBg);
        createBtn = Theme.MakeButton(Strings.T("build_create"), Theme.ColGreen,
                                     new Rectangle(356, 352, 120, 38), Theme.ColBg);

        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        createBtn.Click += (_, _) => Confirm();

        Controls.AddRange(new Control[]
        {
            heading, nameLabel, nameField, versionLabel, versionBox,
            loaderLabel, loaderBox, loaderVersionLabel, loaderVersionBox, status, cancel, createBtn,
        });
        CancelButton = cancel;

        versionBox.SelectionChanged += (_, _) => _ = ReloadLoaderVersionsAsync();
        loaderBox.SelectionChanged += (_, _) => _ = ReloadLoaderVersionsAsync();

        Shown += async (_, _) =>
        {
            versionBox.SetItems(gameVersions);
            if (gameVersions.Count > 0) versionBox.SelectedIndex = 0;

            var names = Loaders.All.Select(l => Strings.T("loader_" + l.Id)).ToList();
            loaderBox.SetItems(names);
            loaderBox.SelectedIndex = 1; // по умолчанию Fabric — самый частый выбор

            ready = true;
            await ReloadLoaderVersionsAsync();
        };
    }

    async Task ReloadLoaderVersionsAsync()
    {
        if (!ready || IsDisposed) return;

        int my = ++generation;
        var loader = SelectedLoader();
        var game = versionBox.SelectedItem?.ToString() ?? "";
        BuildLoaderVersion = "";

        if (loader == Loaders.Vanilla)
        {
            loaderVersionBox.SetItems(new[] { "—" });
            loaderVersionBox.SelectedIndex = 0;
            loaderVersionBox.Enabled = false;
            status.ForeColor = Theme.ColMuted;
            status.Text = Strings.T("loader_vanilla") + " · " + game;
            createBtn.Enabled = game.Length > 0;
            return;
        }

        loaderVersionBox.Enabled = false;
        status.ForeColor = Theme.ColMuted;
        status.Text = Strings.T("build_loader_ver") + "…";
        createBtn.Enabled = false;

        var versions = await Loaders.GetLoaderVersionsAsync(loader, game);
        if (my != generation || IsDisposed) return;

        loaderVersionBox.SetItems(versions);
        if (versions.Count > 0) loaderVersionBox.SelectedIndex = 0;
        loaderVersionBox.Enabled = versions.Count > 0;
        createBtn.Enabled = versions.Count > 0;

        status.ForeColor = versions.Count > 0 ? Theme.ColMuted : Theme.ColRed;
        status.Text = versions.Count > 0
            ? $"{Strings.T("loader_" + loader)} · {game}"
            : Strings.T("loader_no_versions", Strings.T("loader_" + loader), game);
    }

    string SelectedLoader()
    {
        int i = loaderBox.SelectedIndex;
        return i >= 0 && i < Loaders.All.Length ? Loaders.All[i].Id : Loaders.Vanilla;
    }

    void Confirm()
    {
        var name = nameField.Box.Text.Trim();
        var game = versionBox.SelectedItem?.ToString() ?? "";
        var loader = SelectedLoader();
        var loaderVersion = loader == Loaders.Vanilla ? "" : loaderVersionBox.SelectedItem?.ToString() ?? "";

        if (string.IsNullOrEmpty(name))
        {
            status.ForeColor = Theme.ColRed;
            status.Text = Strings.T("build_name") + " — ?";
            nameField.Box.Focus();
            return;
        }
        if (string.IsNullOrEmpty(game) || (loader != Loaders.Vanilla && string.IsNullOrEmpty(loaderVersion)))
        {
            status.ForeColor = Theme.ColRed;
            status.Text = Strings.T("loader_no_profile");
            return;
        }

        BuildName = name;
        BuildGameVersion = game;
        BuildLoader = loader;
        BuildLoaderVersion = loaderVersion;
        DialogResult = DialogResult.OK;
        Close();
    }
}
