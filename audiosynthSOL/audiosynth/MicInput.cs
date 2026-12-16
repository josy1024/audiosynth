using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Dsp;
using NAudio.Wave;

namespace audiosynth
{
    /// <summary>
    /// Microphone input (v0.3.2): WASAPI shared capture on the default recording device, converted to mono,
    /// resampled to the engine rate and written into a lock-free ring buffer that the audio thread reads.
    /// Create and control on the UI thread. Errors (no device, blocked by Windows privacy settings, device lost)
    /// are reported through <see cref="Failed"/>; the rest of the app keeps working.
    /// </summary>
    public sealed class MicInput : IDisposable
    {
        /// <summary>WASAPI capture buffer; part of the latency compensation.</summary>
        public const int CaptureBufferMs = 20;

        private readonly int engineRate;
        private FloatRingBuffer target;
        private WasapiCapture? capture;
        private WdlResampler? resampler;
        private float[] mono = new float[4096];
        private float[] resampled = new float[8192];

        /// <summary>Raised when capture stops with an error. May come on a capture thread.</summary>
        public event Action<string>? Failed;

        public bool IsRunning => capture != null;
        public string DeviceName { get; private set; } = "";

        public MicInput(FloatRingBuffer target, int engineRate)
        {
            this.target = target;
            this.engineRate = engineRate;
        }

        /// <summary>After "Reset Audio" the engine has a new ring buffer.</summary>
        public void Retarget(FloatRingBuffer ring) => target = ring;

        /// <summary>Start capturing. Returns false with a readable message if the microphone cannot be used.</summary>
        public bool Start(out string message)
        {
            if (capture != null)
            {
                message = $"Mic: {DeviceName}";
                return true;
            }

            try
            {
                using var enumerator = new MMDeviceEnumerator();
                if (!enumerator.HasDefaultAudioEndpoint(DataFlow.Capture, Role.Console))
                {
                    message = "No microphone found — connect one or enable it in the Windows sound settings.";
                    return false;
                }
                var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Console);
                DeviceName = device.FriendlyName;

                var c = new WasapiCapture(device, true, CaptureBufferMs);
                var format = c.WaveFormat;
                resampler = null;
                if (format.SampleRate != engineRate)
                {
                    resampler = new WdlResampler();
                    resampler.SetMode(true, 2, false);
                    resampler.SetFilterParms();
                    resampler.SetFeedMode(true);
                    resampler.SetRates(format.SampleRate, engineRate);
                }
                c.DataAvailable += OnDataAvailable;
                c.RecordingStopped += OnRecordingStopped;
                c.StartRecording();
                capture = c;
                message = $"Mic: {DeviceName} ({format.SampleRate / 1000.0:0.#} kHz)";
                return true;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is COMException com && (uint)com.HResult == 0x80070005)
            {
                Stop();
                message = "Microphone blocked — allow desktop apps to use the microphone in Windows Settings › Privacy › Microphone.";
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Mic start failed: {ex}");
                Stop();
                message = $"Microphone unavailable: {ex.Message}";
                return false;
            }
        }

        public void Stop()
        {
            var c = capture;
            capture = null;
            if (c == null) return;
            c.DataAvailable -= OnDataAvailable;
            c.RecordingStopped -= OnRecordingStopped;
            try { c.StopRecording(); } catch (Exception ex) { Debug.WriteLine($"Mic stop failed: {ex.Message}"); }
            try { c.Dispose(); } catch (Exception ex) { Debug.WriteLine($"Mic dispose failed: {ex.Message}"); }
        }

        public void Dispose() => Stop();

        private void OnRecordingStopped(object? sender, StoppedEventArgs e)
        {
            if (e.Exception == null || !ReferenceEquals(sender, capture)) return;
            Debug.WriteLine($"Mic lost: {e.Exception.Message}");
            Failed?.Invoke($"Microphone lost: {e.Exception.Message}");
        }

        private void OnDataAvailable(object? sender, WaveInEventArgs e)
        {
            if (sender is not WasapiCapture c) return;
            int frames = ToMono(e.Buffer, e.BytesRecorded, c.WaveFormat);
            if (frames <= 0) return;

            if (resampler == null)
            {
                target.Write(mono.AsSpan(0, frames));
                return;
            }

            int needed = resampler.ResamplePrepare(frames, 1, out float[] inBuffer, out int inOffset);
            Array.Copy(mono, 0, inBuffer, inOffset, Math.Min(frames, needed));
            int maxOut = (int)((long)frames * engineRate / c.WaveFormat.SampleRate) + 64;
            if (resampled.Length < maxOut) resampled = new float[maxOut];
            int produced = resampler.ResampleOut(resampled, 0, Math.Min(frames, needed), maxOut, 1);
            target.Write(resampled.AsSpan(0, produced));
        }

        /// <summary>Interleaved capture bytes (float 32 or PCM 16/24/32) → mono floats in <see cref="mono"/>.</summary>
        private int ToMono(byte[] data, int bytes, WaveFormat format)
        {
            int channels = Math.Max(1, format.Channels);
            int bytesPerSample = format.BitsPerSample / 8;
            if (bytesPerSample <= 0) return 0;
            int frames = bytes / (bytesPerSample * channels);
            if (mono.Length < frames) mono = new float[frames];

            bool isFloat = format.Encoding == WaveFormatEncoding.IeeeFloat ||
                           (format is WaveFormatExtensible ext && ext.SubFormat == NAudio.Dmo.AudioMediaSubtypes.MEDIASUBTYPE_IEEE_FLOAT);

            // Use the loudest channel of this block instead of the average: many laptop / array mics
            // deliver the voice on one channel only, and averaging would cost 6 dB or more.
            int loudest = channels == 1 ? 0 : LoudestChannel(data, frames, channels, bytesPerSample, isFloat);
            for (int f = 0; f < frames; f++)
            {
                int at = (f * channels + loudest) * bytesPerSample;
                mono[f] = ReadSample(data, at, bytesPerSample, isFloat);
            }
            return frames;
        }

        private static int LoudestChannel(byte[] data, int frames, int channels, int bytesPerSample, bool isFloat)
        {
            int best = 0;
            double bestEnergy = -1;
            for (int ch = 0; ch < channels; ch++)
            {
                double energy = 0;
                for (int f = 0; f < frames; f++)
                {
                    float s = ReadSample(data, (f * channels + ch) * bytesPerSample, bytesPerSample, isFloat);
                    energy += s * s;
                }
                if (energy > bestEnergy) { bestEnergy = energy; best = ch; }
            }
            return best;
        }

        private static float ReadSample(byte[] d, int at, int size, bool isFloat)
        {
            if (isFloat && size == 4) return BitConverter.ToSingle(d, at);
            return size switch
            {
                2 => BitConverter.ToInt16(d, at) / 32768f,
                3 => ((d[at] | (d[at + 1] << 8) | ((sbyte)d[at + 2] << 16))) / 8388608f,
                4 => BitConverter.ToInt32(d, at) / 2147483648f,
                _ => 0f
            };
        }
    }
}
