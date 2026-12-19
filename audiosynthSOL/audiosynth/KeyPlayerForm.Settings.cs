using System.Diagnostics;

namespace audiosynth
{
    /// <summary>App settings (appsettings.json layers, live reload, ⚙ editor) and complete-state save/restore.</summary>
    public partial class KeyPlayerForm
    {
        // ── Settings ────────────────────────────────────────────────────────────

        /// <summary>Load the settings layers and build the key map. Returns warnings for the status bar.</summary>
        private List<string> LoadSettings()
        {
            var result = AppSettingsLoader.Load(settingsPaths);
            settings = result.Settings;
            var warnings = new List<string>(result.Warnings);
            ApplyLayoutFromSettings(warnings);
            return warnings;
        }

        /// <summary>Restore the last session (or the default preset), then octave, window and auto-start.</summary>
        private void ApplyStartupSettings(List<string> warnings)
        {
            string loaded = "";
            SessionState? session = null;
            if (settings.Startup.RestoreLastSession)
            {
                try
                {
                    session = SessionState.Load(SessionState.DefaultPath);
                }
                catch (Exception ex) when (ex is PresetLoadException or IOException or UnauthorizedAccessException)
                {
                    warnings.Add($"Last session not restored: {ex.Message}");
                }
            }

            if (session != null)
            {
                ApplyPreset(session.State);
                loaded = "Last session restored";
            }
            else if (settings.Startup.LoadDefaultPreset && settings.DefaultPreset != null)
            {
                ApplyPreset(settings.DefaultPreset);
                loaded = $"Default preset \"{settings.DefaultPreset.Name}\" loaded";
            }

            // The start octave applies when no session brought its own octave
            if (session?.State.Octave == null)
            {
                CurrentOctave = settings.Startup.StartOctaveOffset;
                UpdateOctaveLabel();
            }

            if (session?.KeyLayout is { } savedLayout && Enum.TryParse(savedLayout, out KeyboardLayout layout) && Enum.IsDefined(layout))
                SetKeyLayout(layout, showStatus: false);

            if (settings.UserInterface.RestoreWindowPosition && session?.WindowBounds is { Length: 4 } b)
                RestoreWindowBounds(new Rectangle(b[0], b[1], b[2], b[3]));

            if (settings.Startup.AutoStartSequencer && !synthEngine.Sequencer.IsRunning)
                btnSeqPlayStop_Click(this, EventArgs.Empty);

            string audio = synthEngine.AudioStatus;
            ShowSettingsMessage(string.IsNullOrEmpty(loaded) ? audio : $"{audio} · {loaded}", warnings);
        }

        private void ShowSettingsMessage(string message, List<string> warnings)
        {
            if (warnings.Count > 0)
            {
                foreach (var w in warnings) Debug.WriteLine($"Settings: {w}");
                string first = warnings[0];
                string more = warnings.Count > 1 ? $" (+{warnings.Count - 1} more)" : "";
                lblStatusBar.Text = $"⚠ Settings: {first}{more}";
            }
            else if (!string.IsNullOrEmpty(message))
            {
                lblStatusBar.Text = message;
            }
        }

        private void RestoreWindowBounds(Rectangle bounds)
        {
            if (bounds.Width < 200 || bounds.Height < 150) return;
            bool visible = Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(bounds));
            if (!visible) return;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
        }

        /// <summary>Watch the user and machine settings files; the editor saves there.</summary>
        private void StartSettingsWatchers()
        {
            settingsReloadTimer.Tick += (_, _) =>
            {
                settingsReloadTimer.Stop();
                ReloadSettings();
            };

            foreach (var file in new[] { settingsPaths.UserFile, settingsPaths.MachineFile })
            {
                try
                {
                    string? dir = Path.GetDirectoryName(file);
                    if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                    var w = new FileSystemWatcher(dir, Path.GetFileName(file))
                    {
                        NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
                        EnableRaisingEvents = true
                    };
                    FileSystemEventHandler changed = (_, _) => QueueSettingsReload();
                    w.Changed += changed;
                    w.Created += changed;
                    w.Deleted += changed;
                    w.Renamed += (_, _) => QueueSettingsReload();
                    settingsWatchers.Add(w);
                }
                catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
                {
                    Debug.WriteLine($"Settings watcher not started for {file}: {ex.Message}");
                }
            }
        }

        /// <summary>Watcher events come on a pool thread and in bursts: debounce on the UI thread.</summary>
        private void QueueSettingsReload()
        {
            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke(new Action(() =>
            {
                settingsReloadTimer.Stop();
                settingsReloadTimer.Start();
            }));
        }

