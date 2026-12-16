using System.Text.Json;
using audiosynth;
using Xunit;

namespace audiosynth.Tests;

public class ClapVolumeTests
{
    [Fact]
    public void Old_preset_without_ClapVol_gets_default_85()
    {
        var p = JsonSerializer.Deserialize<GrooveboxPreset>("{\"HatVol\": 40}")!;
        Assert.Equal(85f, p.ClapVol);
    }

    [Fact]
    public void ClapVol_round_trips()
    {
        var json = JsonSerializer.Serialize(new GrooveboxPreset { ClapVol = 30f });
        Assert.Equal(30f, JsonSerializer.Deserialize<GrooveboxPreset>(json)!.ClapVol);
    }
}
