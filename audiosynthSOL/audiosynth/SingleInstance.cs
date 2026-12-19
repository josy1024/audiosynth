using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace audiosynth
{
    /// <summary>Only one AudioSynth runs per Windows user session (app-settings D17); a second start
    /// brings the open window to the front and exits, so two copies never fight over the audio
    /// device and session.json.</summary>
    public static class SingleInstance
    {
        public const string DefaultName = @"Local\AudioSynth-SingleInstance";

        /// <summary>The held lock, or null when another instance already has it. Keep it until exit.</summary>
        public static Mutex? TryAcquire(string name = DefaultName)
        {
            var mutex = new Mutex(initiallyOwned: false, name);
            try
            {
                if (mutex.WaitOne(0)) return mutex;
            }
            catch (AbandonedMutexException)
            {
                return mutex; // the previous instance crashed: the lock is ours now
            }
            mutex.Dispose();
            return null;
        }

        /// <summary>Restore and focus the window of the AudioSynth that already runs.</summary>
        public static void ActivateOther()
        {
            try
            {
                using var me = Process.GetCurrentProcess();
                foreach (var p in Process.GetProcessesByName(me.ProcessName))
                {
                    using (p)
                    {
                        if (p.Id == me.Id || p.MainWindowHandle == IntPtr.Zero) continue;
                        if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, SwRestore);
                        SetForegroundWindow(p.MainWindowHandle);
                        return;
                    }
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                Debug.WriteLine($"Could not activate the open AudioSynth: {ex.Message}");
            }
        }

        private const int SwRestore = 9;
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
    }
}