        /// <summary>Apply changed settings live: key map at once, audio by rebuilding the output (state kept).</summary>
        private void ReloadSettings()
        {
            var oldAudio = synthEngine.Options;
            var warnings = LoadSettings();
            var newAudio = AudioOptions.From(settings.Audio);

            string message = "Settings reloaded";
            if (newAudio != oldAudio)
            {
                ResetAudio(newAudio);
                message = "Settings reloaded — audio output restarted";
            }
            ApplyMicSettingsToEngine(); // mic offset may have changed
            ShowSettingsMessage(message, warnings);
        }

        private void btnSettings_Click(object? sender, EventArgs e)
        {
            string? editor = FindConfigEditor();
            if (editor != null && File.Exists(settingsPaths.DescriptorFile))
            {
                try
                {
                    var psi = new ProcessStartInfo(editor) { UseShellExecute = false };
                    psi.ArgumentList.Add(settingsPaths.DescriptorFile);
                    psi.ArgumentList.Add("--owner-pid");
                    psi.ArgumentList.Add(Environment.ProcessId.ToString());
                    Process.Start(psi);
                    lblStatusBar.Text = "Settings editor opened — changes apply when it saves.";
                    EnsureUserSettingsWatcher();
                    return;
                }
                catch (Exception ex)
                {
                    lblStatusBar.Text = $"Settings editor failed to start: {ex.Message}";
                }
            }

            // Fallback: open the user file in the default JSON editor
            try
            {
                if (!File.Exists(settingsPaths.UserFile))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(settingsPaths.UserFile)!);
                    File.WriteAllText(settingsPaths.UserFile, "{\n}\n");
                }
                EnsureUserSettingsWatcher();
                Process.Start(new ProcessStartInfo(settingsPaths.UserFile) { UseShellExecute = true });
                lblStatusBar.Text = "json-config-editor not found — opened appsettings.local.json (set Tools:ConfigEditorPath for the editor).";
            }
            catch (Exception ex)
            {
                lblStatusBar.Text = $"Cannot open settings: {ex.Message}";
            }
        }

        /// <summary>The %APPDATA%\AudioSynth folder may not exist at startup; watch it once it does.</summary>
        private void EnsureUserSettingsWatcher()
        {
            string dir = Path.GetDirectoryName(settingsPaths.UserFile)!;
            if (settingsWatchers.Any(w => string.Equals(w.Path, dir, StringComparison.OrdinalIgnoreCase))) return;
            Directory.CreateDirectory(dir);
            var w = new FileSystemWatcher(dir, Path.GetFileName(settingsPaths.UserFile))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            w.Changed += (_, _) => QueueSettingsReload();
            w.Created += (_, _) => QueueSettingsReload();
            w.Renamed += (_, _) => QueueSettingsReload();
            settingsWatchers.Add(w);
        }

        /// <summary>Tools:ConfigEditorPath, next to the exe, %LOCALAPPDATA%\Programs\JsonConfigEditor, PATH.</summary>
        private string? FindConfigEditor()
        {
            const string exe = "JsonConfigEditor.exe";
            var candidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(settings.Tools.ConfigEditorPath))
                candidates.Add(Environment.ExpandEnvironmentVariables(settings.Tools.ConfigEditorPath));
            candidates.Add(Path.Combine(AppContext.BaseDirectory, exe));
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "JsonConfigEditor", exe));
            foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                try { candidates.Add(Path.Combine(dir.Trim(), exe)); } catch (ArgumentException) { }
            }

            foreach (var c in candidates)
            {
                string path = Directory.Exists(c) ? Path.Combine(c, exe) : c;
                if (File.Exists(path)) return path;
            }
            return null;
        }

        // ── Complete state (session) ────────────────────────────────────────────

        private void btnSaveState_Click(object? sender, EventArgs e) => SaveSession(SessionState.DefaultPath, quiet: false);

        private void btnRestoreState_Click(object? sender, EventArgs e)
        {
            try
            {
                var session = SessionState.Load(SessionState.DefaultPath);
                if (session == null)
                {
                    lblStatusBar.Text = "No saved state yet — press 💾 Save State first.";
                    return;
                }
                ApplyPreset(session.State);
                lblStatusBar.Text = $"State restored from {SessionState.DefaultPath}";
            }
            catch (Exception ex) when (ex is PresetLoadException or IOException or UnauthorizedAccessException)
            {
                lblStatusBar.Text = $"State not restored: {ex.Message}";
            }
        }

        private void SaveSession(string path, bool quiet)
        {
            try
            {
                var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                SessionState.Save(path, new SessionState
                {
                    State = CaptureCurrentPreset("Session"),
                    WindowBounds = new[] { bounds.X, bounds.Y, bounds.Width, bounds.Height },
                    KeyLayout = keyLayout.ToString()
                });
                if (!quiet) lblStatusBar.Text = $"State saved to {path}";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (!quiet) lblStatusBar.Text = $"State not saved: {ex.Message}";
                Debug.WriteLine($"Session save failed: {ex.Message}");
            }
        }
    }
}
