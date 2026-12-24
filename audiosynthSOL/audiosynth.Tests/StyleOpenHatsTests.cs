using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#150: a style plays the same open hats, whatever was there before.</summary>
public sealed class StyleOpenHatsTests
{
    private static readonly double[] Hats = Enumerable.Repeat(1.0, 16).ToArray();

    [Fact]
    public void After_Reset_Drums_a_style_has_its_normal_open_hats()
    {
        var drums = new DrumMachine();
        drums.ClearAll();

        StyleBarPanel.ApplyDrumLanes(drums, new RecipeDrums(true, null, null, Hats, null));

        Assert.Equal(DrumMachine.DefaultOpenHats(), drums.ExportOpenHats());
        Assert.All(drums.ExportLane(DrumInstrument.HiHat), Assert.True);
    }

    [Fact]
    public void Own_open_hats_do_not_leak_into_a_style()
    {
        var drums = new DrumMachine();
        for (int s = 0; s < 16; s++) drums.SetOpenHat(s, true);

        StyleBarPanel.ApplyDrumLanes(drums, new RecipeDrums(true, null, null, Hats, null));

        Assert.Equal(DrumMachine.DefaultOpenHats(), drums.ExportOpenHats());
    }

    [Fact]
    public void A_style_without_a_hat_lane_leaves_hats_alone()
    {
        var drums = new DrumMachine();
        for (int s = 0; s < 16; s++) drums.SetOpenHat(s, true);

        StyleBarPanel.ApplyDrumLanes(drums, new RecipeDrums(true, Hats, null, null, null));

        Assert.All(drums.ExportOpenHats(), Assert.True);
    }
}
