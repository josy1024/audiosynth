using audiosynth; using Xunit;
namespace audiosynth.Tests;
public class NaturalDrumsTests{[Fact]public void NaturalZeroIsToday(){var d=new DrumMachine();Assert.Equal(0,d.NaturalAmount);}}
