using System;
using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using Timer = System.Windows.Forms.Timer;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// Master Audio Engine orchestrating the Groovebox sound engine:
    /// MonoBassVoice, StepSequencer, DrumMachine, and StereoChorus,
    /// feeding into the audio output, WaveformViewer oscilloscope, and SpectrumViewer FFT bars.
    ///
    /// Output: WASAPI shared mode (low latency); falls back to WaveOut if WASAPI cannot start.
    /// If the device fails during playback (e.g. headset unplugged), only the output is rebuilt on the
    /// current default device, so patterns and knob settings survive. Create on the UI thread.
    /// </summary>
    /// <summary>Output settings from appsettings.json (Audio section).</summary>
    public sealed record AudioOptions(string OutputDeviceName = "", int SampleRateHz = 44100, int LatencyMs = 30)
    {
        public static AudioOptions From(AudioSettings s) => new(s.OutputDeviceName ?? "", s.SampleRateHz, s.LatencyMs);
    }

    public class SynthEngine
    {
        public const int FallbackLatencyMs = 100;

        /// <summary>Delays between recovery attempts; the last one repeats while the app runs.</summary>
        private static readonly int[] RetryDelaysMs = { 1000, 2000, 5000 };

        private readonly WaveformViewer viewer;
        private readonly SpectrumViewer? spectrumViewer;
        private readonly Timer retryTimer = new Timer();
        private IWavePlayer? output;
        private int retryAttempt;
        private bool recovering;

        // Follow the Windows default output (josy 2026-12-19); debounced, Windows sends bursts.
        private readonly DeviceWatcher deviceWatcher;
        private readonly Timer followTimer = new Timer { Interval = 700 };

        // Mic monitor: its own output, always a headset (josy 2026-12-19).
        private IWavePlayer? monitorOutput;
        private bool monitorEnabled;
        /// <summary>Preferred monitor device; "" = the first headset.</summary>
        public string MonitorDeviceName { get; private set; } = "";
        /// <summary>Device the monitor plays on, or null.</summary>
        public string? MonitorDeviceInUse { get; private set; }
        /// <summary>Device the main mix plays on ("" = Windows would not say);
        /// the KARAOKE howling hint (D73) reads it.</summary>
        public string MainOutputName { get; private set; } = "";

        public MasterGrooveboxProvider Groovebox { get; private set; }
        public MonoBassVoice BassVoice => Groovebox.BassVoice;
        public StepSequencer Sequencer => Groovebox.Sequencer;
        public DrumMachine Drums => Groovebox.Drums;
        public StereoChorus Chorus => Groovebox.Chorus;
        public double ReverbAmount { set => Groovebox.ReverbAmount = value; }
        public void SetRoomDetails(double size, double decay, double predelayMs) => Groovebox.SetRoomDetails(size, decay, predelayMs);
        public double EchoAmount { set => Groovebox.Echo.Amount = value; }
        /// <summary>Echo time in sixteenths (D35).</summary>
        public double EchoSixteenths { get => Groovebox.Echo.Sixteenths; set => Groovebox.Echo.Sixteenths = value; }
        public Core.NoiseLane Noise => Groovebox.Noise;
        public PolyChordSynth Chords => Groovebox.Chords;

        /// <summary>Last audio status line, e.g. "Audio: WASAPI 30 ms".</summary>
        public string AudioStatus { get; private set; } = "";

        /// <summary>Raised on the UI thread when <see cref="AudioStatus"/> changes.</summary>
        public event Action<string>? AudioStatusChanged;

        /// <summary>Device, sample rate and latency in use. Change with <see cref="Reset(AudioOptions)"/>.</summary>
        public AudioOptions Options { get; private set; }

        public int SampleRate => Options.SampleRateHz;

        public SynthEngine(WaveformViewer viewer, SpectrumViewer? spectrumViewer = null, AudioOptions? options = null)
        {
            this.viewer = viewer;
            this.spectrumViewer = spectrumViewer;
            Options = options ?? new AudioOptions();
            Groovebox = new MasterGrooveboxProvider(SampleRate);
            retryTimer.Tick += (_, _) => TryRecover();
            followTimer.Tick += (_, _) => FollowWindowsDefault();
            deviceWatcher = new DeviceWatcher();
            deviceWatcher.DefaultOutputChanged += () => { followTimer.Stop(); followTimer.Start(); };
            deviceWatcher.DevicesChanged += OnDevicesChanged;
            StartOutput();
        }

        /// <summary>True when the main mix follows the Windows default output.</summary>
        public bool FollowsWindowsDefault => string.IsNullOrWhiteSpace(Options.OutputDeviceName);

        /// <summary>Play the main mix on another device ("" = Windows default, and follow it).
        /// Only the output is rebuilt: the loop, patterns and knobs keep running.</summary>
        public void SwitchOutput(string deviceName)
        {
            Options = Options with { OutputDeviceName = deviceName ?? "" };
            RestartOutput();
        }

        private void RestartOutput()
        {
            retryTimer.Stop();
            recovering = false;
            DisposeOutput();
            StartOutput();
        }

        private void FollowWindowsDefault()
        {
            followTimer.Stop();
            if (!FollowsWindowsDefault) return; // a picked device stays
            RestartOutput();
            SetStatus(UiText.WindowsDefaultChanged(AudioStatus));
        }

        private void OnDevicesChanged()
        {
            // A device came back or changed (e.g. the driver was restarted): retry a broken output now (#75).
            if (recovering)
            {
                retryAttempt = 0;
                TryRecover();
            }
            // Headset plugged in or out: the monitor finds its device again.
            if (monitorEnabled && MonitorDeviceInUse != AudioDevices.PickMonitorDevice(AudioDevices.OutputNames(), MonitorDeviceName))
                UpdateMonitor();
        }

        /// <summary>Monitor on/off. Returns false (and stays off) when no headset is there.</summary>
        public bool SetMonitor(bool enabled)
        {
            monitorEnabled = enabled;
            return UpdateMonitor();
        }

        /// <summary>Pick the monitor device ("" = first headset); applies at once while it is on.</summary>
        public bool SetMonitorDevice(string deviceName)
        {
            MonitorDeviceName = deviceName ?? "";
            return UpdateMonitor();
        }

        private bool UpdateMonitor()
        {
            DisposeMonitor();
            if (!monitorEnabled) return true;
            var name = AudioDevices.PickMonitorDevice(AudioDevices.OutputNames(), MonitorDeviceName);
            var device = AudioDevices.FindOutput(name);
            if (device == null)
            {
                SetStatus(UiText.MonitorNoHeadset);
                return false;
            }
            try
            {
                var ring = new FloatRingBuffer(SampleRate / 2);
                var player = new WasapiOut(device, AudioClientShareMode.Shared, true, Options.LatencyMs);
                player.Init(new MonitorProvider(ring, SampleRate));
                player.Play();
                monitorOutput = player;
                MonitorDeviceInUse = device.FriendlyName;
                Groovebox.MonitorRing = ring;
                SetStatus(UiText.MonitorOn(device.FriendlyName));
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Monitor output failed: {ex.Message}");
                DisposeMonitor();
                SetStatus(UiText.MonitorFailed(device.FriendlyName, ex.Message));
                return false;
            }
        }

        private void DisposeMonitor()
        {
            Groovebox.MonitorRing = null;
            MonitorDeviceInUse = null;
            var player = monitorOutput;
            monitorOutput = null;
            if (player == null) return;
            try { player.Stop(); } catch (Exception ex) { Debug.WriteLine($"Monitor stop failed: {ex.Message}"); }
            try { player.Dispose(); } catch (Exception ex) { Debug.WriteLine($"Monitor dispose failed: {ex.Message}"); }
        }

        /// <summary>Queue a note event for the audio thread (thread-safe).</summary>
        public void Enqueue(NoteCommand command) => Groovebox.Enqueue(command);

        public void StopAndDispose()
        {
            StopPlayback();
            DisposeMonitor();
            deviceWatcher.Dispose();
            followTimer.Dispose();
            retryTimer.Dispose();
        }

        /// <summary>"Reset Audio": new engine state and a new output. The form re-applies its UI afterwards.</summary>
        public void Reset(AudioOptions? newOptions = null)
        {
            StopPlayback();
            if (newOptions != null) Options = newOptions;
            var previous = Groovebox;
            Groovebox = new MasterGrooveboxProvider(SampleRate);
            Groovebox.AdoptMicLoops(previous);
            StartOutput();
            UpdateMonitor(); // new provider: attach the monitor ring again
        }

        private void StopPlayback()
        {
            retryTimer.Stop();
            recovering = false;
            Groovebox.Sequencer.Stop();
            Groovebox.BassVoice.Stop();
            Groovebox.Chords.StopAll();
            DisposeOutput();
        }

        private void StartOutput()
        {
            try
            {
                output = CreateOutput(out string status);
                SetStatus(status);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Audio output failed to start: {ex}");
                output = null;
                SetStatus(ex is AudioOutputException ? ex.Message : "Audio unavailable — retrying…");
                BeginRecovery();
            }
        }

        private IWavePlayer CreateOutput(out string status)
        {
            var source = new VisualizationSampleProvider(Groovebox, viewer, spectrumViewer);
            var device = FindDevice(Options.OutputDeviceName, out string? deviceNote);
            // The device the mix must play on, by name, so the WaveOut fallback opens the same one (#75).
            var target = device ?? DefaultDevice();
            string targetName = target?.FriendlyName ?? "";
            MainOutputName = targetName;

            var player = OutputChain.Open(targetName,
                () =>
                {
                    var wasapi = target != null
                        ? new WasapiOut(target, AudioClientShareMode.Shared, true, Options.LatencyMs)
                        : new WasapiOut(AudioClientShareMode.Shared, true, Options.LatencyMs);
                    try { wasapi.Init(source); }
                    catch { wasapi.Dispose(); throw; }
                    return wasapi;
                },
                number =>
                {
                    var waveOut = new WaveOutEvent { DeviceNumber = number, DesiredLatency = FallbackLatencyMs, NumberOfBuffers = 3 };
                    try { waveOut.Init(source); }
                    catch { waveOut.Dispose(); throw; }
                    return waveOut;
                },
                AudioDevices.WaveOutNames(), out var wasapiFailure);

            string where = targetName.Length > 0 ? $" on {targetName}" : "";
            if (wasapiFailure == null)
            {
                status = $"Audio: WASAPI {Options.LatencyMs} ms, {Options.SampleRateHz / 1000.0:0.#} kHz{where}{deviceNote}";
            }
            else
            {
                Debug.WriteLine($"WASAPI unavailable, fell back to WaveOut: {wasapiFailure.Message}");
                status = $"Audio: fallback WaveOut {FallbackLatencyMs} ms{where} (WASAPI failed: {OutputChain.Describe(wasapiFailure)}){deviceNote}";
            }

            player.PlaybackStopped += OnPlaybackStopped;
            player.Play();
            return player;
        }

        /// <summary>The Windows default output (console role), or null if Windows cannot say.</summary>
        private static MMDevice? DefaultDevice()
        {
            try
            {
                var enumerator = new MMDeviceEnumerator(); // #52: do not dispose, device must stay alive for WasapiOut
                return enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Default device lookup failed: {ex.Message}");
                return null;
            }
        }

        /// <summary>Find an active output device by name (exact first, then partial, case-insensitive). Empty name = Windows default.</summary>
        private static MMDevice? FindDevice(string name, out string? note)
        {
            note = null;
            if (string.IsNullOrWhiteSpace(name)) return null;
            try
            {
                var enumerator = new MMDeviceEnumerator(); // #52: do not dispose, device must stay alive for WasapiOut
                var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active).ToList();
                var match = devices.FirstOrDefault(d => string.Equals(d.FriendlyName, name, StringComparison.OrdinalIgnoreCase))
                    ?? devices.FirstOrDefault(d => d.FriendlyName.Contains(name, StringComparison.OrdinalIgnoreCase));
                if (match == null) note = $" (device \"{name}\" not found, using default)";
                return match;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Device lookup failed: {ex.Message}");
                note = " (device list unavailable, using default)";
                return null;
            }
        }

        private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
        {
            // A normal Stop() has no exception; only a device failure triggers recovery.
            if (!ReferenceEquals(sender, output) || e.Exception == null) return;
            Debug.WriteLine($"Audio device lost: {e.Exception.Message}");
            DisposeOutput();
            SetStatus("Audio device lost — retrying…");
            BeginRecovery();
        }

        private void BeginRecovery()
        {
            recovering = true;
            retryAttempt = 0;
            ScheduleRetry();
        }

        private void ScheduleRetry()
        {
            retryTimer.Interval = RetryDelaysMs[Math.Min(retryAttempt, RetryDelaysMs.Length - 1)];
            retryTimer.Start();
        }

        private void TryRecover()
        {
            retryTimer.Stop();
            if (!recovering) return;
            retryAttempt++;
            try
            {
                output = CreateOutput(out string status);
                recovering = false;
                SetStatus($"Audio restored — {status}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Audio recovery attempt {retryAttempt} failed: {ex.Message}");
                output = null;
                if (ex is AudioOutputException && ex.Message != AudioStatus) SetStatus(ex.Message);
                ScheduleRetry();
            }
        }

        private void DisposeOutput()
        {
            var player = output;
            output = null;
            if (player == null) return;
            player.PlaybackStopped -= OnPlaybackStopped;
            try
            {
                player.Stop();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Audio output stop failed: {ex.Message}");
            }
            try
            {
                player.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Audio output dispose failed: {ex.Message}");
            }
        }

        private void SetStatus(string status)
        {
            AudioStatus = status;
            AudioStatusChanged?.Invoke(status);
        }
    }
}
