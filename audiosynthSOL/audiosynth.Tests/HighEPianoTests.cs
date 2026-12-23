using System;
using System.IO;
using System.Linq;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#141 / D91: the E-Piano as a playable sound of the HIGH track.</summary>
public sealed class HighEPianoTests
{
    private const int Rate = 44100;
    private static readonly VoxSettings Piano = VoxSettings.Default with { Tone = VoxTone.EPiano, Vibrato = 0 };

    private static VoxVoice Voice(VoxSettings? s = null) => new(Rate) { Settings = s ?? Piano };

    private static float[] Render(VoxVoice v, int samples)
    {
        var x = new float[samples];
        for (int i = 0; i < samples; i++) { v.Process(out var l, out var r); x[i] = (l + r) / 2; }
        return x;
    }

    private static double Rms(float[] x) => Math.Sqrt(x.Average(v => (double)v * v));

    /// <summary>Strength of one frequency (Goertzel).</summary>
    private static double Tone(float[] x, double hz)
    {
        double re = 0, im = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double a = 2 * Math.PI * hz * i / Rate;
            re += x[i] * Math.Cos(a);
            im += x[i] * Math.Sin(a);
        }
        return Math.Sqrt(re * re + im * im) / x.Length;
    }

    [Fact]
    public void Three_keys_give_a_chord_and_each_key_ends_only_its_own_note()
    {
        var v = Voice();
        v.LiveKeyOn(1, 220);
        v.LiveKeyOn(2, 277.18);
        v.LiveKeyOn(3, 329.63);
        var all = Render(v, Rate / 2);
        foreach (var hz in new[] { 220, 277.18, 329.63 }) Assert.True(Tone(all, hz) > 0.01, $"{hz} Hz is missing");

        v.LiveKeyOff(2);
        Render(v, Rate / 2);
        var rest = Render(v, Rate / 2);
        Assert.True(Tone(rest, 277.18) < 0.05 * Tone(rest, 220), "the key that went up still sounds");
        Assert.True(Tone(rest, 329.63) > 0.2 * Tone(rest, 220), "a held key went silent");
    }

    [Fact]
    public void Letting_go_of_everything_ends_in_silence()
    {
        var v = Voice();
        for (int k = 0; k < 40; k++) { v.LiveKeyOn(k, 200 + 10 * k); Render(v, 200); } // far more keys than notes
        for (int k = 0; k < 40; k++) v.LiveKeyOff(k);
        Render(v, Rate);
        Assert.Equal(0.0, Rms(Render(v, 2000)), 5);
    }

    [Fact]
    public void A_key_held_while_you_switch_to_vox_still_ends()
    {
        var v = Voice();
        v.LiveKeyOn(1, 220);
        Render(v, 2000);
        v.Settings = VoxSettings.Default;
        v.LiveKeyOff(1);
        Render(v, Rate);
        Assert.Equal(0.0, Rms(Render(v, 2000)), 5);
    }

    [Fact]
    public void It_is_about_as_loud_as_the_sung_voice()
    {
        double Db(VoxSettings s) { var v = Voice(s); v.LiveKeyOn(1, 440); return 20 * Math.Log10(Rms(Render(v, Rate / 2))); }
        double diff = Db(Piano) - Db(VoxSettings.Default);
        Assert.True(Math.Abs(diff) < 4, $"E-Piano {diff:0.0} dB against Vox");
    }

    [Fact]
    public void Fast_playing_never_clicks()
    {
        var v = Voice(Piano with { Vibrato = 1 });
        var x = Enumerable.Range(0, 60).SelectMany(k =>
        {
            v.LiveKeyOn(k % 5, 220 * Math.Pow(2, k % 7 / 12.0));
            var part = Render(v, 1500);
            if (k % 3 == 0) v.LiveKeyOff(k % 5);
            return part;
        }).ToArray();
        double jump = Enumerable.Range(1, x.Length - 1).Max(i => Math.Abs((double)x[i] - x[i - 1]));
        Assert.True(jump < 0.25 * x.Max(Math.Abs), $"jump {jump:0.000} at peak {x.Max(Math.Abs):0.000}");
    }

    [Fact]
    public void The_line_plays_it_and_keeps_going_under_a_held_key()
    {
        var v = Voice();
        var line = new HighStep[16];
        line[0] = new HighStep(true, 12, 0.5f, 0.8f);
        v.Line = line;
        v.LiveKeyOn(1, 330);
        v.TriggerStep(0, 110, 0, 20000);
        var x = Render(v, 9000);
        Assert.True(Tone(x, 220) > 0.01, "the line is missing");
        Assert.True(Tone(x, 330) > 0.01, "the held key is missing");
        Render(v, Rate / 2);
        var later = Render(v, 9000);
        Assert.True(Tone(later, 220) < 0.1 * Tone(later, 330), "the line note does not end with its gate");
    }

    [Theory]
    [InlineData(VoxTone.EPiano, 2)]
    [InlineData(VoxTone.Vox, 1)]
    public void The_groovebox_keys_play_chords_only_on_the_e_piano(VoxTone tone, int expectedNotes)
    {
        var box = new MasterGrooveboxProvider(Rate) { LiveToHigh = true };
        box.High.Settings = VoxSettings.Default with { Tone = tone, Vibrato = 0, AttackMs = 5 };
        box.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Source = System.Windows.Forms.Keys.A, Frequency = 330 });
        box.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Source = System.Windows.Forms.Keys.D, Frequency = 440 });
        var buffer = new float[Rate];
        box.Read(buffer, 0, buffer.Length);
        var mono = Enumerable.Range(0, buffer.Length / 2).Select(i => buffer[2 * i]).Skip(4000).ToArray();
        double strongest = Math.Max(Tone(mono, 330), Tone(mono, 440));
        Assert.Equal(expectedNotes, new[] { 330.0, 440.0 }.Count(hz => Tone(mono, hz) > 0.2 * strongest));
    }

    [Fact]
    public void It_is_saved_with_the_sound_even_without_a_line()
    {
        string path = Path.Combine(Path.GetTempPath(), $"high-epiano-{Guid.NewGuid():N}.json");
        try
        {
            PresetManager.SaveToFile(path, new GrooveboxPreset { HighVox = HighVoxMapping.ToPreset(null, Piano) });
            var (line, settings) = HighVoxMapping.FromPreset(PresetManager.LoadFromFile(path)!.HighVox);
            Assert.Null(line);
            Assert.Equal(Piano, settings);
        }
        finally { File.Delete(path); }
        Assert.Null(HighVoxMapping.ToPreset(null, VoxSettings.Default)); // Vox without a line: as before
    }

    [Fact]
    public void A_recipe_can_ask_for_it() => Assert.Equal(VoxTone.EPiano, HighVoxMapping.ParseTone("epiano"));
}
