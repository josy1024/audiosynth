using System;
using System.IO;
using NAudio.Wave;

namespace audiosynth
{
    /// <summary>Writes float samples as a 16-bit PCM WAV file (mic loop export; <see cref="SongRecorder"/> shares the conversion).</summary>
    public static class WavWriter
    {
        /// <summary>Mono 16-bit at <paramref name="sampleRate"/>. Samples are clipped to ±1. Written to a temp file first.</summary>
        public static void WriteMono16(string path, ReadOnlySpan<float> samples, int sampleRate)
        {
            string? dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            using (var writer = new WaveFileWriter(tmp, new WaveFormat(sampleRate, 16, 1)))
            {
                var bytes = new byte[samples.Length * 2];
                ToPcm16(samples, bytes);
                writer.Write(bytes, 0, bytes.Length);
            }
            File.Move(tmp, path, overwrite: true);
        }

        /// <summary>Float samples to 16-bit little-endian, clipped to ±1; NaN and infinity become silence.</summary>
        public static void ToPcm16(ReadOnlySpan<float> samples, Span<byte> bytes)
        {
            for (int i = 0; i < samples.Length; i++)
            {
                float s = float.IsFinite(samples[i]) ? Math.Clamp(samples[i], -1f, 1f) : 0f;
                short v = (short)Math.Round(s * short.MaxValue);
                bytes[i * 2] = (byte)(v & 0xFF);
                bytes[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
            }
        }
    }
}
