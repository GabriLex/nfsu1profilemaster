namespace NFSU1ProfileMaster;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        // Se qualcosa va storto, mostra il testo dell'errore (si puo' copiare) invece di chiudersi in silenzio.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ReportCrash(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ReportCrash(e.ExceptionObject as Exception);
        try
        {
            Strings.Current = LanguageDialog.Ask();      // a ogni avvio
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            ReportCrash(ex);
        }
    }

    private static void ReportCrash(Exception? ex)
    {
        string text = ex?.ToString() ?? "Errore sconosciuto";
        try
        {
            MessageBox.Show("Errore imprevisto / Unexpected error:\n\n" + text + "\n\nCtrl+C copia questo testo / Ctrl+C copies this text.",
                "NFSU1 Profiles Master", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch { /* niente altro da fare */ }
    }
}
