using audiosynth.Core; using Xunit;
namespace audiosynth.Tests;
public class NaturalDrumsTests{[Fact]public void NaturalKitExists(){Assert.Equal("natural",DrumKits.Find("natural")!.Id);Assert.Contains(DrumKits.All,k=>k.Id=="natural");}}
