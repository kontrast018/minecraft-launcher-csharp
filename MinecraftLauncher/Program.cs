using MinecraftLauncher.Forms;

namespace MinecraftLauncher;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => LogCrash(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => LogCrash(e.ExceptionObject as Exception);

        DarkMode.Enable();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        while (true)
        {
            using var form = new MainForm();
            Application.Run(form);
            if (!form.RestartRequested) break;
        }
    }

    static void LogCrash(Exception ex)
    {
        try
        {
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "crash.log"),
                DateTime.Now.ToString("u") + Environment.NewLine + ex);
        }
        catch { /* некуда записать — молча продолжаем */ }
    }
}
