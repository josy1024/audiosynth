using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using NAudio.Wave;

namespace audiosynth
{
    /// <summary>
    /// Master stereo audio provider for the Groovebox:
    /// Coordinates the StepSequencer, MonoBassVoice, DrumMachine, StereoChorus, chords, the BASS note loop
    /// and the mic loops into a synchronized stereo output stream.
    /// </summary>
    public class MasterGrooveboxProvider : ISampleProvider
    {
        public WaveFormat WaveFormat { get; }

        public MonoBassVoice BassVoice { get; }
        public StepSequencer Sequencer { get; }
        public DrumMachine Drums { get; }
        public StereoChorus Chorus { get; }
        public Core.Reverb ReverbL { get; }
        public Core.Reverb ReverbR { get; }
        public double ReverbAmount { set { ReverbL.Amount=value; ReverbR.Amount=value; } }
        /// <summary>ROOM details (D37) on both channels; the drum room send keeps its own small room.</summary>
        public void SetRoomDetails(double size, double decay, double predelayMs)
        {
            ReverbL.Size = ReverbR.Size = size;
            ReverbL.Decay = ReverbR.Decay = decay;
            ReverbL.PredelayMs = ReverbR.PredelayMs = predelayMs;
        }
        /// <summary>ECHO (D35): tempo-synced echo on bass, HIGH and chords; drums and mic stay dry.</summary>
        public Core.Echo Echo { get; }
        // Natural drums room send (D28): the same Schroeder room as ROOM, fed
        // wet-only from the stereo drums, amount follows the Natural knob.
        private readonly Core.Reverb drumRoomL;
        private readonly Core.Reverb drumRoomR;
        public PolyChordSynth Chords { get; }
        /// <summary>HIGH Vox voice and its 16-step line (D25), played by the sequencer clock.</summary>
        public VoxVoice High { get; }
        /// <summary>Noise lane (Phase 2.2, D29): rain/wind/air/metal bed, amount 0 = exact silence.</summary>
        public Core.NoiseLane Noise { get; }

        /// <summary>Note loop on the BASS lane (v0.3.1).</summary>
        public NoteLoopRecorder BassLoop { get; }
        /// <summary>HIGH loop (D39): live notes on the HIGH track into the HIGH line.</summary>
        public HighLoopRecorder HighLoop { get; }
        private volatile bool liveToHigh;
        private readonly List<(int id, double freq)> liveHighNotes = new();
        /// <summary>HIGH track selected (D19): live keys play the Vox voice and feed the HIGH loop.</summary>
        public bool LiveToHigh
        {
            get => liveToHigh;
            set => liveToHigh = value;
        }

        /// <summary>Mic loop A and B, one per pattern (v0.3.2).</summary>
        public MicLoop MicLoopA { get; private set; }
        public MicLoop MicLoopB { get; private set; }

        /// <summary>Microphone samples at the engine rate, written by <see cref="MicInput"/>.</summary>
        public FloatRingBuffer MicRing { get; }

        public float MasterVolume { get; set; } = 1.0f;

        private volatile bool masterMuted;
        /// <summary>MASTER right-click mute (josy 2026-12-19): everything silent, mic monitor
        /// included, while the sequencer keeps running. Runtime only, never saved; the knob
        /// value (and the kids ceiling on it) is untouched, unmute restores it exactly.</summary>
        public bool MasterMuted { get => masterMuted; set => masterMuted = value; }

        /// <summary>Effective master gain: muted = 0, else the volume as set (kids ceiling included).</summary>
        public static float EffectiveMasterVolume(float masterVolume, bool muted) => muted ? 0f : masterVolume;

        private float muteGain = 1f; // ramps 0..1 over ~5 ms so mute/unmute does not click

        /// <summary>MIC GAIN as a factor (1 = 0 dB).</summary>
        public float MicGain { get; set; } = 1.0f;
        /// <summary>MIC VOL: mic loop playback level, 0…1.</summary>
        public float MicLoopVolume { get; set; } = 1.0f;
        /// <summary>MONITOR: hear the microphone on the headset (josy 2026-12-19). The mic goes only
        /// into <see cref="MonitorRing"/> (the separate headset output), never into the main mix,
        /// so speakers cannot feed back. Without a monitor output nothing is heard.</summary>
        public bool MicMonitor { get; set; }

