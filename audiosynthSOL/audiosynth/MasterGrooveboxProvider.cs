using System;
using NAudio.Wave;

namespace audiosynth
{
    /// <summary>
    /// Master stereo audio provider for the Groovebox:
    /// Coordinates the StepSequencer, MonoBassVoice, DrumMachine, and StereoChorus
    /// into a synchronized stereo output stream.
    /// </summary>
    public class MasterGrooveboxProvider : ISampleProvider
    {
        public WaveFormat WaveFormat { get; }

        public MonoBassVoice BassVoice { get; }
        public StepSequencer Sequencer { get; }
        public DrumMachine Drums { get; }
        public StereoChorus Chorus { get; }
        public PolyChordSynth Chords { get; }

        public float MasterVolume { get; set; } = 0.85f;
        public int ActiveStepIndex => Sequencer.IsRunning ? Sequencer.CurrentStepIndex : drumFreeRunStep;

        public event Action<int>? DrumFreeRunStepTriggered;

        private readonly float[] monoVoiceBuffer = new float[1];
        private readonly int sampleRate;
        private long drumFreeRunCounter = 0;
        private int drumFreeRunStep = -1;

        public MasterGrooveboxProvider(int sampleRate = 44100)
        {
            this.sampleRate = sampleRate;
            // Stereo output (2 channels)
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 2);

            BassVoice = new MonoBassVoice(sampleRate);
            Sequencer = new StepSequencer(BassVoice, sampleRate);
            Drums = new DrumMachine(sampleRate) { IsEnabled = false };
            Chorus = new StereoChorus(sampleRate) { IsEnabled = false };
            Chords = new PolyChordSynth(sampleRate) { IsEnabled = false };

            // Connect sequencer step trigger to drum machine
            Sequencer.StepTriggered += stepIndex =>
            {
                Drums.TriggerStep(stepIndex);
            };

            // Trigger polyphonic chord at the start of every 16-step bar
            Sequencer.BarStarted += barIndex =>
            {
                Chords.TriggerProgressionChord(Sequencer.BaseRootFrequency, Sequencer.TranspositionSemitones, barIndex);
            };
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int frames = count / 2; // 2 channels (interleaved Left/Right)

            for (int i = 0; i < frames; i++)
            {
                // 1. Advance sequencer clock by 1 sample frame (or free-run drum clock if seq is stopped)
                if (Sequencer.IsRunning)
                {
                    Sequencer.AdvanceSample();
                    drumFreeRunCounter = 0;
                    drumFreeRunStep = -1;
                }
                else if (Drums.IsEnabled)
                {
                    double bpm = Math.Max(40.0, Sequencer.BPM);
                    long stepSamples = Math.Max(1, (long)((sampleRate * 60.0) / (bpm * 4.0)));
                    if (drumFreeRunStep < 0)
                    {
                        drumFreeRunStep = 0;
                        drumFreeRunCounter = 0;
                        Drums.TriggerStep(0);
                        DrumFreeRunStepTriggered?.Invoke(0);
                    }
                    else
                    {
                        drumFreeRunCounter++;
                        if (drumFreeRunCounter >= stepSamples)
                        {
                            drumFreeRunCounter = 0;
                            drumFreeRunStep = (drumFreeRunStep + 1) % 16;
                            Drums.TriggerStep(drumFreeRunStep);
                            DrumFreeRunStepTriggered?.Invoke(drumFreeRunStep);
                        }
                    }
                }
                else
                {
                    drumFreeRunStep = -1;
                    drumFreeRunCounter = 0;
                }

                // 2. Read 1 sample from MonoBassVoice
                BassVoice.Read(monoVoiceBuffer, 0, 1);
                float bassSample = monoVoiceBuffer[0];

                // 3. Process bass through Stereo Chorus
                Chorus.Process(bassSample, out float leftBass, out float rightBass);

                // 4. Read 1 sample from Drum Machine & Polyphonic Chord Synth
                float drumSample = Drums.GetNextSample();
                float chordSample = Chords.GetNextSample();

                // 5. Interleave stereo output
                float leftOut = (leftBass + drumSample + chordSample) * MasterVolume;
                float rightOut = (rightBass + drumSample + chordSample) * MasterVolume;

                // Soft limiter clamp for master safety
                buffer[offset + (i * 2)] = Math.Clamp(leftOut, -1.0f, 1.0f);
                buffer[offset + (i * 2) + 1] = Math.Clamp(rightOut, -1.0f, 1.0f);
            }

            return count;
        }
    }
}
