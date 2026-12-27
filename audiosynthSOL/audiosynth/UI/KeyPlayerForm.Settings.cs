using audiosynth.Core;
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
            KnobControl.InvertDirection = settings.Mouse.InvertKnobs;
            var warnings = new List<string>(result.Warnings);
            ApplyLayoutFromSettings(warnings);
            return warnings;
        }

        /// <summary>D120: the look to use; "Windows" reads the app mode of Windows, dark when it is not set.</summary>
        private static bool WantsLight(AppSettings settings) => settings.UserInterface.ChosenTheme switch
        {
            AppTheme.Light => true,
            AppTheme.Windows => Microsoft.Win32.Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0) is 1,
            _ => false,
        };

        /// <summary>D123: change dark and light in all open windows, while everything plays on.</summary>
        private void SwitchLook(bool light)
        {
            if (light == UiColors.Light) return;
            if (UiColors.ToOtherLook().TryGetValue(exportIdleColor.ToArgb(), out var idle)) exportIdleColor = idle;
            UiTheme.Switch(light, Application.OpenForms.Cast<Form>().Append(this).Distinct().ToList());
            ForgetLookPictures();
            ResetSequencerUiCache();
            UpdateAllStepButtons();
            RefreshSimpleSteps(force: true);
        }

        /// <summary>Restore the last session (or the default preset), then octave, window and auto-start.</summary>
        private void ApplyStartupSettings(List<string> warnings)
        {
            string loaded = "";
            SessionState? session = null;
            bool afterCrash = false;
            if (settings.Startup.RestoreLastSession)
            {
                // D17: a broken session is kept aside and session.bak is loaded instead.
                var r = SessionState.LoadWithRecovery(SessionState.DefaultPath, DateTime.Now);
                session = r.Session;
                afterCrash = r.AfterCrash;
                if (r.Message != null) warnings.Add(r.Message);
            }

            if (session != null)
            {
                ApplyPreset(session.State);
                loaded = afterCrash ? Core.UiText.RestoredAfterCrash : Core.UiText.LastSessionRestored;
                soundName = session.SoundName;
                soundChangedForced = session.SoundChanged;
                cleanPending = true;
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

            ApplyAudioChoices(session);

            // D53 / D54: the style's background and the animation switch survive a restart.
            if (session != null)
            {
                currentStyleId = session.StyleId;
                animationOn = !session.AnimationOff;
            }

            if (session?.KeyLayout is { } savedLayout && Enum.TryParse(savedLayout, out KeyboardLayout layout) && Enum.IsDefined(layout))
                SetKeyLayout(layout, showStatus: false);

            if (settings.UserInterface.RestoreWindowPosition && session?.WindowBounds is { Length: 4 } b)
                RestoreWindowBounds(new Rectangle(b[0], b[1], b[2], b[3]));

            if (settings.Startup.AutoStartSequencer && !synthEngine.Sequencer.IsRunning)
                btnSeqPlayStop_Click(this, EventArgs.Empty);

            string audio = synthEngine.AudioStatus;
            ShowSettingsMessage(string.IsNullOrEmpty(loaded) ? audio : $"{audio} · {loaded}", warnings);
            StartAutosave();
            StartUndo();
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
            // D67: only the place comes back; the size follows the scaling of this screen
            bounds = new Rectangle(bounds.Location, Size);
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
            var newAudio = EffectiveAudioOptions();

            string message = Core.UiText.SettingsReloaded;
            if (newAudio != oldAudio)
            {
                ResetAudio(newAudio);
                message = Core.UiText.SettingsReloadedAudioOutput;
            }
            SwitchLook(WantsLight(settings)); // D123
            if (monitorChoice == null) synthEngine.SetMonitorDevice(settings.Audio.MonitorDeviceName ?? "");
            FillOutputPicker();
            FillMonitorPicker();
            ApplyMicSettingsToEngine(); // mic offset may have changed
            ShowSettingsMessage(message, warnings);
        }

        private bool editorBusy;

        /// <summary>⚙: settings editor (downloaded on demand, checked before each start), else the file in the text editor.
        /// Same flow as PraxisRecorder (docs/specs/app-settings.md, decision 14).</summary>
        private async void OpenSettings() => await OpenSettingsAsync();

        private Button btnSettings = null!;

        /// <param name="target">The setting to look for (>_ palette, D107): the editor opens at its section.</param>
        private async Task OpenSettingsAsync(SettingEntry? target = null)
        {
            if (editorBusy) return;
            EnsureUserSettingsWatcher();
            if (!File.Exists(settingsPaths.DescriptorFile))
            {
                OpenUserSettingsFile(Core.UiText.AppsettingsEditorJsonMissing);
                return;
            }

            var tool = ConfigEditorTool.CreateDefault(settings.Tools);
            var plan = tool.Plan();
            switch (plan.Kind)
            {
                case EditorPlanKind.Launch:
                    StartConfigEditor(plan.Candidates!, target);
                    return;

                case EditorPlanKind.NeedsRuntime:
                    if (MessageBox.Show(this,
                            $"{plan.Reason}\n\nIt is free from Microsoft and installed once (may need IT / admin rights).\n\n" +
                            Core.UiText.OpenDownloadPageNow,
                            Core.UiText.AudiosynthSettings, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        OpenUrl(ConfigEditorTool.RuntimeDownloadUrl);
                    OpenUserSettingsFile(plan.Reason!);
                    return;

                case EditorPlanKind.Fallback:
                    OpenUserSettingsFile(plan.Reason!);
                    return;

                case EditorPlanKind.OfferDownload:
                    string shared = tool.InstallRoots[0].Path;
                    if (MessageBox.Show(this,
                            (plan.Reason != null ? plan.Reason + "\n\n" : "") +
                            $"The settings have their own editor (json-config-editor {tool.Version}, about 1 MB).\n\n" +
                            $"Download it from GitHub now? It is checked (SHA256), stored in {shared} and checked again before every start.\n" +
                            Core.UiText.NoOpenSettingsText,
                            Core.UiText.AudiosynthDownloadSettingsEditor, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    {
                        OpenUserSettingsFile(Core.UiText.SettingsEditorNotDownloaded);
                        return;
                    }
                    editorBusy = true;
                    try
                    {
                        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
                        http.DefaultRequestHeaders.UserAgent.ParseAdd("AudioSynth");
                        var progress = new Progress<long>(bytes => lblStatusBar.Text = $"⬇ Downloading settings editor … {bytes / 1024} KB");
                        var exes = await tool.DownloadAsync(http, progress, CancellationToken.None);
                        lblStatusBar.Text = $"Settings editor {tool.Version} downloaded ✓ ({Path.GetDirectoryName(exes[0])})";
                        StartConfigEditor(exes, target);
                    }
                    catch (Exception ex)
                    {
                        OpenUserSettingsFile($"Settings editor not downloaded: {ex.Message} Opened appsettings.local.json.");
                    }
                    finally { editorBusy = false; }
                    return;
            }
        }

        /// <summary>
        /// Start the candidates in order (explicit, bundled, ProgramData, LocalAppData). If application control
        /// (AppLocker, WDAC, Smart App Control) blocks one place, the next one is tried, last the text editor.
        /// </summary>
        private void StartConfigEditor(IReadOnlyList<string> candidates, SettingEntry? target = null)
        {
            var failed = new List<string>();
            foreach (var exe in candidates)
            {
                try
                {
                    string? search = ConfigEditorTool.SupportsSearch(exe) ? target?.SearchText : null;
                    Process.Start(ConfigEditorTool.StartInfo(exe, settingsPaths.DescriptorFile, Environment.ProcessId, target?.Section, search));
                    lblStatusBar.Text = failed.Count > 0
                        ? $"Settings editor started from {Path.GetDirectoryName(exe)} ({failed.Count} other place blocked) — changes apply when it saves."
                        : search != null ? UiText.PaletteSettingShown(target!.Label)
                        : target != null ? UiText.PaletteSettingOpened(target.Label, target.SectionLabel, target.Advanced)
                        : Core.UiText.SettingsEditorOpenedChanges;
                    return;
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
                {
                    failed.Add($"{Path.GetDirectoryName(exe)}: {ex.Message}");
                }
            }
            OpenUserSettingsFile($"Settings editor does not start (application control? {string.Join("; ", failed)}). Opened appsettings.local.json. " +
                                 @"Fix: put the editor into <exe folder>\tools\JsonConfigEditor.");
        }

        /// <summary>Fallback: the user file in the default JSON editor, with the reason in the status bar.</summary>
        private void OpenUserSettingsFile(string reason)
        {
            try
            {
                if (!File.Exists(settingsPaths.UserFile))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(settingsPaths.UserFile)!);
                    File.WriteAllText(settingsPaths.UserFile, "{\n}\n");
                }
                EnsureUserSettingsWatcher();
                try { Process.Start(new ProcessStartInfo(settingsPaths.UserFile) { UseShellExecute = true }); }
                catch (System.ComponentModel.Win32Exception) { Process.Start(new ProcessStartInfo("notepad.exe", $"\"{settingsPaths.UserFile}\"") { UseShellExecute = true }); }
                lblStatusBar.Text = reason;
            }
            catch (Exception ex)
            {
                lblStatusBar.Text = $"Cannot open settings: {ex.Message}";
            }
        }

        private void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { lblStatusBar.Text = $"Open {url} in your browser."; }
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

        // ── Complete state (session) ────────────────────────────────────────────

        /// <summary>#149: the own sound while a style is only previewed.</summary>
        private readonly Core.SoundHold soundHold = new();

        /// <summary>What a save writes: the current state, with the own sound while another one is on trial.</summary>
        private SessionState CaptureSession()
        {
            var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            return soundHold.Keep(new SessionState
            {
                State = CaptureCurrentPreset("Session"),
                WindowBounds = new[] { bounds.X, bounds.Y, bounds.Width, bounds.Height },
                KeyLayout = keyLayout.ToString(),
                OutputDevice = outputChoice,
                MonitorDevice = monitorChoice,
                SoundName = soundName,
                SoundChanged = SoundChanged,
                StyleId = currentStyleId,
                AnimationOff = !animationOn,
            });
        }

        private void SaveSession(string path, bool quiet)
        {
            try
            {
                string json = SessionState.Serialize(CaptureSession());
                SessionState.SaveJson(path, json);
                autosave.Saved(json);
                if (!quiet) lblStatusBar.Text = $"State saved to {path}";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (!quiet) lblStatusBar.Text = $"State not saved: {ex.Message}";
                Debug.WriteLine($"Session save failed: {ex.Message}");
            }
        }

        // ── Autosave and crash save (D17) ───────────────────────────────────────

        private readonly Core.AutosaveScheduler autosave = new();
        private readonly System.Windows.Forms.Timer autosaveTimer = new() { Interval = 1000 };
        /// <summary>Last captured session, for the crash handler when the UI cannot be read.</summary>
        private volatile SessionState? lastCapturedSession;
        private bool autosaveFailedShown;

        /// <summary>After the start restore: from now on the state is worth saving.</summary>
        private void StartAutosave()
        {
            autosaveTimer.Tick += (_, _) => AutosaveTick();
            AutosaveTick(); // baseline: the state the app started with
            autosaveTimer.Start();
        }

        private void AutosaveTick()
        {
            SessionState session;
            string json;
            try
            {
                session = CaptureSession();
                json = SessionState.Serialize(session);
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or NotSupportedException)
            {
                Debug.WriteLine($"Autosave capture failed: {ex.Message}");
                return;
            }
            lastCapturedSession = session;
            if (!autosave.Observe(json, DateTime.Now)) return;
            try
            {
                SessionState.SaveJson(SessionState.DefaultPath, json);
                autosave.Saved(json);
                autosaveFailedShown = false;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"Autosave failed: {ex.Message}");
                if (!autosaveFailedShown) lblStatusBar.Text = $"⚠ Autosave failed: {ex.Message}";
                autosaveFailedShown = true; // retried on the next tick, shown once
            }
        }

        private void StopAutosave()
        {
            autosaveTimer.Stop();
            autosaveTimer.Dispose();
        }

        /// <summary>
        /// Crash handler (D17): save the session marked as crashed. On the UI thread the current state is
        /// read; otherwise (or if that fails) the last autosave capture, at most about a second old.
        /// Before the start restore finished nothing is saved, so a crash at start never overwrites a good session.
        /// </summary>
        internal bool EmergencySave(bool onUiThread)
        {
            SessionState? session = null;
            if (onUiThread && lastCapturedSession != null)
            {
                try { session = CaptureSession(); }
                catch (Exception) { session = null; }
            }
            session ??= lastCapturedSession;
            if (session == null) return false;
            try
            {
                session.Crashed = true;
                SessionState.Save(SessionState.DefaultPath, session);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
