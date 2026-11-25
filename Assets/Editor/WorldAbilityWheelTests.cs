using System.Linq;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Settings;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public sealed class WorldAbilityWheelTests
    {
        [TestCase("it", "Abilit\u00e0")]
        [TestCase("en", "Abilities")]
        public void WheelTitleUsesTheCorrectSpellingAndSupportedGlyphs(string locale, string title)
        {
            var previous=LocalizationSettings.SelectedLocale;
            var root=new GameObject("Localized wheel fixture",typeof(RectTransform));
            try
            {
                LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.GetLocale(locale);
                Assert.That(LocalizationSettings.SelectedLocale,Is.Not.Null);
                root.AddComponent<WorldAbilityWheelView>().Build(_=>{});
                var label=root.GetComponentsInChildren<Text>().Single(t=>t.text==title);
                foreach(char character in title)Assert.That(label.font.HasCharacter(character),Is.True,"Missing title glyph: "+character);
            }
            finally{Object.DestroyImmediate(root);LocalizationSettings.SelectedLocale=previous;}
        }

        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]
        [TestCase(4)][TestCase(5)][TestCase(6)][TestCase(7)]
        public void SectorGeometryAndDirectionalInputAgreeWithoutOverlappingHitAreas(int index)
        {
            var direction = AbilityWheelSector.Direction(index);
            Assert.That(AbilityWheelSector.FromDirection(direction), Is.EqualTo(index));
            var point = direction * 172;
            Assert.That(Enumerable.Range(0,8).Count(i=>AbilityWheelSector.Contains(i,point)), Is.EqualTo(1));
            Assert.That(AbilityWheelSector.Contains(index, direction*110), Is.False);
            Assert.That(AbilityWheelSector.Contains(index, direction*230), Is.False);
            float angle=(AbilityWheelSector.CenterAngle(index)+22.5f)*Mathf.Deg2Rad;
            var gap=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*172;
            Assert.That(Enumerable.Range(0,8).Any(i=>AbilityWheelSector.Contains(i,gap)), Is.False);
        }

        [TestCase(false,false)][TestCase(true,false)][TestCase(true,true)]
        public void EightSlotsRespectProgressAndLockedSlotsNeverInvoke(bool kaelo, bool jonah)
        {
            var root=new GameObject("Wheel fixture",typeof(RectTransform));
            try
            {
                int activated=-1;var view=root.AddComponent<WorldAbilityWheelView>();view.Build(i=>activated=i);view.Open(kaelo,jonah);
                Assert.That(view.IsAvailable(0),Is.EqualTo(kaelo));Assert.That(view.IsAvailable(1),Is.EqualTo(jonah));
                var sectors=root.GetComponentsInChildren<AbilityWheelSector>().Where(s=>!s.BorderOnly).ToArray();
                Assert.That(sectors.Length,Is.EqualTo(8));
                for(int i=2;i<8;i++) {Assert.That(view.IsAvailable(i),Is.False);sectors.Single(s=>s.Index==i).GetComponent<Button>().onClick.Invoke();}
                Assert.That(activated,Is.EqualTo(-1));
                Assert.That(root.GetComponentsInChildren<Text>().Any(t=>t.text=="???"),Is.True);
                if(kaelo){sectors.Single(s=>s.Index==0).GetComponent<Button>().onClick.Invoke();Assert.That(activated,Is.EqualTo(0));}
                Assert.That(root.GetComponentsInChildren<Image>().Where(i=>i.name=="Icona").All(i=>i.sprite!=null&&!i.raycastTarget),Is.True);
                var center=root.GetComponentInChildren<AbilityWheelCenter>();Assert.That(center.canvasRenderer,Is.Not.Null);
                Assert.That(center.color.a,Is.GreaterThan(.9f));Assert.That(center.raycastTarget,Is.False);
            }
            finally{Object.DestroyImmediate(root);}
        }

        [Test]
        public void NativePixelIconsAndBuildReferencedHighlightMaterialAreAvailable()
        {
            var catalog=Resources.Load<GameIconCatalog>("UI/GameIconCatalog");
            foreach(string id in new[]{"ability_vision","ability_support","ability_locked"})
            {
                var sprite=catalog.Find(id);Assert.That(sprite,Is.Not.Null);Assert.That(sprite.rect.size,Is.EqualTo(Vector2.one*32));
                var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.That(importer.filterMode,Is.EqualTo(FilterMode.Point));Assert.That(importer.mipmapEnabled,Is.False);
            }
            var material=Resources.Load<Material>("UI/WorldAbilityHighlight");
            Assert.That(material,Is.Not.Null);Assert.That(material.shader.name,Is.EqualTo("DIVINIUM/World Ability Highlight"));
        }
    }
}
