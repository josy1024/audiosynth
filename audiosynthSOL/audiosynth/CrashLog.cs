using System;
using System.IO;
using System.Linq;

namespace audiosynth
{
    /// <summary>Crash logs in %APPDATA%\AudioSynth\logs (app-settings D17): one file per crash,
    /// the last <see cref="MaxFiles"/> are kept. Never throws: it runs inside the crash handler.</summary>
    public static class CrashLog
    {
        public const int MaxFiles = 10;

        public static string DefaultFolder => Path.Combine(SettingsPaths.UserDataFolder, "logs");

        /// <summary>Writes the log and returns its path, or null if it could not be written.</summary>
        public static string? Write(string folder, Exception exception, DateTime now)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, $"crash-{now:yyyy-MM-dd_HH-mm-ss-fff}.txt");
                string version = typeof(CrashLog).Assembly.GetName().Version?.ToString() ?? "?";
                File.WriteAllText(path,
                    $"AudioSynth {version} crashed at {now:yyyy-MM-dd HH:mm:ss}{Environment.NewLine}" +
                    $"{Environment.OSVersion}, .NET {Environment.Version}{Environment.NewLine}{Environment.NewLine}" +
                    exception);

                foreach (var old in Directory.GetFiles(folder, "crash-*.txt").OrderBy(f => f).SkipLast(MaxFiles))
                {
                    try { File.Delete(old); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
                return path;
            }
            catch (Exception)
            {
                return null; // a crash log must never cause a second crash
            }
        }
    }
}
