using DiviniumShardana.SaveSystem;
using NUnit.Framework;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneIntegralTests
    {
        [TestCase("AQ==", "Aw==", true)]
        [TestCase("Aw==", "Ag==", false)]
        [TestCase("AQ==", "AA==", false)]
        [TestCase("AQ==", "AQE=", false)]
        public void RestoredFogMayGrowButCannotLoseExploredCells(string before, string after, bool preserved)
        {
            Assert.That(ChapterOneIntegralPlayModeChecks.CustomDataPreserved(Map(before), Map(after)), Is.EqualTo(preserved));
        }

        [Test]
        public void FogSchemaAndResolutionMustRemainUnchanged()
        {
            var before = Map("AQ==");
            var after = Map("Aw==");
            after.value = after.value.Replace("\"resolution\":2", "\"resolution\":4");
            Assert.That(ChapterOneIntegralPlayModeChecks.CustomDataPreserved(before, after), Is.False);
            after = Map("Aw==");
            after.value = after.value.Replace("\"version\":1", "\"version\":2");
            Assert.That(ChapterOneIntegralPlayModeChecks.CustomDataPreserved(before, after), Is.False);
        }

        [Test]
        public void NonMapProgressionRequiresExactValuesAndCannotDisappear()
        {
            var before = new SaveKeyValue { key = "story.flow.completed.gf01_first_evening", value = "1" };
            Assert.That(ChapterOneIntegralPlayModeChecks.CustomDataPreserved(before, new SaveKeyValue { key = before.key, value = "1" }), Is.True);
            Assert.That(ChapterOneIntegralPlayModeChecks.CustomDataPreserved(before, new SaveKeyValue { key = before.key, value = "0" }), Is.False);
            Assert.That(ChapterOneIntegralPlayModeChecks.CustomDataPreserved(before, null), Is.False);
        }

        private static SaveKeyValue Map(string bits) => new SaveKeyValue
        {
            key = "map.discovery.chapter01_veins",
            value = "{\"version\":1,\"resolution\":2,\"discoveredBits\":\"" + bits + "\"}"
        };
    }
}
