using System.Diagnostics;
using MinecraftLauncher.Core;

namespace MinecraftLauncher.Forms;

/// <summary>Базовое тёмное диалоговое окно.</summary>
public abstract class DarkDialogBase : Form
{
    protected DarkDialogBase(string title, Size clientSize)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = clientSize;
        BackColor = Theme.ColBg;
        ForeColor = Theme.ColText;
        Font = Theme.FontBody;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkMode.ApplyTitleBar(this);
    }
}

/// <summary>Простой диалог ввода строки (например, ник офлайн-аккаунта).</summary>
public sealed class InputDialog : DarkDialogBase
{
    readonly TextBox box;
    readonly Label error;
    readonly Func<string, string> validate;

    public string Value => box.Text.Trim();

    public InputDialog(string title, string prompt, string initial, string okText,
                       Func<string, string> validate = null)
        : base(title, new Size(420, 210))
    {
        this.validate = validate;

        var heading = Theme.MakeLabel(title, Theme.FontSection, Theme.ColText, new Point(24, 18));
        var promptLabel = Theme.MakeLabel(prompt, Theme.FontSmall, Theme.ColMuted, new Point(24, 56));

        var field = new FieldPanel
        {
            Bounds = new Rectangle(24, 84, 372, 36),
            SurfaceColor = Theme.ColBg,
        };
        box = field.Box;
        box.Text = initial;

        error = Theme.MakeLabel("", Theme.FontTiny, Theme.ColRed, new Point(24, 126));

        var cancel = Theme.MakeButton(Strings.T("cancel"), Theme.ColField,
                                      new Rectangle(174, 154, 100, 38), Theme.ColBg);
        var ok = Theme.MakeButton(okText, Theme.ColGreen,
                                  new Rectangle(286, 154, 110, 38), Theme.ColBg);

        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        ok.Click += (_, _) => Confirm();

        Controls.AddRange(new Control[] { heading, promptLabel, field, error, cancel, ok });
        AcceptButton = ok;
        CancelButton = cancel;

        Shown += (_, _) => { box.Focus(); box.SelectAll(); };
    }

