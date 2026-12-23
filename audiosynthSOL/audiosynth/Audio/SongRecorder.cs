using System;
using System.IO;
using System.Threading;
using NAudio.Wave;

namespace audiosynth
{
    /// <summary>
    /// Records the finished mix live into a stereo 16-bit WAV (D85, #56), like a tape recorder.
    /// The audio thread only copies its block into a lock-free ring; a background thread writes the
    /// file, so a slow disk never makes the sound stutter. The file lies in a temp folder until
    /// <see cref="SaveTo"/> moves it to where the player wants it.
    /// </summary>
    public sealed class SongRecorder : IDisposable
    {
        /// <summary>A forgotten recording ends here (about 300 MB).</summary>
        public const int MaxMinutes = 30;
        private const int RingSeconds = 4;

        private readonly FloatRingBuffer ring;
        private readonly Thread writerThread;
        private readonly WaveFileWriter writer;
        private readonly int sampleRate;
        private readonly long maxSamples;
        private long samplesWritten, samplesLost;
        private volatile bool stopping;
        private volatile Exception? error;

        public SongRecorder(string folder, int sampleRate, double maxSeconds = MaxMinutes * 60)
        {
            this.sampleRate = sampleRate;
            maxSamples = (long)(maxSeconds * sampleRate) * 2;
            Directory.CreateDirectory(folder);
            TempPath = Path.Combine(folder, $"song-{Guid.NewGuid():N}.wav");
            ring = new FloatRingBuffer(sampleRate * 2 * RingSeconds);
            writer = new WaveFileWriter(TempPath, new WaveFormat(sampleRate, 16, 2));
            writerThread = new Thread(WriteLoop) { IsBackground = true, Name = "Song recorder" };
            writerThread.Start();
        }

        public static string DefaultFolder => Path.Combine(Path.GetTempPath(), "AudioSynth");

        /// <summary>The recording before it is saved.</summary>
        public string TempPath { get; }
        public double Seconds => Interlocked.Read(ref samplesWritten) / 2 / (double)sampleRate;
        /// <summary>The longest length is reached; nothing more is recorded.</summary>
        public bool IsFull => Interlocked.Read(ref samplesWritten) >= maxSamples;
        /// <summary>Samples the disk was too slow for; 0 in a clean recording.</summary>
        public long SamplesLost => Interlocked.Read(ref samplesLost);
        /// <summary>Why writing stopped early (e.g. disk full), or null.</summary>
        public Exception? Error => error;

        /// <summary>Audio thread: one interleaved stereo block. No locks, no allocation.</summary>
        public void Capture(ReadOnlySpan<float> block)
        {
            if (stopping || error != null) return;
            int taken = ring.Write(block);
            if (taken < block.Length) Interlocked.Add(ref samplesLost, block.Length - taken);
        }

        /// <summary>Ends the recording and closes the file. Safe to call twice.</summary>
        public void Stop()
        {
            stopping = true;
            writerThread.Join();
        }

        /// <summary>Stops if needed and moves the recording to <paramref name="path"/>. If that fails, the recording stays.</summary>
        public void SaveTo(string path)
        {
            Stop();
            File.Move(TempPath, path, overwrite: true);
        }

        /// <summary>Stops and throws an unsaved recording away.</summary>
        public void Dispose()
        {
            Stop();
            try { File.Delete(TempPath); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { } // the temp folder cleans itself
        }

        private void WriteLoop()
        {
            var samples = new float[8192];
            var bytes = new byte[samples.Length * 2];
            try
            {
                while (true)
                {
                    bool last = stopping; // read before the ring: what came before Stop is still written
                    int n;
                    while ((n = ring.Read(samples)) > 0)
                    {
                        n = (int)Math.Min(n, maxSamples - samplesWritten);
                        if (n <= 0) continue; // full: keep emptying the ring
                        WavWriter.ToPcm16(samples.AsSpan(0, n), bytes);
                        writer.Write(bytes, 0, n * 2);
                        Interlocked.Add(ref samplesWritten, n);
                    }
                    if (last) break;
                    Thread.Sleep(30);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { error = ex; }
            finally
            {
                try { writer.Dispose(); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { error ??= ex; }
            }
        }
    }
}
