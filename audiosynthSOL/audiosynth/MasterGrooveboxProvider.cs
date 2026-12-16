using System;
using System.Collections.Concurrent;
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

        public float MasterVolume { get; set; } = 1.0f;

        /// <summary>-6 dB on the summed bass + drums + chords before the limiter.</summary>
        public const float BusHeadroom = 0.5f;
        public int ActiveStepIndex => Sequencer.IsRunning ? Sequencer.CurrentStepIndex : drumFreeRunStep;

        private readonly ConcurrentQueue<NoteCommand> noteCommands = new ConcurrentQueue<NoteCommand>();
        private readonly float[] monoVoiceBuffer = new float[1];
        private readonly int sampleRate;
        private long drumFreeRunCounter = 0;
        private volatile int drumFreeRunStep = -1; // read by the UI timer via ActiveStepIndex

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

        /// <summary>Queue a note event; thread-safe. Applied at the start of the next audio block.</summary>
        public void Enqueue(NoteCommand command) => noteCommands.Enqueue(command);

        private void ApplyQueuedNoteCommands()
        {
            while (noteCommands.TryDequeue(out var command))
            {
                switch (command.Action)
                {
                    case NoteAction.NoteOn:
                        BassVoice.Waveform = command.WaveType;
                        BassVoice.NoteOn(command.Frequency);
                        break;
                    case NoteAction.NoteOff:
                        BassVoice.NoteOff();
                        break;
                    case NoteAction.UpdateNote:
                        BassVoice.Frequency = command.Frequency;
                        BassVoice.Waveform = command.WaveType;
                        break;
                }
            }
        }

        /// <summary>One output sample from the summed layers: -6 dB headroom, master volume, tanh soft limiter.</summary>
        public static float MixBus(float sum, float masterVolume)
        {
            float limited = MathF.Tanh(sum * BusHeadroom * masterVolume);
            return Math.Clamp(limited, -1.0f, 1.0f);
        }

        public int Read(float[] buffer, int offset, int count)
        {
            ApplyQueuedNoteCommands();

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
                    }
                    else
                    {
                        drumFreeRunCounter++;
                        if (drumFreeRunCounter >= stepSamples)
                        {
                            drumFreeRunCounter = 0;
                            drumFreeRunStep = (drumFreeRunStep + 1) % 16;
                            Drums.TriggerStep(drumFreeRunStep);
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

                // 5. Mix bus: headroom -> master -> soft limiter (tanh); the clamp is only a safety net
                buffer[offset + (i * 2)] = MixBus(leftBass + drumSample + chordSample, MasterVolume);
                buffer[offset + (i * 2) + 1] = MixBus(rightBass + drumSample + chordSample, MasterVolume);
            }

            return count;
        }
    }
}