        private volatile FloatRingBuffer? monitorRing;
        /// <summary>Mono mic samples for the headset monitor output; null = no monitor output.</summary>
        public FloatRingBuffer? MonitorRing { get => monitorRing; set => monitorRing = value; }
        private float[] monitorBlock = new float[1024];
        /// <summary>FOLLOW SLOT: a mic loop only plays while its pattern plays.</summary>
        public bool MicFollowSlot { get; set; } = true;

        private volatile float micPeak;
        /// <summary>Input peak after MIC GAIN (0…1+), falls slowly. Read by the UI meter.</summary>
        public float MicPeak => micPeak;

        /// <summary>-6 dB on the summed bass + drums + chords before the limiter.</summary>
        public const float BusHeadroom = 0.5f;
        /// <summary>Undoes <see cref="BusHeadroom"/> for the mic signal.</summary>
        public const float MicBusBoost = 1f / BusHeadroom;
        public int ActiveStepIndex => Sequencer.IsRunning ? Sequencer.CurrentStepIndex : drumFreeRunStep;

        /// <summary>Samples since the provider was created (audio thread).</summary>
        public long SampleClock => sampleClock;

        private readonly ConcurrentQueue<NoteCommand> noteCommands = new ConcurrentQueue<NoteCommand>();
        private readonly ConcurrentQueue<LoopCommand> loopCommands = new ConcurrentQueue<LoopCommand>();
        private readonly List<(int id, double freq)> liveNotes = new();
        private readonly float[] monoVoiceBuffer = new float[1];
        private float[] micBlock = new float[4096];
        private readonly int sampleRate;
        private long sampleClock;
        private long drumFreeRunCounter = 0;
        private long drumFreeRunLength = 0;
        private volatile int drumFreeRunStep = -1; // read by the UI timer via ActiveStepIndex
        private bool wasRunning;

        public MasterGrooveboxProvider(int sampleRate = 44100)
        {
            this.sampleRate = sampleRate;
            // Stereo output (2 channels)
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 2);

            BassVoice = new MonoBassVoice(sampleRate);
            Sequencer = new StepSequencer(BassVoice, sampleRate);
            Drums = new DrumMachine(sampleRate) { IsEnabled = false };
            Chorus = new StereoChorus(sampleRate) { IsEnabled = false };
            ReverbL = new Core.Reverb(sampleRate, channel: 0); ReverbR = new Core.Reverb(sampleRate, channel: 1); // stereo room
            Echo = new Core.Echo(sampleRate, StepSequencer.MinBpm);
            drumRoomL = new Core.Reverb(sampleRate, channel: 0); drumRoomR = new Core.Reverb(sampleRate, channel: 1);
            Chords = new PolyChordSynth(sampleRate) { IsEnabled = false };
            High = new VoxVoice(sampleRate);
            Noise = new Core.NoiseLane(sampleRate);
            BassLoop = new NoteLoopRecorder(Sequencer);
            HighLoop = new HighLoopRecorder(Sequencer, High);

            // 4 bars at the slowest tempo (60 BPM = 16 s)
            int maxMicSamples = (int)(MicLoop.MaxBars * 16 * (60.0 / (StepSequencer.MinBpm * 4.0)) * sampleRate) + 16;
            MicLoopA = new MicLoop(maxMicSamples, () => Sequencer.StepSampleLength);
            MicLoopB = new MicLoop(maxMicSamples, () => Sequencer.StepSampleLength);
            MicRing = new FloatRingBuffer(sampleRate); // 1 s

            // Connect sequencer step trigger to drum machine
            Sequencer.StepTriggered += stepIndex =>
            {
                Drums.TriggerStep(stepIndex);
                High.TriggerStep(stepIndex, Sequencer.BaseRootFrequency, Sequencer.TranspositionSemitones, Sequencer.StepSampleLength);
            };

            // Trigger polyphonic chord at the start of every 16-step bar; loops start on bar lines
            Sequencer.BarStarted += barIndex =>
            {
                Chords.TriggerProgressionChord(Sequencer.BaseRootFrequency, Sequencer.TranspositionSemitones, barIndex);
                BassLoop.OnBarStarted();
                HighLoop.OnBarStarted();
                MicLoopA.OnBarStarted();
                MicLoopB.OnBarStarted();
            };
        }

