using System.Runtime.InteropServices;

namespace MinecraftLauncher.Forms;

/// <summary>Тёмное оформление системных элементов (заголовок, скроллбары, меню).</summary>
public static class DarkMode
{
    [DllImport("uxtheme.dll", EntryPoint = "#135", SetLastError = true)]
    static extern int SetPreferredAppMode(int appMode);

    [DllImport("uxtheme.dll")]
    static extern void FlushMenuThemes();

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int SetWindowTheme(IntPtr hWnd, string subAppName, string subIdList);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    public static void Enable()
    {
        try
        {
            SetPreferredAppMode(2);   // ForceDark
            FlushMenuThemes();
        }
        catch { /* старые версии Windows — просто останется светлая тема системных элементов */ }
    }

    public static void ApplyTo(Control control)
    {
        if (control == null || !control.IsHandleCreated) return;
        try { SetWindowTheme(control.Handle, "DarkMode_Explorer", null); } catch { }
    }

    public static void ApplyTitleBar(Form form)
    {
        if (form == null || !form.IsHandleCreated) return;
        try
        {
            int on = 1;
            if (DwmSetWindowAttribute(form.Handle, 20, ref on, sizeof(int)) != 0)
                DwmSetWindowAttribute(form.Handle, 19, ref on, sizeof(int));
        }
        catch { }
        ApplyTo(form);
    }
}
