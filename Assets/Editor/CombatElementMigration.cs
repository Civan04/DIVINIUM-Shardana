using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using DiviniumShardana.Combat;
using DiviniumShardana.GameData;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    // One-time, data-only migration. Run in the isolated verification checkout, never against player saves.
    public static class CombatElementMigration
    {
        public static void RunFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests")
                    throw new InvalidOperationException("Use the isolated verification project.");
                Apply();
                AssetDatabase.SaveAssets();
                Debug.Log("ELEMENTAL_MIGRATION_OK: identities, 34 techniques, three Talismans and localization.");
                EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing " + path);

        private static void Apply()
        {
            var party = new Dictionary<string, CombatElement> {
                { "kaelo", CombatElement.Neikos }, { "arua", CombatElement.Earth },
                { "silar", CombatElement.Philotes }, { "tiria", CombatElement.Air }, { "jonah", CombatElement.Water }
            };
            foreach (var entry in party)
            {
                var character = Load<CharacterDefinition>("Assets/GameData/Characters/" + entry.Key + ".asset");
                character.ConfigureIdentity(entry.Key == "jonah" ? CombatantNature.Demonic : CombatantNature.Human,
                    CombatBodyKind.Organic, entry.Value, CombatElement.None,
                    entry.Key == "jonah" ? GameProgressFlags.JonahNatureRevealed : "");
                EditorUtility.SetDirty(character);
            }
            string[] enemies = { "ordeal_warrior", "concord_guard", "concord_guard_c1_patrol",
                "concord_guard_c1_shield", "concord_guard_c1_pole", "pressure_regulator",
                "pressure_regulator_c1_patrol", "pressure_regulator_c1_outlet", "pressure_regulator_c1_maintenance_elite",
                "vein_pulsator", "vein_pulsator_c1_outlet", "training_sentinel" };
            foreach (string id in enemies)
            {
                var enemy = Load<EnemyDefinition>("Assets/GameData/Combat/Enemies/" + id + ".asset");
                bool water = id.StartsWith("pressure_regulator"), air = id.StartsWith("vein_pulsator");
                bool artificial = water || air || id == "training_sentinel";
                enemy.ConfigureIdentity(artificial ? CombatantNature.Unspecified : CombatantNature.Human,
                    artificial ? CombatBodyKind.Artificial : CombatBodyKind.Organic,
                    water ? CombatElement.Water : air ? CombatElement.Air : CombatElement.Earth,
                    water ? CombatElement.Water : air ? CombatElement.Air : CombatElement.None);
                EditorUtility.SetDirty(enemy);
            }
            string[] skills = { "kaelo_eye_of_the_abyss", "kaelo_resonant_fracture", "kaelo_hunt_in_the_dark", "kaelo_the_world_makes_no_sound",
                "arua_grave_toll", "arua_dike_guard", "arua_shared_burden", "arua_bearer_of_the_burden",
                "silar_mending_the_breath", "silar_shared_water", "silar_unsevered_thread", "silar_recall_of_breaths",
                "tiria_returning_lasso", "tiria_loosened_knot", "tiria_open_way", "tiria_concordant_steps",
                "jonah_fallen_kings_counsel", "jonah_castaways_gift", "jonah_countercurrent", "jonah_sunken_kingdom",
                "c1_checkpoint_lunge", "c1_outlet_discharge", "c1_outlet_pressure_impulse", "c1_outlet_redistribution", "c1_maintenance_discharge" };
            foreach (string id in skills) MigrateTechnique("Techniques", id);
            string[] prototypeSkills = { "concord_ordered_shove", "concord_shield", "ordeal_ritual_slash", "ordeal_condemned_fury",
                "regulator_hydraulic_blow", "regulator_closed_valve", "regulator_redistribution", "pulsator_discharge", "pulsator_pressure_pulse" };
            foreach (string id in prototypeSkills) MigrateTechnique("EnemyTechniques", id);

            Talisman("white_fragment", CombatElementMask.Fire | CombatElementMask.Air,
                "Fire and Air damage received -15%.", "Danni da Fuoco e Aria ricevuti -15%.");
            Talisman("abyss_scale", CombatElementMask.Water | CombatElementMask.Neikos,
                "Water and Neikos damage received -15%.", "Danni da Acqua e Neikos ricevuti -15%.");
            Talisman("bare_stone", CombatElementMask.NonElemental,
                "Non-elemental damage received -12%.", "Danni non elementali ricevuti -12%.");

            string[,] labels = {
                { "element.none", "Non-elemental", "Non elementale" }, { "element.fire", "Fire", "Fuoco" },
                { "element.water", "Water", "Acqua" }, { "element.earth", "Earth", "Terra" }, { "element.air", "Air", "Aria" },
                { "element.philotes", "Philotes", "Philotes" }, { "element.neikos", "Neikos", "Neikos" },
                { "element.unverified", "Unverified element", "Elemento non verificato" },
                { "nature.unverified", "Unverified", "Non verificata" }, { "nature.human", "Human", "Umano" },
                { "nature.angelic", "Angelic", "Angelico" }, { "nature.demonic", "Demonic", "Demoniaco" },
                { "nature.human_angelic", "Human / Angelic", "Umano / Angelico" },
                { "nature.human_demonic", "Human / Demonic", "Umano / Demoniaco" },
                { "nature.angelic_demonic", "Angelic / Demonic", "Angelico / Demoniaco" },
                { "nature.artificial", "Artificial construct", "Costrutto artificiale" }
            };
            for (int i = 0; i < labels.GetLength(0); i++)
                ChapterOneOpeningContentBuilder.AddText("GameData", labels[i, 0], labels[i, 1], labels[i, 2]);
        }

        private static void MigrateTechnique(string directory, string id)
        {
            var technique = Load<TechniqueDefinition>("Assets/GameData/Combat/" + directory + "/" + id + ".asset");
            CombatElement element = TechniqueElement(id);
            technique.ConfigureElement(element);
            for (int index = 0; index < technique.Hits.Count; index++)
                technique.Hits[index].ConfigureElement(id == "kaelo_hunt_in_the_dark" && index == 0
                    ? CombatElement.None : element);
            ReplaceDescription(technique.Description, (value, italian) => RewriteSchools(value, element, italian, id == "kaelo_hunt_in_the_dark"));
            EditorUtility.SetDirty(technique);
        }

        internal static CombatElement TechniqueElement(string id)
        {
            if (id == "kaelo_resonant_fracture" || id == "tiria_returning_lasso" ||
                id == "c1_checkpoint_lunge" || id == "c1_maintenance_discharge" || id.StartsWith("ordeal_") || id.StartsWith("concord_"))
                return CombatElement.None;
            if (id.StartsWith("kaelo_")) return CombatElement.Neikos;
            if (id.StartsWith("arua_")) return CombatElement.Earth;
            if (id.StartsWith("silar_")) return CombatElement.Philotes;
            if (id.StartsWith("tiria_") || id.StartsWith("pulsator_") || id == "c1_outlet_discharge" || id == "c1_outlet_pressure_impulse")
                return CombatElement.Air;
            if (id.StartsWith("jonah_") || id.StartsWith("regulator_") || id == "c1_outlet_redistribution") return CombatElement.Water;
            throw new InvalidOperationException("Review the elemental mapping for " + id);
        }

        private static string RewriteSchools(string value, CombatElement element, bool italian, bool mixed)
        {
            string elemental = element == CombatElement.None ? italian ? "non elementale" : "non-elemental"
                : element == CombatElement.Water ? italian ? "da Acqua" : "Water"
                : element == CombatElement.Earth ? italian ? "da Terra" : "Earth"
                : element == CombatElement.Air ? italian ? "da Aria" : "Air"
                : element == CombatElement.Philotes ? "Philotes" : "Neikos";
            // Hunt's first hit remains non-elemental; its former Demonic hit is Neikos.
            string physical = mixed ? italian ? "non elementale" : "non-elemental" : elemental;
            value = Regex.Replace(value ?? "", italian ? @"\bFisico\b" : @"\bPhysical\b", physical, RegexOptions.IgnoreCase);
            return Regex.Replace(value, italian ? @"\b(Angelico|Demoniaco|Neutro)\b" : @"\b(Angelic|Demonic|Neutral)\b", elemental, RegexOptions.IgnoreCase);
        }

        private static void Talisman(string id, CombatElementMask mask, string english, string italian)
        {
            var talisman = Load<TalismanDefinition>("Assets/GameData/Items/Talismans/" + id + ".asset");
            talisman.ConfigureElementResistance(mask);
            string oldEnglish = talisman.Description.EnglishFallback, oldItalian = talisman.Description.ItalianFallback;
            ReplaceDescription(talisman.Description, (value, it) => {
                string expected = it ? oldItalian : oldEnglish, replacement = it ? italian : english;
                if (value != expected && value != replacement)
                    throw new InvalidOperationException("Review customized description " + id);
                return replacement;
            });
            EditorUtility.SetDirty(talisman);
        }

        private static void ReplaceDescription(LocalizedGameText text, Func<string, bool, string> replace)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(text.TableName);
            if (collection == null) throw new InvalidOperationException("Missing " + text.TableName);
            foreach (var table in collection.StringTables)
            {
                var entry = table.GetEntry(text.EntryKey);
                if (entry == null) throw new InvalidOperationException("Missing translation " + text.EntryKey);
                entry.Value = replace(entry.Value, table.LocaleIdentifier.Code == "it");
                EditorUtility.SetDirty(table);
            }
            text.Configure(text.EntryKey, replace(text.EnglishFallback, false), replace(text.ItalianFallback, true), text.TableName);
        }
    }
}
