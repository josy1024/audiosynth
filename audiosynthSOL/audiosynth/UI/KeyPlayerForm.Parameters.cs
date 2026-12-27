using System;
using System.Collections.Concurrent;
using System.Reflection;

namespace audiosynth
{
    /// <summary>#94: the window reads and writes the registered settings by address. Save and load
    /// walk the registry (<see cref="ParameterKnobs"/>), so a new setting needs no line here unless
    /// it has no knob of its own.</summary>
    public partial class KeyPlayerForm
    {
        private static readonly ConcurrentDictionary<string, FieldInfo> KnobFieldInfos = new(StringComparer.Ordinal);

        private KnobControl KnobFor(string address) => KnobNamed(ParameterKnobs.KnobFields[address]);

        private KnobControl KnobNamed(string name)
        {
            var field = KnobFieldInfos.GetOrAdd(name, n =>
                typeof(KeyPlayerForm).GetField(n, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException($"no knob field {n}"));
            return (KnobControl)field.GetValue(this)!;
        }

        /// <summary>The current value of a registered setting, as the save file stores it.</summary>
        private double ReadParameterFromUi(string address) =>
            ParameterKnobs.KnobFields.ContainsKey(address) ? KnobFor(address).Value : ReadSpecialParameter(address);

        /// <summary>True when the setting's knob is right-clicked off (bypassed); settings without a knob never are.</summary>
        private bool IsParameterBypassed(string address) =>
            ParameterKnobs.KnobFields.ContainsKey(address) && KnobFor(address).IsBypassed;

        /// <summary>Show a loaded value. Knobs only get their Value here: bypass flags and the
        /// Apply… calls that hand values to the engine stay in <see cref="ApplyPreset"/>, in their order.</summary>
        private void WriteParameterToUi(string address, double value)
        {
            if (ParameterKnobs.KnobFields.ContainsKey(address)) KnobFor(address).Value = (float)value;
            else WriteSpecialParameter(address, value);
        }

        private double ReadSpecialParameter(string address) => address switch
        {
            Core.DefaultParameters.BassWaveform => (int)(WaveType)(comboBoxWaveType.SelectedItem ?? WaveType.Saw),
            Core.DefaultParameters.ChordsProgression => (int)synthEngine.Chords.Progression,
            Core.DefaultParameters.ChordsSound => (int)synthEngine.Chords.Sound,
            Core.DefaultParameters.ChordsRhythm => (int)synthEngine.Chords.Rhythm,
            Core.DefaultParameters.SwingGrid => synthEngine.Sequencer.SwingEighths ? 1 : 0,
            Core.DefaultParameters.BassMetalRatio => synthEngine.BassVoice.MetalRatio,
            Core.DefaultParameters.BassWobbleRate => synthEngine.BassVoice.WobbleRate,
            Core.DefaultParameters.DelayTime => synthEngine.EchoSixteenths,
            Core.DefaultParameters.NoiseType => (int)noiseType,
            Core.DefaultParameters.NoiseFilterHz => noiseFilterHz,
            Core.DefaultParameters.NoiseMovement => noiseMovement,
            Core.DefaultParameters.NoiseVolumeDb => noiseVolumeDb,
            _ => throw new InvalidOperationException($"{address}: add it to ParameterKnobs and KeyPlayerForm.ReadSpecialParameter"),
        };

        private void WriteSpecialParameter(string address, double value)
        {
            switch (address)
            {
                case Core.DefaultParameters.BassWaveform: comboBoxWaveType.SelectedItem = (WaveType)(int)Math.Round(value); break;
                case Core.DefaultParameters.ChordsProgression: cboChordProg.SelectedIndex = Math.Clamp((int)Math.Round(value), 0, 3); break;
                case Core.DefaultParameters.ChordsSound: SetChordSound((ChordSound)(int)Math.Round(value)); break;
                case Core.DefaultParameters.ChordsRhythm: SetChordRhythm((ChordRhythm)(int)Math.Round(value)); break;
                case Core.DefaultParameters.SwingGrid: SetSwingEighths(value >= 0.5); break;
                case Core.DefaultParameters.BassMetalRatio: synthEngine.BassVoice.MetalRatio = value; break;
                case Core.DefaultParameters.BassWobbleRate: SetWobbleRate((int)Math.Round(value)); break;
                case Core.DefaultParameters.DelayTime: synthEngine.EchoSixteenths = value; break;
                case Core.DefaultParameters.NoiseType: noiseType = (Core.NoiseType)Math.Clamp((int)Math.Round(value), 0, 3); break;
                case Core.DefaultParameters.NoiseFilterHz: noiseFilterHz = value; break;
                case Core.DefaultParameters.NoiseMovement: noiseMovement = value; break;
                case Core.DefaultParameters.NoiseVolumeDb: noiseVolumeDb = value; break;
                default: throw new InvalidOperationException($"{address}: add it to ParameterKnobs and KeyPlayerForm.WriteSpecialParameter");
            }
        }
    }
}
