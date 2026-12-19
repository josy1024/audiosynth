using System;
using System.Collections.Generic;
using NAudio.Wave;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>Both WASAPI and WaveOut failed on the output device; the message is the status line.</summary>
    public sealed class AudioOutputException : Exception
    {
        public AudioOutputException(string message, Exception? inner = null) : base(message, inner) { }
    }

    /// <summary>
    /// Opens the main output (stability spec Decision 1, 17): WASAPI first; if that fails, WaveOut on
    /// the same device. Never the Sound Mapper for a known device: it would play somewhere else or
    /// nowhere while the status bar says audio runs (#75).
    /// </summary>
    public static class OutputChain
    {
        /// <param name="target">Friendly name of the device the mix must play on; "" = default device whose name is unknown.</param>
        /// <param name="openWaveOut">Opens WaveOut on a device number (-1 = Sound Mapper).</param>
        /// <param name="waveOutNames">WaveOut product names by device number.</param>
        /// <exception cref="AudioOutputException">Neither works; the message is the status line.</exception>
        public static IWavePlayer Open(string target, Func<IWavePlayer> openWasapi, Func<int, IWavePlayer> openWaveOut,
            IReadOnlyList<string> waveOutNames, out Exception? wasapiFailure)
        {
            wasapiFailure = null;
            try
            {
                return openWasapi();
            }
            catch (Exception ex)
            {
                wasapiFailure = ex;
            }

            int? number = string.IsNullOrWhiteSpace(target) ? -1 : WaveOutDeviceNumber(target, waveOutNames);
            if (number == null)
                throw new AudioOutputException(UiText.NoSound(target, Describe(wasapiFailure)), wasapiFailure);
            try
            {
                return openWaveOut(number.Value);
            }
            catch (Exception ex)
            {
                string name = string.IsNullOrWhiteSpace(target) ? UiText.WindowsDefaultOutput : target;
                throw new AudioOutputException(UiText.NoSound(name, Describe(wasapiFailure)), ex);
            }
        }

        /// <summary>WaveOut device number for a device's friendly name, or null. WaveOut cuts names to
        /// 31 characters, so the longest name the friendly name starts with wins.</summary>
        public static int? WaveOutDeviceNumber(string name, IReadOnlyList<string> names)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            int? best = null;
            for (int i = 0; i < names.Count; i++)
            {
                var n = names[i];
                if (string.IsNullOrEmpty(n) || !name.StartsWith(n, StringComparison.OrdinalIgnoreCase)) continue;
                if (best == null || n.Length > names[best.Value].Length) best = i;
            }
            return best;
        }

        /// <summary>Short, readable reason for a failed output.</summary>
        public static string Describe(Exception? ex) => ex?.HResult switch
        {
            null => "unknown error",
            unchecked((int)0x88890004) => "device invalidated, 0x88890004",
            unchecked((int)0x8889000A) => "device in use by another app, 0x8889000A",
            unchecked((int)0x88890008) => "format not supported, 0x88890008",
            _ => ex.Message,
        };
    }
}
