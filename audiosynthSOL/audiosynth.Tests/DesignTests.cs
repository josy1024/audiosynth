using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>The design makeover (D114 – D117, #181): readable text, named colours, five text sizes, one Play look.</summary>
public sealed class DesignTests
{
    private static string Ui([CallerFilePath] string here = "") =>
        Path.Combine(Path.GetDirectoryName(here)!, "..", "audiosynth", "UI");

    public static TheoryData<string> SourceColours() => new()
    {
        nameof(UiColors.Bass), nameof(UiColors.Acid), nameof(UiColors.Drums), nameof(UiColors.Keys), nameof(UiColors.High),
        nameof(UiColors.Mic), nameof(UiColors.Global), nameof(UiColors.Playing), nameof(UiColors.BassStep), nameof(UiColors.BassStepBeat),
        nameof(UiColors.HighBeat), nameof(UiColors.ButtonOff), nameof(UiColors.Go), nameof(UiColors.Stop),
    };

    [Theory]
    [MemberData(nameof(SourceColours))]
    public void Text_on_every_colour_is_readable(string name)
    {
        var back = (Color)(typeof(UiColors).GetProperty(name)?.GetValue(null) ?? typeof(UiColors).GetField(name)!.GetValue(null))!;
        Assert.True(UiColors.Contrast(UiColors.TextOn(back), back) >= UiColors.Readable, $"{name}: {UiColors.Contrast(UiColors.TextOn(back), back):0.0}");
    }

    [Fact]
    public void Big_steps_are_readable_on_every_track()
    {
        foreach (var track in SimplePanel.Tracks)
        {
            var (back, fore, _) = SimplePanel.StepLook(active: true, playhead: false, track, 0);
            Assert.True(UiColors.Contrast(fore, back) >= UiColors.Readable, $"{track}: {UiColors.Contrast(fore, back):0.0}");
        }
    }

    [Fact]
    public void Muted_knob_text_is_readable_on_the_window() =>
        Assert.True(UiColors.Contrast(UiColors.TextQuiet, UiColors.Window) >= UiColors.Readable);

    [Fact]
    public void Contrast_is_the_WCAG_formula()
    {
        Assert.Equal(21, UiColors.Contrast(Color.White, Color.Black), 2);
        Assert.Equal(1, UiColors.Contrast(Color.Red, Color.Red), 2);
    }

    [Fact]
    public void Window_code_uses_the_five_text_sizes()
    {
        var other = Directory.GetFiles(Ui(), "KeyPlayerForm*.cs")
            .Where(f => !f.EndsWith("StyleImages.cs", StringComparison.Ordinal)) // letters inside the drawn pictures
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), "\"Segoe UI\", *([\\d.]+)[Ff]").Select(m => (File: Path.GetFileName(f), Size: m.Groups[1].Value)))
            .ToList();
        Assert.True(other.Count == 0, string.Join(", ", other));
    }

    [Fact]
    public void Play_says_what_a_click_does()
    {
        Assert.Equal((UiText.Play, UiColors.Go), PlayButton.Look(running: false));
        Assert.Equal((UiText.Stop, UiColors.Stop), PlayButton.Look(running: true));
    }

    [Fact]
    public void Theme_keeps_a_lit_button_readable_and_names_signs() => OnUiThread(() =>
    {
        using var form = new Form();
        var button = new Button { Text = "▶", FlatStyle = FlatStyle.Flat, ForeColor = UiColors.Text, BackColor = UiColors.ButtonOff };
        var word = new Button { Text = "Save" };
        var list = new PickBox();
        form.Controls.AddRange(new Control[] { button, word, list });
        UiTheme.Apply(form);
        UiTheme.NameControls(form, _ => "Next style (↶ undoes it)", c => c == list ? "CHAIN" : null);

        button.BackColor = UiColors.Acid;
        Assert.Equal(UiColors.TextDark, button.ForeColor);
        button.BackColor = UiColors.ButtonOff;
        Assert.Equal(UiColors.Text, button.ForeColor);
        Assert.Equal("Next style", button.AccessibleName);
        Assert.True(string.IsNullOrEmpty(word.AccessibleName)); // the text says it
        Assert.Equal("CHAIN", list.AccessibleName);
    });

    [Fact]
    public void Theme_leaves_no_light_panel_behind_white_text() => OnUiThread(() =>
    {
        // the HIGH knobs sat white on white: their panel had copied the light grey of its box
        using var form = new Form();
        var panel = new Panel { BackColor = SystemColors.Control };
        var dark = new Panel { BackColor = Color.FromArgb(24, 38, 32) };
        form.Controls.AddRange(new Control[] { panel, dark });
        UiTheme.Apply(form);
        Assert.True(UiColors.Contrast(UiColors.Text, panel.BackColor) >= UiColors.Readable);
        Assert.Equal(Color.FromArgb(24, 38, 32).ToArgb(), dark.BackColor.ToArgb());
    });

    [Fact]
    public void Click_and_right_click_open_the_list_exactly_once() => OnUiThread(() =>
    {
        // D118: a Label raises Click for both mouse buttons, a Button only for the left one
        foreach (Control control in new Control[] { new Button(), new Label() })
        {
            int opened = 0;
            PickMenu.OpensOnClick(control, c => { Assert.Same(control, c); opened++; });
            void Raise(string method, object args) => typeof(Control)
                .GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(control, new[] { args });
            foreach (var mouse in new[] { MouseButtons.Left, MouseButtons.Right })
            {
                opened = 0;
                var args = new MouseEventArgs(mouse, 1, 1, 1, 0);
                if (control is Label || mouse == MouseButtons.Left) Raise("OnClick", args);
                Raise("OnMouseUp", args);
                Assert.True(opened == 1, $"{control.GetType().Name} {mouse}: {opened}");
            }
            control.Dispose();
        }
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Top_bar_buttons_do_not_overlap(bool simple)
    {
        int settingsEnd = TopBar.Settings(simple) + TopBar.SettingsWidth;
        Assert.True(settingsEnd + TopBar.Gap <= TopBar.StylePrev);
        Assert.True(simple || TopBar.Settings(simple) >= TopBar.Palette + 48);
        Assert.True(TopBar.StyleNext + TopBar.ArrowWidth + TopBar.Gap <= 1210 - 220); // the view button
    }

    [Fact]
    public void Closed_list_is_24_pixels_high() => OnUiThread(() =>
    {
        // WCAG 2.2 asks for 24 px; the lists were 22 (#183)
        using var form = new Form();
        var list = new PickBox { Font = new Font("Segoe UI", UiFonts.Small), Size = new Size(105, 21) };
        form.Controls.Add(list);
        _ = form.Handle;
        Assert.InRange(list.Height, 24, 26);
    });

    [Fact]
    public void Knob_tells_a_screen_reader_its_title_and_value() => OnUiThread(() =>
    {
        using var knob = new KnobControl { Title = "ROOM", Maximum = 100, Value = 30, ValueFormat = "{0:F0}%", CanBypass = true };
        Assert.Equal("ROOM", knob.AccessibilityObject.Name);
        Assert.Equal("30%", knob.AccessibilityObject.Value);
        knob.IsBypassed = true;
        Assert.Equal(UiText.PaletteOff, knob.AccessibilityObject.Value);
    });

    private static void OnUiThread(Action test)
    {
        Exception? error = null;
        var thread = new Thread(() => { try { test(); } catch (Exception e) { error = e; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new Xunit.Sdk.XunitException(error.ToString());
    }
}