    void Confirm()
    {
        var message = validate?.Invoke(Value);
        if (!string.IsNullOrEmpty(message))
        {
            error.Text = message;
            box.Focus();
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Подтверждение действия в стиле лаунчера.</summary>
public sealed class ConfirmDialog : DarkDialogBase
{
    public ConfirmDialog(string title, string message, string okText)
        : base(title, new Size(420, 190))
    {
        var heading = Theme.MakeLabel(title, Theme.FontSection, Theme.ColText, new Point(24, 18));
        var body = new Label
        {
            Text = message,
            Font = Theme.FontSmall,
            ForeColor = Theme.ColMuted,
            AutoSize = false,
            Bounds = new Rectangle(24, 54, 372, 62),
        };

        var cancel = Theme.MakeButton(Strings.T("cancel"), Theme.ColField,
                                      new Rectangle(174, 132, 100, 38), Theme.ColBg);
        var ok = Theme.MakeButton(okText, Theme.ColRed,
                                  new Rectangle(286, 132, 110, 38), Theme.ColBg);

        cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        ok.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

        Controls.AddRange(new Control[] { heading, body, cancel, ok });
        CancelButton = cancel;
    }
}

/// <summary>Вход через Microsoft: показывает код устройства и ждёт подтверждения.</summary>
public sealed class MicrosoftLoginForm : DarkDialogBase
{
    readonly string clientId;

    readonly RoundedPanel codeCard;
    readonly Label intro, codeLabel, status;
    readonly RoundedButton openBtn, copyBtn, cancelBtn, retryBtn;

    CancellationTokenSource cts;
    DeviceCodeInfo code;
    bool running, closing;

    public MicrosoftProfile Profile { get; private set; }

    public MicrosoftLoginForm(string clientId)
        : base(Strings.T("ms_login_title"), new Size(460, 346))
    {
        this.clientId = clientId;

        var title = Theme.MakeLabel(Strings.T("ms_login_title"), Theme.FontTitle,
                                    Theme.ColText, new Point(24, 16));

        intro = new Label
        {
            Text = Strings.T("ms_login_intro"),
            Font = Theme.FontSmall,
            ForeColor = Theme.ColMuted,
            AutoSize = false,
            Bounds = new Rectangle(24, 58, 412, 40),
        };

        codeCard = Theme.MakeCard(new Rectangle(24, 104, 412, 64), Theme.ColBg);
        codeLabel = new Label
        {
            AutoSize = false,
            Bounds = new Rectangle(0, 0, 412, 64),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Consolas", 18f, FontStyle.Bold),
            ForeColor = Theme.ColText,
            BackColor = Color.Transparent,
            Text = "…",
        };
        codeCard.Controls.Add(codeLabel);

        openBtn = Theme.MakeButton(Strings.T("ms_login_open"), Theme.ColBlue,
                                   new Rectangle(24, 184, 200, 38), Theme.ColBg);
        copyBtn = Theme.MakeButton(Strings.T("ms_login_copy"), Theme.ColField,
                                   new Rectangle(236, 184, 200, 38), Theme.ColBg);

        status = new Label
        {
            Text = "",
            Font = Theme.FontTiny,
            ForeColor = Theme.ColMuted,
            AutoSize = false,
            Bounds = new Rectangle(24, 238, 412, 44),
        };

        retryBtn = Theme.MakeButton(Strings.T("retry"), Theme.ColGreen,
                                    new Rectangle(24, 294, 110, 38), Theme.ColBg);
        retryBtn.Visible = false;

        cancelBtn = Theme.MakeButton(Strings.T("cancel"), Theme.ColField,
                                     new Rectangle(326, 294, 110, 38), Theme.ColBg);

        openBtn.Enabled = false;
        copyBtn.Enabled = false;

        openBtn.Click += (_, _) => OpenPage();
        copyBtn.Click += (_, _) => CopyCode();
        retryBtn.Click += (_, _) => _ = RunAsync();
        cancelBtn.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[]
        {
            title, intro, codeCard, openBtn, copyBtn, status, retryBtn, cancelBtn,
        });

        Shown += async (_, _) => await RunAsync();
        FormClosing += (_, _) =>
        {
            closing = true;
            try { cts?.Cancel(); } catch { }
        };
    }

    async Task RunAsync()
    {
        if (running || closing) return;
        running = true;

        retryBtn.Visible = false;
        openBtn.Enabled = false;
        copyBtn.Enabled = false;
        code = null;
        codeLabel.Text = "…";
        status.ForeColor = Theme.ColMuted;
        status.Text = Strings.T("ms_login_getting_code");

        try { cts?.Dispose(); } catch { }
        cts = new CancellationTokenSource();

        try
        {
            code = await MicrosoftAuth.BeginAsync(clientId, cts.Token);
            if (closing || IsDisposed) return;

            codeLabel.Text = code.UserCode;
            openBtn.Enabled = copyBtn.Enabled = true;
            status.Text = Strings.T("ms_login_wait");
            OpenPage();

            var profile = await MicrosoftAuth.WaitForLoginAsync(code, clientId, cts.Token);
            if (closing || IsDisposed) return;

            Profile = profile;
            status.ForeColor = Theme.ColGreen;
            status.Text = Strings.T("ms_login_ok");
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (OperationCanceledException)
        {
            if (!closing && !IsDisposed) ShowError(Strings.T("ms_timeout"));
        }
        catch (Exception ex)
        {
            if (!closing && !IsDisposed) ShowError(ex.Message);
        }
        finally
        {
            running = false;
        }
    }

    void ShowError(string message)
    {
        status.ForeColor = Theme.ColRed;
        status.Text = Strings.T("ms_login_error", message);
        retryBtn.Visible = true;
        openBtn.Enabled = code != null;
        copyBtn.Enabled = code != null;
    }

    void OpenPage()
    {
        if (code == null || string.IsNullOrEmpty(code.VerificationUri)) return;
        try
        {
            Process.Start(new ProcessStartInfo(code.VerificationUri) { UseShellExecute = true });
        }
        catch { /* браузер не открылся — адрес всё равно показан в подсказке */ }
    }

    void CopyCode()
    {
        if (code == null) return;
        try
        {
            Clipboard.SetText(code.UserCode);
            status.ForeColor = Theme.ColMuted;
            status.Text = Strings.T("ms_login_copied");
        }
        catch { /* буфер обмена занят другим приложением */ }
    }
}
