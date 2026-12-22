using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using NAudio.Wave;

namespace audiosynth
{
    /// <summary>
    /// Output devices (josy 2026-12-19): the main mix follows the Windows default or a picked
    /// device; the mic monitor always goes to a headset.
    /// </summary>
    public static class AudioDevices
    {
        private static readonly string[] HeadsetWords =
        {
            "headset", "headphone", "kopfhörer", "kopfhoerer", "earphone", "earbud", "buds", "airpods",
        };

        /// <summary>True when the device name says it is worn on the head.</summary>
        public static bool LooksLikeHeadset(string? name) =>
            !string.IsNullOrWhiteSpace(name) &&
            HeadsetWords.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase));

        private static readonly string[] SpeakerWords = { "speaker", "lautsprecher" };

        /// <summary>True when the name says speakers (D73: the KARAOKE howling hint).
        /// Windows names the built-in speakers "Speakers (Realtek …)" /
        /// "Lautsprecher (Realtek …)"; speakers on the same jack get the same
        /// name and the same hint, which fits them too. A headset never counts.</summary>
        public static bool LooksLikeBuiltInSpeakers(string? name) =>
            !string.IsNullOrWhiteSpace(name) && !LooksLikeHeadset(name) &&
            SpeakerWords.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase));

        /// <summary>The device for the monitor: the preferred name if it is there (exact, then partial),
        /// else the first headset, else null (no monitor without a headset).</summary>
        public static string? PickMonitorDevice(IEnumerable<string> names, string? preferred)
        {
            var list = names.ToList();
            if (!string.IsNullOrWhiteSpace(preferred))
            {
                var match = list.FirstOrDefault(n => string.Equals(n, preferred, StringComparison.OrdinalIgnoreCase))
                    ?? list.FirstOrDefault(n => n.Contains(preferred, StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
            }
            return list.FirstOrDefault(LooksLikeHeadset);
        }

        /// <summary>Friendly names of the active output devices; empty if Windows cannot list them.</summary>
        public static IReadOnlyList<string> OutputNames()
        {
            try
            {
                var enumerator = new MMDeviceEnumerator(); // #52: do not dispose, device must stay alive for WasapiOut
                return enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
                    .Select(d => d.FriendlyName).ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Output device list failed: {ex.Message}");
                return Array.Empty<string>();
            }
        }

        /// <summary>WaveOut product names by device number (cut to 31 characters by Windows); empty if unavailable.</summary>
        public static IReadOnlyList<string> WaveOutNames()
        {
            var names = new List<string>();
            try
            {
                for (int i = 0; i < WaveOut.DeviceCount; i++)
                    names.Add(WaveOut.GetCapabilities(i).ProductName ?? "");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"WaveOut device list failed: {ex.Message}");
            }
            return names;
        }

        /// <summary>Active output device by exact or partial name, or null.</summary>
        public static MMDevice? FindOutput(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            try
            {
                var enumerator = new MMDeviceEnumerator(); // #52: do not dispose, device must stay alive for WasapiOut
                var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active).ToList();
                return devices.FirstOrDefault(d => string.Equals(d.FriendlyName, name, StringComparison.OrdinalIgnoreCase))
                    ?? devices.FirstOrDefault(d => d.FriendlyName.Contains(name, StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Device lookup failed: {ex.Message}");
                return null;
            }
        }
    }

    /// <summary>
    /// Windows tells us when the default output or the device list changes. The callbacks come on a
    /// COM thread and must not call back into Core Audio, so they are only posted to the UI thread.
    /// </summary>
    public sealed class DeviceWatcher : IMMNotificationClient, IDisposable
    {
        private readonly SynchronizationContext? ui;
        private MMDeviceEnumerator? enumerator;

        /// <summary>The Windows default output (console role) changed. Raised on the UI thread.</summary>
        public event Action? DefaultOutputChanged;
        /// <summary>A device came, went or changed state. Raised on the UI thread.</summary>
        public event Action? DevicesChanged;

        public DeviceWatcher()
        {
            ui = SynchronizationContext.Current;
            try
            {
                enumerator = new MMDeviceEnumerator();
                enumerator.RegisterEndpointNotificationCallback(this);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Device notifications unavailable: {ex.Message}");
                enumerator?.Dispose();
                enumerator = null;
            }
        }

        private void Post(Action? handler)
        {
            if (handler == null) return;
            if (ui != null) ui.Post(_ => handler(), null);
            else handler();
        }

        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
        {
            if (flow == DataFlow.Render && role == Role.Console) Post(DefaultOutputChanged);
        }

        public void OnDeviceStateChanged(string deviceId, DeviceState newState) => Post(DevicesChanged);
        public void OnDeviceAdded(string pwstrDeviceId) => Post(DevicesChanged);
        public void OnDeviceRemoved(string deviceId) => Post(DevicesChanged);
        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }

        public void Dispose()
        {
            if (enumerator == null) return;
            try { enumerator.UnregisterEndpointNotificationCallback(this); }
            catch (Exception ex) { Debug.WriteLine($"Device notification unregister failed: {ex.Message}"); }
            enumerator.Dispose();
            enumerator = null;
        }
    }

    /// <summary>
    /// The mic monitor signal for the headset output: mono samples from a ring buffer filled by the
    /// main mix, played as stereo. Keeps the delay short: if the two devices drift, old samples are
    /// dropped; missing samples are silence.
    /// </summary>
    public sealed class MonitorProvider : ISampleProvider
    {
        private readonly FloatRingBuffer ring;
        private readonly int maxBacklog;
        private readonly int keepBacklog;
        private float[] mono = new float[1024];

        public MonitorProvider(FloatRingBuffer ring, int sampleRate)
        {
            this.ring = ring;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 2);
            maxBacklog = sampleRate * 80 / 1000;  // > 80 ms behind → catch up
            keepBacklog = sampleRate * 20 / 1000; // to 20 ms
        }

        public WaveFormat WaveFormat { get; }

        public int Read(float[] buffer, int offset, int count)
        {
            int frames = count / 2;
            if (mono.Length < frames) mono = new float[frames];
            if (ring.Count > maxBacklog + frames) ring.DropOldest(keepBacklog + frames);
            int got = ring.Read(mono.AsSpan(0, frames));
            for (int i = 0; i < frames; i++)
            {
                float s = i < got ? mono[i] : 0f;
                buffer[offset + 2 * i] = s;
                buffer[offset + 2 * i + 1] = s;
            }
            return frames * 2;
        }
    }
}