        /// <summary>Keep the recorded mic audio when the engine is rebuilt ("Reset Audio", new audio settings).</summary>
        public void AdoptMicLoops(MasterGrooveboxProvider previous)
        {
            if (previous.sampleRate != sampleRate) return; // other rate: the loops would play at the wrong speed
            MicLoopA = previous.MicLoopA;
            MicLoopB = previous.MicLoopB;
            MicLoopA.BindTempo(() => Sequencer.StepSampleLength);
            MicLoopB.BindTempo(() => Sequencer.StepSampleLength);
        }

        /// <summary>Queue a note event; thread-safe. Applied at the start of the next audio block.</summary>
        public void Enqueue(NoteCommand command) => noteCommands.Enqueue(command);

        /// <summary>Queue a loop switch event; thread-safe. Applied at the start of the next audio block.</summary>
        public void Enqueue(LoopCommand command) => loopCommands.Enqueue(command);

        /// <summary>The mic loop of the pattern that plays now (recording and clear/undo go there).</summary>
        public MicLoop CurrentMicLoop => Sequencer.CurrentPatternChoice == SequencerPatternChoice.PatternA ? MicLoopA : MicLoopB;

        private void ApplyQueuedCommands()
        {
            while (loopCommands.TryDequeue(out var command))
            {
                LoopStateMachine loop = command.Target switch
                {
                    LoopTarget.MicLoop => CurrentMicLoop,
                    LoopTarget.HighLoop => HighLoop,
                    _ => BassLoop,
                };
                if (loop is MicLoop mic && command.Kind == LoopCommandKind.Toggle && mic.State == LoopState.Empty)
                    mic.RequestedBars = command.MicBars;
                switch (command.Kind)
                {
                    case LoopCommandKind.Toggle: loop.Toggle(); break;
                    case LoopCommandKind.Clear: loop.Clear(); break;
                    case LoopCommandKind.Undo: loop.Undo(); break;
                }
            }

            while (noteCommands.TryDequeue(out var command))
            {
                int id = (int)command.Source;
                // HIGH track (D19): keys play the Vox voice; a key that started on HIGH also ends there.
                if ((command.Action == NoteAction.NoteOn && liveToHigh)
                    || (command.Action == NoteAction.NoteOff && liveHighNotes.Exists(n => n.id == id)))
                {
                    HandleHighNote(command, id);
                    continue;
                }
                switch (command.Action)
                {
                    case NoteAction.NoteOn:
                    {
                        BassVoice.Waveform = command.WaveType;
                        liveNotes.RemoveAll(n => n.id == id);
                        bool legato = liveNotes.Count > 0 && BassVoice.IsActive;
                        liveNotes.Add((id, command.Frequency));
                        // Overlapping keys glide like a sequencer slide (acid core D9)
                        BassVoice.MarkSource(live: true);
                        if (legato) BassVoice.GlideTo(command.Frequency);
                        else BassVoice.NoteOn(command.Frequency);
                        BassLoop.NoteOn(id, command.Frequency, sampleClock);
                        break;
                    }
                    case NoteAction.NoteOff:
                    {
                        int index = liveNotes.FindIndex(n => n.id == id);
                        if (index >= 0)
                        {
                            bool wasSounding = index == liveNotes.Count - 1;
                            liveNotes.RemoveAt(index);
                            if (liveNotes.Count == 0) BassVoice.NoteOff();
                            else if (wasSounding) BassVoice.GlideTo(liveNotes[^1].freq); // back to the key still held
                        }
                        else if (liveNotes.Count == 0)
                        {
                            BassVoice.NoteOff();
                        }
                        BassLoop.NoteOff(id, sampleClock, (long)(command.ReleaseDelayMs * 0.001 * sampleRate));
                        break;
                    }
                    case NoteAction.UpdateNote:
                        BassVoice.Frequency = command.Frequency;
                        BassVoice.Waveform = command.WaveType;
                        break;
                }
            }

            // Live priority (loop pedal D13): while a key is down the sequencer leaves the bass voice alone
            Sequencer.LiveNoteHeld = liveNotes.Count > 0;
        }

