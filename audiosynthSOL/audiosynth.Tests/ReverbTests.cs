using audiosynth.Core;
using Xunit;
namespace audiosynth.Tests { public class ReverbTests {
 [Fact] public void DryPassesAndWetTails(){ var r=new Reverb(); Assert.Equal(0.5f,r.Process(0.5f)); r.Amount=80; float peak=0; for(int i=0;i<20000;i++){var y=r.Process(i==0?1f:0f); peak=Math.Max(peak,Math.Abs(y));} Assert.True(peak>0.1f); }
 [Fact] public void CapabilityNative(){ Assert.Contains("reverb",AppCapabilities.WireNames); }
}}
