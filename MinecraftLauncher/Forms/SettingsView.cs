using MinecraftLauncher.Core;

namespace MinecraftLauncher.Forms;

/// <summary>Страница настроек внутри главного окна.</summary>
public class SettingsView : Panel
{
    const int RamStepMb = 512;

    public event Action Saved;

    readonly Settings settings;

    readonly Label ramLabel, langLabel, javaLabel, javaHint, hint;
    readonly Label clientLabel, clientHint;
    readonly Label holidayInfo;
    readonly FlatSlider ramBar;
    readonly FlatCheckBox fullscreenBox, holidayBox;
    readonly DropDownButton langBox;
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

        card = Theme.MakeCard(new Rectangle(28, 16, 640, 446), Theme.ColBg);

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

        langLabel = Theme.MakeLabel("", Theme.FontSmall, Theme.ColText, new Point(20, 136));
        langBox = new DropDownButton
        {
            Bounds = new Rectangle(20, 160, 224, 34),
            SurfaceColor = Theme.ColCard,
            FieldColor = Theme.ColField,
        };

        javaLabel = Theme.MakeLabel("", Theme.FontSmall, Theme.ColText, new Point(20, 206));
        javaField = new FieldPanel { Bounds = new Rectangle(20, 230, 560, 34), SurfaceColor = Theme.ColCard };
        javaBox = javaField.Box;
        javaBox.Text = settings.JavaPath;
        javaHint = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(20, 268));

        clientLabel = Theme.MakeLabel("", Theme.FontSmall, Theme.ColText, new Point(20, 296));
        clientField = new FieldPanel { Bounds = new Rectangle(20, 320, 560, 34), SurfaceColor = Theme.ColCard };
        clientBox = clientField.Box;
        clientBox.Text = settings.MicrosoftClientId;
        clientHint = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(20, 358));

        holidayBox = new FlatCheckBox
        {
            Bounds = new Rectangle(20, 384, 360, 24),
            SurfaceColor = Theme.ColCard,
            Checked = settings.HolidayThemes,
        };
        holidayInfo = Theme.MakeLabel("", Theme.FontTiny, Theme.ColMuted, new Point(20, 414));

        saveBtn = Theme.MakeButton("", Theme.ColBlue,
                                   new Rectangle(28, 482, 150, 44), Theme.ColBg);
        saveBtn.Click += (_, _) => Save();
        hint = Theme.MakeLabel("", Theme.FontSmall, Theme.ColGreen, new Point(194, 473));

        card.Controls.AddRange(new Control[]
        {
            ramLabel, ramBar, fullscreenBox, langLabel, langBox,
            javaLabel, javaField, javaHint, clientLabel, clientField, clientHint,
            holidayBox, holidayInfo,
        });

        Controls.AddRange(new Control[] { card, saveBtn, hint });

        Resize += (_, _) => LayoutControls();
        ApplyTexts();
        LayoutControls();
    }

    public void ApplyTexts()
    {
        fullscreenBox.Text = Strings.T("fullscreen");
        langLabel.Text = Strings.T("language");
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

        settings.Save();

        hint.Text = Strings.T("saved");
        Saved?.Invoke();
    }
}
