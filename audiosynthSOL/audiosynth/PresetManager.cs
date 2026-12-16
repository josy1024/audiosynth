using System;
using System.IO;
using System.Text.Json;

namespace audiosynth
{
    public class GrooveboxPreset
    {
        public string Name { get; set; } = "Custom Preset";

        // Oscillator & Sub
        public int Waveform { get; set; } = (int)WaveType.Saw;
        public bool UseAntiAliasing { get; set; } = true;
        public float Sub1Mix { get; set; } = 0f;
        public bool Sub1Bypassed { get; set; } = false;
        public float Sub1Pitch { get; set; } = -12f;
        public int Sub1Wave { get; set; } = 0;
        public float Sub2Mix { get; set; } = 0f;
        public bool Sub2Bypassed { get; set; } = false;
        public float Sub2Pitch { get; set; } = -24f;
        public int Sub2Wave { get; set; } = 0;

        // Filter & Envelopes
        public float Cutoff { get; set; } = 1200f;
        public bool CutoffBypassed { get; set; } = false;
        public float Resonance { get; set; } = 1.0f;
        public bool ResonanceBypassed { get; set; } = false;
        public float EnvDepth { get; set; } = 0f;
        public bool EnvModBypassed { get; set; } = false;
        public float FilterAttack { get; set; } = 0.002f;
        public float FilterDecay { get; set; } = 0.22f;
        public float FilterSustain { get; set; } = 15f;
        public bool Filter24dB { get; set; } = true;

        public float AmpAttack { get; set; } = 0.002f;
        public float AmpDecay { get; set; } = 0.35f;
        public float AmpSustain { get; set; } = 45f;
        public float AmpRelease { get; set; } = 0.12f;

        // Sequencer & Arrangement
        public int Bpm { get; set; } = 125;
        public int PatternChoice { get; set; } = 0;
        public int TranspositionSemitones { get; set; } = 0;
        public int Arrangement { get; set; } = 0;
        public bool[]? PatternAActive { get; set; }
        public int[]? PatternANotes { get; set; }
        public bool[]? PatternBActive { get; set; }
        public int[]? PatternBNotes { get; set; }

        // Drums
        public bool DrumsEnabled { get; set; } = false;
        public int DrumPattern { get; set; } = 0;
        public float DrumMasterVol { get; set; } = 80f;
        public float KickVol { get; set; } = 100f;
        public float SnareVol { get; set; } = 80f;
        public float HatVol { get; set; } = 65f;
        public float ClapVol { get; set; } = 85f;
        public bool[]? DrumGridFlat { get; set; }

        // FX & Chords
        public bool ChorusEnabled { get; set; } = false;
        public float ChorusWet { get; set; } = 50f;
        public bool ChordsEnabled { get; set; } = false;
        public int ChordProgression { get; set; } = 0;
        public int ChordVolume { get; set; } = 45;
        public float MasterVol { get; set; } = 100f;
    }

    public static class PresetManager
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        public static void SaveToFile(string filePath, GrooveboxPreset preset)
        {
            string json = JsonSerializer.Serialize(preset, JsonOptions);
            File.WriteAllText(filePath, json);
        }

        public static GrooveboxPreset? LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath)) return null;
            string json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<GrooveboxPreset>(json, JsonOptions);
        }

        public static GrooveboxPreset GetFactoryPreset(int index)
        {
            return index switch
            {
                // 1: Classic 303 Acid
                1 => new GrooveboxPreset
                {
                    Name = "Classic 303 Acid",
                    Waveform = (int)WaveType.Saw,
                    UseAntiAliasing = true,
                    Cutoff = 420f,
                    Resonance = 7.5f,
                    EnvDepth = 4.2f,
                    FilterAttack = 0.002f,
                    FilterDecay = 0.24f,
                    FilterSustain = 5f,
                    Filter24dB = true,
                    AmpAttack = 0.002f,
                    AmpDecay = 0.30f,
                    AmpSustain = 25f,
                    AmpRelease = 0.09f,
                    Sub1Mix = 25f,
                    Sub1Pitch = -12f,
                    Sub1Wave = 1, // Square
                    Bpm = 132,
                    DrumsEnabled = true,
                    DrumPattern = (int)DrumPatternType.House,
                    ChorusEnabled = false,
                    ChordsEnabled = false
                },

                // 2: Deep Dub Chords
                2 => new GrooveboxPreset
                {
                    Name = "Deep Dub Chords",
                    Waveform = (int)WaveType.Saw,
                    UseAntiAliasing = true,
                    Cutoff = 320f,
                    Resonance = 3.2f,
                    EnvDepth = 2.6f,
                    FilterAttack = 0.015f,
                    FilterDecay = 0.42f,
                    FilterSustain = 20f,
                    Filter24dB = false,
                    AmpAttack = 0.010f,
                    AmpDecay = 0.45f,
                    AmpSustain = 40f,
                    AmpRelease = 0.28f,
                    Sub1Mix = 40f,
                    Sub1Pitch = -12f,
                    Sub1Wave = 2, // Sine
                    Bpm = 118,
                    DrumsEnabled = true,
                    DrumPattern = (int)DrumPatternType.HalfTime,
                    ChorusEnabled = true,
                    ChorusWet = 55f,
                    ChordsEnabled = true,
                    ChordProgression = (int)ChordProgressionType.Deep7th,
                    ChordVolume = 55,
                    Arrangement = (int)ArrangementMode.ChainAB
                },

                // 3: PO-32 Electro Jam
                3 => new GrooveboxPreset
                {
                    Name = "PO-32 Electro Jam",
                    Waveform = (int)WaveType.Pulse,
                    UseAntiAliasing = true,
                    Cutoff = 680f,
                    Resonance = 5.0f,
                    EnvDepth = 3.5f,
                    FilterAttack = 0.002f,
                    FilterDecay = 0.16f,
                    FilterSustain = 10f,
                    Filter24dB = true,
                    AmpAttack = 0.002f,
                    AmpDecay = 0.22f,
                    AmpSustain = 15f,
                    AmpRelease = 0.08f,
                    Sub1Mix = 35f,
                    Sub1Pitch = -12f,
                    Sub2Mix = 20f,
                    Sub2Pitch = -24f,
                    Bpm = 128,
                    DrumsEnabled = true,
                    DrumPattern = (int)DrumPatternType.AcidElectro,
                    ChorusEnabled = true,
                    ChorusWet = 35f,
                    ChordsEnabled = true,
                    ChordProgression = (int)ChordProgressionType.AcidFifths,
                    ChordVolume = 35,
                    Arrangement = (int)ArrangementMode.TwelveBarBlues
                },

                // 0: Clean Raw Saw (Default)
                _ => new GrooveboxPreset
                {
                    Name = "Clean Raw Saw"
                }
            };
        }
    }
}
