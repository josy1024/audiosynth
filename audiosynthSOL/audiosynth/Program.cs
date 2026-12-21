using System;
using System.Threading;
using System.Windows.Forms;

namespace audiosynth
{
    internal static class Program
    {
        private static KeyPlayerForm? mainForm;
        private static int crashing;

        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Only one AudioSynth: a second start brings the open window to the front (D17).
            using var instance = SingleInstance.TryAcquire();
            if (instance == null)
            {
                SingleInstance.ActivateOther();
                return;
            }

            // Crash handler (D17): save the session, write a crash log, end. The next start restores.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => OnCrash(e.Exception, onUiThread: true);
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                OnCrash(e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString()), onUiThread: false);

            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            // D67: the app knows the Windows scaling and grows its own layout by one factor
            // (UiScaler); WinForms' own font-based auto-scaling is off (AutoScaleMode.None).
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            ApplicationConfiguration.Initialize();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            UiScaler.Init();
            mainForm = new KeyPlayerForm();
            Application.Run(mainForm);
        }

        private static void OnCrash(Exception exception, bool onUiThread)
        {
            if (Interlocked.Exchange(ref crashing, 1) == 1) return; // a crash while handling a crash
            string? log = CrashLog.Write(CrashLog.DefaultFolder, exception, DateTime.Now);
            bool saved = mainForm?.EmergencySave(onUiThread) ?? false;

            if (onUiThread)
            {
                try
                {
                    MessageBox.Show(
                        Core.UiText.CrashHeadline + "\n\n" +
                        (saved ? Core.UiText.CrashSaved : Core.UiText.CrashNotSaved) + "\n\n" +
                        (log != null ? Core.UiText.CrashReport(log) : exception.Message),
                        "AudioSynth", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception) { /* no UI left to show it */ }
            }
            Environment.Exit(1);
        }
    }
}
