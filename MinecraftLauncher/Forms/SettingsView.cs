using MinecraftLauncher.Core;

namespace MinecraftLauncher.Forms;

/// <summary>Страница настроек внутри главного окна.</summary>
public class SettingsView : Panel
{
    const int RamStepMb = 512;

    public event Action Saved;

    readonly Settings settings;

    readonly Label title, subtitle, ramLabel, langLabel, javaLabel, javaHint, hint;
    readonly Label styleLabel, styleHint;
    readonly Label clientLabel, clientHint;
    readonly Label holidayInfo;
    readonly FlatSlider ramBar;
    readonly FlatCheckBox fullscreenBox, holidayBox;
    readonly DropDownButton langBox;
    readonly DropDownButton styleBox;
    readonly FieldPanel javaField;
    readonly TextBox javaBox;
    readonly FieldPanel clientField;
    readonly TextBox clientBox;
    readonly RoundedButton saveBtn;
    readonly RoundedPanel card;

    public SettingsView(Settings settings)
    {
        this.settings = settings;
        DoubleBuffered = true;
        BackColor = Theme.ColBg;
        Font = Theme.FontBody;

        title = Theme.MakeLabel("", Theme.FontTitle, Theme.ColText, new Point(28, 24));
        subtitle = Theme.MakeLabel("", Theme.FontSmall, Theme.ColMuted, new Point(30, 66));

        card = Theme.MakeCard(new Rectangle(28, Theme.IsDiscord ? 16 : 100, 640, 462), Theme.ColBg);

        ramLabel = Theme.MakeLabel("", Theme.FontSmall, Theme.ColText, new Point(20, 22));
        ramBar = new FlatSlider
        {
            // шаг 512 МБ: от 1024 до 16384 МБ
            Minimum = 2,
            Maximum = 32,
            Bounds = new Rectangle(20, 54, 560, 26),
            SurfaceColor = Theme.ColCard,
        };
        ramBar.Value = Math.Clamp(settings.RamMb / RamStepMb, ramBar.Minimum, ramBar.Maximum);
        ramBar.ValueChanged += (_, _) => UpdateRamLabel();

        fullscreenBox = new FlatCheckBox
        {
            Text = Strings.T("fullscreen"),
            Bounds = new Rectangle(20, 104, 240, 24),
            SurfaceColor = Theme.ColCard,
            Checked = settings.Fullscreen,
        };

        langLabel = Theme.MakeLabel("", Theme.FontSmall, Theme.ColText, new Point(20, 140));
        langBox = new DropDownButton
        {
            Bounds = new Rectangle(20, 164, 224, 34),
            SurfaceColor = Theme.ColCard,
            FieldColor = Theme.ColField,
        };

        styleLabel = Theme.MakeLabel("", Theme.FontSmall, Theme.ColText, new Point(254, 140));
        styleBox = new DropDownButton
        {
            Bounds = new Rectangle(254, 164, 224, 34),
            SurfaceColor = Theme.ColCard,
            FieldColor = Theme.ColField,
        };
        styleHint = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(20, 202));

