using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>The look is one switch for the whole app, so these tests run alone.</summary>
[CollectionDefinition(nameof(LightModeTests), DisableParallelization = true)]
public class LightModeCollection { }

/// <summary>D120: the light look (#186).</summary>
[Collection(nameof(LightModeTests))]
public sealed class LightModeTests : IDisposable
{
    public LightModeTests() => UiColors.Light = true;
    public void Dispose() => UiColors.Light = false;

    [Fact]
    public void Texts_are_readable_on_light_window_panel_and_button()
    {
        foreach (var back in new[] { UiColors.Window, UiColors.Panel, UiColors.ButtonOff })
        {
            Assert.True(back.GetBrightness() > 0.8);
            Assert.True(UiColors.Contrast(UiColors.Text, back) >= UiColors.Readable);
            Assert.True(UiColors.Contrast(UiColors.TextQuiet, back) >= UiColors.Readable, $"quiet on {back}");
        }
    }

    [Fact]
    public void Big_steps_turn_light_and_stay_readable()
    {
        Assert.True(SimplePanel.InactiveColor.GetBrightness() > 0.8);
        foreach (var track in SimplePanel.Tracks)
            foreach (bool on in new[] { true, false })
            {
                var (back, fore, _) = SimplePanel.StepLook(on, false, track, 0);
                Assert.True(UiColors.Contrast(fore, back) >= UiColors.Readable, $"{track} {on}");
            }
    }

    [Theory]
    [InlineData(32, 40, 56)]    // learning card
    [InlineData(24, 38, 32)]    // preview card
    [InlineData(52, 72, 110)]   // chosen line of the search
    public void Dark_areas_turn_light_enough_for_text(int r, int g, int b)
    {
        var area = UiColors.Adapt(Color.FromArgb(r, g, b));
        Assert.True(UiColors.Contrast(UiColors.Text, area) >= UiColors.Readable);
        Assert.True(UiColors.Contrast(UiColors.Adapt(Color.FromArgb(255, 180, 80)), area) >= 3, "title");
    }

    /// <summary>D123: a window built in one look and switched must look like one built in the other.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Switched_window_looks_like_a_new_one(bool toLight)
    {
        UiColors.Light = !toLight;
        using var switched = SmallWindow();
        UiTheme.Switch(toLight, new[] { switched });
        Assert.Equal(toLight, UiColors.Light);
        using var fresh = SmallWindow();
        Assert.Equal(Colours(fresh), Colours(switched));
    }

    [Fact]
    public void Switching_there_and_back_changes_nothing()
    {
        UiColors.Light = false;
        using var window = SmallWindow();
        var before = Colours(window);
        UiTheme.Switch(true, new[] { window });
        Assert.NotEqual(before, Colours(window));
        UiTheme.Switch(false, new[] { window });
        Assert.Equal(before, Colours(window));
    }

    private static Form SmallWindow()
    {
        var form = new Form();
        var card = new Panel { BackColor = UiColors.Adapt(Color.FromArgb(32, 40, 56)) };
        card.Controls.Add(new Label { ForeColor = UiColors.Text });
        card.Controls.Add(new Label { ForeColor = UiColors.TextQuiet });
        card.Controls.Add(new Label { ForeColor = Color.DarkSlateBlue }); // unreadable on dark
        card.Controls.Add(new Button { FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = UiColors.Go });
        card.Controls.Add(new Button { FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = UiColors.ButtonOff });
        card.Controls.Add(new Button { FlatStyle = FlatStyle.Flat, ForeColor = UiColors.TextOff, BackColor = UiColors.Beat });
        card.Controls.Add(new PickBox());
        form.Controls.Add(card);
        UiTheme.Apply(form);
        return form;
    }

    private static List<string> Colours(Control c)
    {
        var found = new List<string> { $"{c.GetType().Name} {c.BackColor.ToArgb():X} {c.ForeColor.ToArgb():X} {(c as Button)?.FlatAppearance.BorderColor.ToArgb():X}" };
        foreach (Control child in c.Controls) found.AddRange(Colours(child));
        return found;
    }

    [Fact]
    public void Adapt_keeps_the_dark_look_as_it_was()
    {
        UiColors.Light = false;
        var c = Color.FromArgb(120, 32, 40, 56);
        Assert.Equal(c, UiColors.Adapt(c));
        Assert.Equal(c, UiColors.Drifting(c));
    }

    [Theory]
    [InlineData("Dark", AppTheme.Dark, 0)]
    [InlineData("light", AppTheme.Light, 0)]
    [InlineData("Windows", AppTheme.Windows, 0)]
    [InlineData("pink", AppTheme.Dark, 1)]
    [InlineData("1", AppTheme.Dark, 1)]
    public void Unknown_look_is_dark_with_one_warning(string text, AppTheme expected, int warnings)
    {
        var settings = new AppSettings();
        settings.UserInterface.Theme = text;
        var said = new System.Collections.Generic.List<string>();
        settings.Sanitize(said);
        Assert.Equal(expected, settings.UserInterface.ChosenTheme);
        Assert.Equal(warnings, said.FindAll(w => w.Contains("Theme")).Count);
    }
}