        private void HandleHighNote(NoteCommand command, int id)
        {
            if (command.Action == NoteAction.NoteOn)
            {
                liveHighNotes.RemoveAll(n => n.id == id);
                liveHighNotes.Add((id, command.Frequency));
                High.LiveNoteOn(command.Frequency);
                HighLoop.NoteOn(id, command.Frequency, sampleClock);
                return;
            }
            int index = liveHighNotes.FindIndex(n => n.id == id);
            if (index >= 0)
            {
                bool wasSounding = index == liveHighNotes.Count - 1;
                liveHighNotes.RemoveAt(index);
                if (liveHighNotes.Count == 0) High.LiveNoteOff();
                else if (wasSounding) High.LiveNoteOn(liveHighNotes[^1].freq); // back to the key still held
            }
            HighLoop.NoteOff(id, sampleClock, (long)(command.ReleaseDelayMs * 0.001 * sampleRate));
        }

        /// <summary>One output sample from the summed layers: -6 dB headroom, master volume, tanh soft limiter.</summary>
        public static float MixBus(float sum, float masterVolume)
        {
            float limited = MathF.Tanh(sum * BusHeadroom * masterVolume);
            return Math.Clamp(limited, -1.0f, 1.0f);
        }

        /// <summary>Take this block's mic samples from the ring (zeros if the mic is late or off).</summary>
        private void PullMicBlock(int frames)
        {
            if (micBlock.Length < frames) micBlock = new float[frames];
            var span = micBlock.AsSpan(0, frames);
            int got = MicRing.Read(span);
            span.Slice(got).Clear();
            // If the capture ran ahead (e.g. after a stall), drop the backlog so the delay stays short
            MicRing.DropOldest(sampleRate / 10);

            float gain = MicGain;
            float peak = micPeak * 0.85f;
            for (int i = 0; i < frames; i++)
            {
                float s = span[i] * gain;
                span[i] = s;
                float a = Math.Abs(s);
                if (a > peak) peak = a;
            }
            micPeak = peak;
        }