        javaLabel = Theme.MakeLabel("", Theme.FontSmall, Theme.ColText, new Point(20, 232));
        javaField = new FieldPanel { Bounds = new Rectangle(20, 256, 560, 34), SurfaceColor = Theme.ColCard };
        javaBox = javaField.Box;
        javaBox.Text = settings.JavaPath;
        javaHint = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(20, 294));

        clientLabel = Theme.MakeLabel("", Theme.FontSmall, Theme.ColText, new Point(20, 326));
        clientField = new FieldPanel { Bounds = new Rectangle(20, 350, 560, 34), SurfaceColor = Theme.ColCard };
        clientBox = clientField.Box;
        clientBox.Text = settings.MicrosoftClientId;
        clientHint = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(20, 388));

        holidayBox = new FlatCheckBox
        {
            Bounds = new Rectangle(20, 408, 360, 24),
            SurfaceColor = Theme.ColCard,
            Checked = settings.HolidayThemes,
        };
        holidayInfo = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(20, 438));

        saveBtn = Theme.MakeButton("", Theme.IsDiscord ? Theme.ColBlue : Theme.ColGreen,
                                   new Rectangle(28, 562, 150, 44), Theme.ColBg);
        saveBtn.Click += (_, _) => Save();
        hint = Theme.MakeLabel("", Theme.FontSmall, Theme.ColGreen, new Point(194, 553));

        card.Controls.AddRange(new Control[]
        {
            ramLabel, ramBar, fullscreenBox, langLabel, langBox,
            styleLabel, styleBox, styleHint,
            javaLabel, javaField, javaHint, clientLabel, clientField, clientHint,
            holidayBox, holidayInfo,
        });

        Controls.AddRange(new Control[] { title, subtitle, card, saveBtn, hint });

        if (Theme.IsDiscord)
        {
            title.Visible = false;
            subtitle.Visible = false;
        }

        Resize += (_, _) => LayoutControls();
        ApplyTexts();
        LayoutControls();
    }

    public void ApplyTexts()
    {
        title.Text = Strings.T("settings_title");
        subtitle.Text = Strings.T("settings_subtitle");
        fullscreenBox.Text = Strings.T("fullscreen");
        langLabel.Text = Strings.T("language");
        styleLabel.Text = Strings.T("ui_style");
        styleHint.Text = Strings.T("ui_hint");
        javaLabel.Text = Strings.T("java_path");
        javaHint.Text = Strings.T("java_hint");
        clientLabel.Text = Strings.T("ms_client_id");
        clientHint.Text = Strings.T("ms_client_hint");
        holidayBox.Text = Strings.T("holiday_themes");
        var actual = HolidayCalendar.ForDate(DateTime.Now);
        holidayInfo.Text = actual == HolidayTheme.None
            ? Strings.T("holiday_none")
            : Strings.T("holiday_now", Strings.T("holiday_name_" + HolidayCalendar.Key(actual)));
        saveBtn.Text = Strings.T("save");
        UpdateRamLabel();

        var names = Strings.LangNames.Values.ToList();
        langBox.SetItems(names);
        int index = names.IndexOf(Strings.LangNames.GetValueOrDefault(settings.Language));
        if (index >= 0) langBox.SelectedIndex = index;

        styleBox.SetItems(new[] { Strings.T("ui_classic"), Strings.T("ui_discord") });
        styleBox.SelectedIndex = settings.UiStyle == "discord" ? 1 : 0;
    }

    void UpdateRamLabel() => ramLabel.Text = Strings.T("ram", ramBar.Value * RamStepMb);

    void LayoutControls()
    {
        card.Width = Math.Max(480, ClientSize.Width - 56);
        int inner = card.Width - 40;

        ramBar.Width = inner;
        javaField.Width = inner;
        clientField.Width = inner;

        int colW = Math.Max(120, (inner - 10) / 2);
        langBox.Width = colW;
        styleBox.Left = 20 + colW + 10;
        styleBox.Width = colW;
        styleLabel.Left = styleBox.Left;

        saveBtn.Top = card.Bottom + 20;
        hint.Location = new Point(saveBtn.Right + 16, saveBtn.Top + 14);
    }

    void Save()
    {
        settings.RamMb = ramBar.Value * RamStepMb;
        settings.Fullscreen = fullscreenBox.Checked;
        settings.JavaPath = javaBox.Text.Trim();
        settings.MicrosoftClientId = clientBox.Text.Trim();
        settings.HolidayThemes = holidayBox.Checked;

        var name = langBox.SelectedItem?.ToString();
        var key = Strings.LangNames.FirstOrDefault(kv => kv.Value == name).Key;
        if (key != null) settings.Language = key;

        settings.UiStyle = styleBox.SelectedIndex == 1 ? "discord" : "classic";

        settings.Save();

        hint.Text = Strings.T("saved");
        Saved?.Invoke();
    }
}
