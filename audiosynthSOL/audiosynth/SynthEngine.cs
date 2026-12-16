using System;
using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using Timer = System.Windows.Forms.Timer;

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
    public class SynthEngine
    {
        public const int SampleRate = 44100;
        public const int WasapiLatencyMs = 30;
        public const int FallbackLatencyMs = 100;

        /// <summary>Delays between recovery attempts; the last one repeats while the app runs.</summary>
        private static readonly int[] RetryDelaysMs = { 1000, 2000, 5000 };

        private readonly WaveformViewer viewer;
        private readonly SpectrumViewer? spectrumViewer;
        private readonly Timer retryTimer = new Timer();
        private IWavePlayer? output;
        private int retryAttempt;
        private bool recovering;

        public MasterGrooveboxProvider Groovebox { get; private set; }
        public MonoBassVoice BassVoice => Groovebox.BassVoice;
        public StepSequencer Sequencer => Groovebox.Sequencer;
        public DrumMachine Drums => Groovebox.Drums;
        public StereoChorus Chorus => Groovebox.Chorus;
        public PolyChordSynth Chords => Groovebox.Chords;

        /// <summary>Last audio status line, e.g. "Audio: WASAPI 30 ms".</summary>
        public string AudioStatus { get; private set; } = "";

        /// <summary>Raised on the UI thread when <see cref="AudioStatus"/> changes.</summary>
        public event Action<string>? AudioStatusChanged;

        public SynthEngine(WaveformViewer viewer, SpectrumViewer? spectrumViewer = null)
        {
            this.viewer = viewer;
            this.spectrumViewer = spectrumViewer;
            Groovebox = new MasterGrooveboxProvider(SampleRate);
            retryTimer.Tick += (_, _) => TryRecover();
            StartOutput();
        }

        /// <summary>Queue a note event for the audio thread (thread-safe).</summary>
        public void Enqueue(NoteCommand command) => Groovebox.Enqueue(command);

        public void StopAndDispose()
        {
            StopPlayback();
            retryTimer.Dispose();
        }

        /// <summary>"Reset Audio": new engine state and a new output. The form re-applies its UI afterwards.</summary>
        public void Reset()
        {
            StopPlayback();
            Groovebox = new MasterGrooveboxProvider(SampleRate);
            StartOutput();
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
                SetStatus("Audio unavailable — retrying…");
                BeginRecovery();
            }
        }

        private IWavePlayer CreateOutput(out string status)
        {
            var source = new VisualizationSampleProvider(Groovebox, viewer, spectrumViewer);
            IWavePlayer player;
            try
            {
                var wasapi = new WasapiOut(AudioClientShareMode.Shared, true, WasapiLatencyMs);
                try
                {
                    wasapi.Init(source);
                }
                catch
                {
                    wasapi.Dispose();
                    throw;
                }
                player = wasapi;
                status = $"Audio: WASAPI {WasapiLatencyMs} ms";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"WASAPI unavailable, falling back to WaveOut: {ex.Message}");
                var waveOut = new WaveOutEvent { DesiredLatency = FallbackLatencyMs, NumberOfBuffers = 3 };
                try
                {
                    waveOut.Init(source);
                }
                catch
                {
                    waveOut.Dispose();
                    throw;
                }
                player = waveOut;
                status = $"Audio: fallback WaveOut {FallbackLatencyMs} ms";
            }

            player.PlaybackStopped += OnPlaybackStopped;
            player.Play();
            return player;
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
