using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DiviniumShardana.Economy;
using DiviniumShardana.GameData;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class EconomyRevisionBuilder
    {
        public const string Folder = "Assets/GameData/Economy/Previews";
        public const string StationsName = "Future City Commerce Tests";
        public static readonly string[] CityIds = { "sarchittu", "agartha", "malu_entu" };
        public static string CityPath(string id) => Folder + "/" + id + "_city.asset";
        public static string AllianceFlag(string id) => "cheatroom.preview." + id + ".allied";
        private static readonly string[] CityNames = { "Piscadoris de S'Archittu", "Sa Cit\u00e0 de is Corrus", "S'Abissu de Malu Entu" };

        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                Apply(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Economy/Apply Reviewed Items And Future City Prototypes")]
        public static void Apply()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            ReviewPresentation(catalog);
            CorrectStock(catalog);
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/GameData/Economy", "Previews");
            var cities = new List<CityDefinition>();
            for (int i = 0; i < CityIds.Length; i++) cities.Add(CreatePreview(catalog, i));
            InstallStations(cities);
            AssetDatabase.SaveAssets();
            Debug.Log("ECONOMY REVISION APPLIED: approved item presentation, Donigala/Maimoni stock corrections and six isolated future-city test stations. Campaign catalog, world map, item IDs and combat values preserved.");
        }

        private static void ReviewPresentation(ItemCatalog catalog)
        {
            Name(catalog, "clear_infusion", "Myrtle Infusion", "Infuso di mirto");
            Name(catalog, "medicinal_poultice", "Helichrysum Poultice", "Impacco d'elicriso");
            Name(catalog, "purified_salt", "Saltpan Salt", "Sale delle saline");
            Name(catalog, "taut_cord", "Asphodel Cord", "Corda d'asfodelo");
            Name(catalog, "still_water", "Spring Water", "Acqua di fonte");
            Name(catalog, "golden_sip", "Strawberry Tree Sip", "Sorso di corbezzolo");
            Name(catalog, "common_cup", "Cup of Rest", "Coppa del ristoro");
            Name(catalog, "white_fragment", "White Shard", "Scheggia bianca");
            Name(catalog, "bare_stone", "Basalt Stone", "Pietra di basalto");
            Name(catalog, "drivers_rope", "Helmsman's Rope", "Corda del nocchiero");
            string[][] descriptions = {
                new[]{"linen_bandage", "A strip of tightly woven linen.\nRestores 25% of a conscious ally's maximum HP, in or out of battle.", "Una fascia di lino a trama fitta.\nRipristina il 25% degli HP massimi di un alleato cosciente, in battaglia e durante l'esplorazione."},
                new[]{"medicinal_poultice", "A fragrant herbal poultice wrapped in linen.\nRestores 50% of a conscious ally's maximum HP, in or out of battle.", "Un impacco di erbe profumate avvolto nel lino.\nRipristina il 50% degli HP massimi di un alleato cosciente, in battaglia e durante l'esplorazione."},
                new[]{"clear_infusion", "A small flask of myrtle infusion.\nRemoves one common negative modifier, in or out of battle. Does not remove control or unique effects.", "Una piccola ampolla d'infuso di mirto.\nRimuove un malus comune, in battaglia e durante l'esplorazione. Non rimuove controlli o effetti unici."},
                new[]{"purified_salt", "Pale grains gathered from the saltpans.\nRemoves all common negative modifiers, in or out of battle. Does not remove control or unique effects.", "Grani chiari raccolti nelle saline.\nRimuove tutti i malus comuni, in battaglia e durante l'esplorazione. Non rimuove controlli o effetti unici."},
                new[]{"waking_salts", "Sharp-smelling salts sealed in a small vessel.\nIn battle, revives one KO ally with 25% of their maximum HP.", "Sali dall'odore pungente, chiusi in un piccolo recipiente.\nIn battaglia, rianimano un alleato KO con il 25% degli HP massimi."},
                new[]{"preserved_breath", "A breath held inside a sealed vessel.\nIn battle, revives one KO ally with 50% of their maximum HP.", "Un respiro custodito in un recipiente sigillato.\nIn battaglia, rianima un alleato KO con il 50% degli HP massimi."},
                new[]{"resonant_fragment", "A fragment that vibrates faintly to the touch.\nIn battle, restores 30 Energy to one conscious ally, up to their maximum.", "Un frammento che vibra appena al tocco.\nIn battaglia, ripristina 30 Energia a un alleato cosciente, entro il suo massimo."},
                new[]{"vein_core", "A dense core recovered from the Veins.\nIn battle, restores 60 Energy to one conscious ally, up to their maximum.", "Un nucleo denso recuperato nelle Vene.\nIn battaglia, ripristina 60 Energia a un alleato cosciente, entro il suo massimo."},
                new[]{"bronze_powder", "Fine bronze dust in a small pouch.\nIn battle, grants Vigor: Attack +20% for three rounds.", "Polvere fine di bronzo raccolta in un sacchetto.\nIn battaglia, conferisce Vigore: Attacco +20% per tre round."},
                new[]{"golden_sip", "An amber-coloured strawberry tree preparation kept in a small flask.\nIn battle, grants Focus: Technique +20% for three rounds.", "Un preparato ambrato al corbezzolo custodito in un'ampolla.\nIn battaglia, conferisce Concentrazione: Tecnica +20% per tre round."},
                new[]{"still_water", "Clear spring water sealed in a stoppered flask.\nIn battle, increases Defense by 20% for three rounds.", "Acqua limpida di fonte conservata in una fiasca chiusa.\nIn battaglia, aumenta la Difesa del 20% per tre round."},
                new[]{"taut_cord", "A cord woven from dry asphodel fibres.\nIn battle, grants Haste: Speed +20% for three rounds.", "Una corda intrecciata con fibre secche d'asfodelo.\nIn battaglia, conferisce Rapidit\u00e0: Velocit\u00e0 +20% per tre round."},
                new[]{"three_villages_preparation", "A carefully sealed preparation.\nFully restores one conscious ally's HP, in or out of battle. Does not revive.", "Un preparato conservato con cura.\nRipristina tutti gli HP di un alleato cosciente, in battaglia e durante l'esplorazione. Non rianima."},
                new[]{"memory_fragment", "A fragment holding the echo of a memory.\nOutside battle, grants one level up to the current level cap, preserving remaining EXP. Cannot be used on Jonah and does not heal or revive.", "Un frammento che custodisce l'eco di un ricordo.\nFuori dalla battaglia, concede un livello entro il limite attuale, conservando l'EXP residua. Non utilizzabile su Jonah; non cura e non rianima."},
                new[]{"bulkhead_stone", "Defense +10% while equipped.", "Difesa +10% mentre \u00e8 equipaggiata."},
                new[]{"pit_tooth", "Attack +10% while equipped.", "Attacco +10% mentre \u00e8 equipaggiato."},
                new[]{"amber_thread", "Technique +10% while equipped.", "Tecnica +10% mentre \u00e8 equipaggiato."},
                new[]{"open_knot", "Evasion +8 points while equipped.", "Elusione +8 punti mentre \u00e8 equipaggiato."},
                new[]{"salt_eye", "Accuracy +5 points and critical chance +3 percentage points.", "Precisione +5 punti e probabilit\u00e0 di critico +3 punti percentuali."},
                new[]{"drivers_rope", "Negates the first compatible control effect in each battle.", "Annulla il primo controllo compatibile di ogni battaglia."}
            };
            foreach (var row in descriptions) Text(catalog.Find(row[0]), false, row[1], row[2]);
        }

        private static void Name(ItemCatalog catalog, string id, string english, string italian) => Text(catalog.Find(id), true, english, italian);
        private static void Text(ItemDefinition item, bool name, string english, string italian)
        {
            if (item == null) throw new MissingReferenceException("Missing reviewed item.");
            SetText(name ? item.DisplayName : item.Description, english, italian, item);
        }
        private static void SetText(LocalizedGameText text, string english, string italian, Object owner)
        {
            if (text.EnglishFallback != english || text.ItalianFallback != italian)
            { text.Configure(text.EntryKey, english, italian, text.TableName); EditorUtility.SetDirty(owner); }
            Put(text.EntryKey, english, italian);
        }
        private static void Put(string key, string english, string italian)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("GameData");
            foreach (string locale in new[] { "en", "it" })
            {
                var table = (StringTable)collection.GetTable(locale); string value = locale == "en" ? english : italian;
                var entry = table.GetEntry(key);
                if (entry != null && entry.Value == value) continue;
                if (entry == null) { table.AddEntry(key, value); EditorUtility.SetDirty(table.SharedData); }
                else entry.Value = value;
                EditorUtility.SetDirty(table);
            }
        }

        private static void CorrectStock(ItemCatalog catalog)
        {
            var donigala = AssetDatabase.LoadAssetAtPath<ShopDefinition>("Assets/GameData/Economy/Shops/donigala_shop.asset");
            if (donigala.FindEntry("waking_salts") == null)
            {
                var stock = donigala.Stock.ToList(); stock.Add(Entry(catalog, "waking_salts", 2));
                donigala.Configure(donigala.ShopId, donigala.DisplayName.EnglishFallback, donigala.DisplayName.ItalianFallback,
                    donigala.Description.EnglishFallback, donigala.Description.ItalianFallback, stock);
                EditorUtility.SetDirty(donigala);
            }
            var maimoni = AssetDatabase.LoadAssetAtPath<ShopDefinition>("Assets/GameData/Economy/Shops/maimoni_shop.asset");
            var preparation = maimoni.FindEntry("three_villages_preparation");
            if (preparation.RequiredProgressFlag != GameProgressFlags.MaimoniAllied.ToLowerInvariant())
            {
                preparation.Configure(preparation.Item, preparation.PurchaseLimit, GameProgressFlags.MaimoniAllied, preparation.HideWhenLocked);
                EditorUtility.SetDirty(maimoni);
            }
        }

        private static CityDefinition CreatePreview(ItemCatalog catalog, int index)
        {
            string id = CityIds[index]; string shopPath = Folder + "/" + id + "_shop.asset";
            var shop = AssetDatabase.LoadAssetAtPath<ShopDefinition>(shopPath);
            if (shop == null)
            {
                shop = ScriptableObject.CreateInstance<ShopDefinition>();
                var stock = new List<ShopStockEntry>();
                foreach (string item in new[] { "linen_bandage", "clear_infusion", "bronze_powder", "still_water", "medicinal_poultice" }) stock.Add(Entry(catalog, item));
                if (index > 0)
                {
                    stock.Add(Entry(catalog, "golden_sip")); stock.Add(Entry(catalog, "taut_cord"));
                    stock.Add(Entry(catalog, "resonant_fragment", 3));
                }
                stock.Add(Entry(catalog, "purified_salt", index == 0 ? 2 : 3));
                stock.Add(Entry(catalog, "waking_salts", index == 0 ? 2 : 3));
                if (index == 2) stock.Add(Entry(catalog, "three_villages_preparation", 2, AllianceFlag(id)));
                shop.Configure("cheatroom_" + id + "_shop", CityNames[index], CityNames[index],
                    "Prototype supplies. Availability is for testing, not final campaign balance.",
                    "Scorte di prova. Disponibilit\u00e0 provvisoria, non bilanciamento definitivo della campagna.", stock);
                AssetDatabase.CreateAsset(shop, shopPath);
            }
            var city = AssetDatabase.LoadAssetAtPath<CityDefinition>(CityPath(id));
            if (city == null)
            {
                city = ScriptableObject.CreateInstance<CityDefinition>();
                city.Configure(id, index + 1, CityNames[index], CityNames[index], AllianceFlag(id), 40, shop);
                AssetDatabase.CreateAsset(city, CityPath(id));
            }
            if (!city.IsValid(out string error)) throw new InvalidOperationException(error);
            Put(city.DisplayName.EntryKey, city.DisplayName.EnglishFallback, city.DisplayName.ItalianFallback);
            Put(shop.DisplayName.EntryKey, shop.DisplayName.EnglishFallback, shop.DisplayName.ItalianFallback);
            Put(shop.Description.EntryKey, shop.Description.EnglishFallback, shop.Description.ItalianFallback);
            return city;
        }
        private static ShopStockEntry Entry(ItemCatalog catalog, string id, int limit = 0, string flag = "")
        {
            var item = catalog.Find(id); if (item == null || !item.IsPurchasable) throw new InvalidOperationException("Invalid shop good: " + id);
            var entry = new ShopStockEntry(); entry.Configure(item, limit, flag); return entry;
        }

        private static void InstallStations(IReadOnlyList<CityDefinition> cities)
        {
            string before = File.ReadAllText(CheatRoomSceneOrganizer.ScenePath);
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene = EditorSceneManager.OpenScene(CheatRoomSceneOrganizer.ScenePath);
                Transform economy = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(t => t.name == CheatRoomSceneOrganizer.EconomyRootName);
                var parent = economy.Find(StationsName);
                if (parent == null) { parent = new GameObject(StationsName).transform; parent.SetParent(economy, false); }
                var shopSource = Find(scene, "salinas Shop Terminal"); var innSource = Find(scene, "salinas Inn Terminal");
                var innService = innSource.GetComponent<InnInteractable>().Service;
                for (int i = 0; i < cities.Count; i++)
                {
                    var city = cities[i]; float x = CheatRoomSceneOrganizer.EconomyRoomCenter.x + (i-1)*5;
                    var shop = Station(parent, shopSource, "Preview " + city.CityId + " Shop Terminal",
                        new Vector3(x, shopSource.transform.position.y, CheatRoomSceneOrganizer.EconomyRoomCenter.z + 6.5f));
                    shop.GetComponent<ShopInteractable>().Configure(city, shop.transform);
                    var inn = Station(parent, innSource, "Preview " + city.CityId + " Inn Terminal",
                        new Vector3(x, innSource.transform.position.y, CheatRoomSceneOrganizer.EconomyRoomCenter.z - 6.5f));
                    inn.GetComponent<InnInteractable>().Configure(innService, city, inn.transform, false);
                    Label(shop.transform, city.DisplayName.ItalianFallback + "\nNEGOZIO - PROVA");
                    Label(inn.transform, city.DisplayName.ItalianFallback + "\nLOCANDA - PROVA");
                }
                var editable = new HashSet<long> { LocalId(economy) };
                foreach (var node in parent.GetComponentsInChildren<Transform>(true))
                {
                    editable.Add(LocalId(node.gameObject));
                    foreach (var component in node.GetComponents<Component>()) if (component != null) editable.Add(LocalId(component));
                }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                string narrowed = MapPreludePanelsBuilder.PreserveSceneRecords(before,
                    File.ReadAllText(CheatRoomSceneOrganizer.ScenePath), editable);
                File.WriteAllText(CheatRoomSceneOrganizer.ScenePath, narrowed, new UTF8Encoding(false));
                AssetDatabase.ImportAsset(CheatRoomSceneOrganizer.ScenePath);
            }
            finally
            {
                if (setup.Any(s => s.isLoaded && s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            }
        }
        private static long LocalId(Object value) => unchecked((long)GlobalObjectId.GetGlobalObjectIdSlow(value).targetObjectId);
        private static GameObject Find(Scene scene, string name) => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Single(t => t.name == name).gameObject;
        private static GameObject Station(Transform parent, GameObject source, string name, Vector3 position)
        {
            var existing = parent.Find(name);
            var station = existing != null ? existing.gameObject : Object.Instantiate(source, parent, true);
            station.name = name; station.transform.position = position; return station;
        }
        private static void Label(Transform parent, string value)
        {
            if (parent.Find("Preview Label") != null) return;
            var canvas = new GameObject("Preview Label", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(parent, false); canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform; rect.sizeDelta = new Vector2(340, 80);
            rect.localScale = Vector3.one * .008f; rect.localPosition = new Vector3(0, 1.6f, 0); rect.localRotation = Quaternion.Euler(45,0,0);
            var text = new GameObject("Name", typeof(RectTransform), typeof(Text)).GetComponent<Text>(); text.transform.SetParent(rect,false);
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.text = value; text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Alegraya_Sans_SC/AlegreyaSansSC-Medium.ttf");
            text.fontSize = 26; text.alignment = TextAnchor.MiddleCenter; text.color = new Color(.95f,.90f,.78f); text.raycastTarget = false;
        }
    }
}