        public int Read(float[] buffer, int offset, int count)
        {
            ApplyQueuedCommands();

            int frames = count / 2; // 2 channels (interleaved Left/Right)
            PullMicBlock(frames);
            // Drum room send follows Natural (max 45 on the room scale); at 0 the
            // send returns exactly 0, so the legacy mix is unchanged.
            drumRoomL.Amount = Drums.NaturalAmount * 0.45;
            drumRoomR.Amount = Drums.NaturalAmount * 0.45;
            Echo.Bpm = Sequencer.BPM;
            var monitor = MicMonitor ? monitorRing : null;
            if (monitor != null && monitorBlock.Length < frames) monitorBlock = new float[frames];

            for (int i = 0; i < frames; i++)
            {
                sampleClock++;
                float mic = micBlock[i];

                // 1. Advance sequencer clock by 1 sample frame (or free-run drum clock if seq is stopped)
                bool running = Sequencer.IsRunning;
                if (running && !wasRunning)
                {
                    MicLoopA.Rewind();
                    MicLoopB.Rewind();
                }
                if (!running && wasRunning) High.ReleaseAll();
                wasRunning = running;

                if (running)
                {
                    Sequencer.AdvanceSample();
                    drumFreeRunCounter = 0;
                    drumFreeRunStep = -1;
                }
                else if (Drums.IsEnabled)
                {
                    AdvanceDrumFreeRun();
                }
                else
                {
                    drumFreeRunStep = -1;
                    drumFreeRunCounter = 0;
                }

                // 2. Drums first (stereo, D28), so the kick sidechain gain for
                // this very sample can duck the bass below. At Natural 0 the
                // drums are mono-identical and the gain is exactly 1.
                Drums.GetNextSampleStereo(out float drumL, out float drumR);
                float duck = (float)Drums.SidechainGain;

                // 3. Read 1 sample from MonoBassVoice, ducked by the kick (D28)
                BassVoice.Read(monoVoiceBuffer, 0, 1);
                float bassSample = monoVoiceBuffer[0] * duck;

                // 4. Process bass through Stereo Chorus; chords unchanged
                Chorus.Process(bassSample, out float leftBass, out float rightBass);
                float chordSample = Chords.GetNextSample();
                High.Process(out float leftHigh, out float rightHigh);
                // ECHO (D35) on the melodic parts; at 0 the sum passes untouched.
                float melodicL = leftBass + leftHigh + chordSample, melodicR = rightBass + rightHigh + chordSample;
                Echo.Process(ref melodicL, ref melodicR);
                // Noise bed (D29): gated by the transport (sequencer or free-running
                // drums), faded on Stop; into the ROOM reverb and master/mute below,
                // so kids ceiling and MASTER mute cover it like everything else.
                Noise.Process(out float noiseL, out float noiseR, running || Drums.IsEnabled);

                // Drum room send (D28): short room around the drums only,
                // independent of the ROOM knob on the whole mix.
                float drumRoomWetL = drumRoomL.ProcessWetOnly(drumL * 0.7f);
                float drumRoomWetR = drumRoomR.ProcessWetOnly(drumR * 0.7f);

                // 5. Mic loops (both run so their bar alignment holds; FOLLOW SLOT decides what you hear)
                float micSample = 0f;
                if (running)
                {
                    bool aIsCurrent = Sequencer.CurrentPatternChoice == SequencerPatternChoice.PatternA;
                    float a = MicLoopA.Process(aIsCurrent || MicLoopA.IsRecording ? mic : 0f);
                    float b = MicLoopB.Process(!aIsCurrent || MicLoopB.IsRecording ? mic : 0f);
                    bool follow = MicFollowSlot;
                    if (!follow || aIsCurrent) micSample += a;
                    if (!follow || !aIsCurrent) micSample += b;
                    micSample *= MicLoopVolume;
                }
                float muteTarget = masterMuted ? 0f : 1f;
                float muteStep = 1f / (0.005f * sampleRate);
                muteGain = muteGain < muteTarget ? Math.Min(muteTarget, muteGain + muteStep)
                    : Math.Max(muteTarget, muteGain - muteStep);
                if (monitor != null) monitorBlock[i] = MathF.Tanh(mic) * muteGain; // headset only, soft-limited, muted with MASTER
                // The bus headroom (0.5) is made for bass + drums + chords; the mic gets it back,
                // so a mic peak of 0 dBFS reaches full scale.
                micSample *= MicBusBoost;

                // 6. Mix bus: headroom -> master -> soft limiter (tanh); the clamp is only a safety net.
                // Mute sits at the master stage, so bass, HIGH, drums, chords, mic loops and
                // reverb tails all go silent; scope/spectrum tap this output and show the silence.
                float effectiveMaster = EffectiveMasterVolume(MasterVolume, muteGain <= 0f) * muteGain;
                buffer[offset + (i * 2)] = MixBus(ReverbL.Process(melodicL + drumL + drumRoomWetL + micSample + noiseL), effectiveMaster);
                buffer[offset + (i * 2) + 1] = MixBus(ReverbR.Process(melodicR + drumR + drumRoomWetR + micSample + noiseR), effectiveMaster);
            }

            monitor?.Write(monitorBlock.AsSpan(0, frames));
            return count;
        }

        /// <summary>Drums keep running (with swing) while the sequencer is stopped.</summary>
        private void AdvanceDrumFreeRun()
        {
            double bpm = Math.Max(40.0, Sequencer.BPM);
            long nominal = Math.Max(2, (long)((sampleRate * 60.0) / (bpm * 4.0)));
            if (drumFreeRunStep < 0)
            {
                drumFreeRunStep = 0;
                drumFreeRunCounter = 0;
                drumFreeRunLength = StepSequencer.SwungStepLength(0, nominal, Sequencer.Swing);
                Drums.TriggerStep(0);
                return;
            }

            drumFreeRunCounter++;
            if (drumFreeRunCounter >= drumFreeRunLength)
            {
                drumFreeRunCounter = 0;
                int next = (drumFreeRunStep + 1) % 16;
                drumFreeRunLength = StepSequencer.SwungStepLength(next, nominal, Sequencer.Swing);
                drumFreeRunStep = next;
                Drums.TriggerStep(next);
            }
        }
    }
}
