using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests
{
    public class RecipeDownloadTests
    {
        [Fact]
        public void RecipeFiles_OnlySafeNames()
        {
            var files = RecipeDownload.RecipeFiles(
                "a [x](regenbogen-huepfen.json) ../evil.json UPPER.json b.json b.json");
            Assert.Equal(new[] { "regenbogen-huepfen.json", "evil.json", "b.json" }, files);
        }
    }
}
