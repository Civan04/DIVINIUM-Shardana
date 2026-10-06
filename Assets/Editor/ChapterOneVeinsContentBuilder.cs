using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.Combat;
using DiviniumShardana.World;
using DiviniumShardana.GameData;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Quests;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneVeinsContentBuilder
    {
        private const string DialogueFolder = "Assets/Dialogue/Chapter01/";
        public const string UnknownProfilePath = DialogueFolder + "Profiles/JonahUnintroduced.asset";
        public const string IntroductionPath = DialogueFolder + "Data/JonahIntroduction.asset";
        public const string FirstBattitoId = "PZ_C1_VEN_01";
        public const string FirstDiscoveryId = "gf01_first_battito_niche";
        public const string BandageReserveId = "gf01_intro_bandages_pickup";
        public const string PatrolPath = "Assets/GameData/Combat/Encounters/gf01_veins_patrol.asset";
        public const string BuriedDiscoveryId = "gf01_buried_reserve_discovery";
        public const string DrainId = "INV_C1_VEN_OPT_01";
        public const string ReservePanelId = "gf01_buried_reserve_panel";
        public const string GalleryId = "PZ_C1_VEN_02";
        public const string CorePickupId = "gf01_vein_core_pickup";
        public const string ReturnShortcutId = "gf01_veins_shortcut";
        public const string CheckpointId = "gf01_veins_checkpoint";
        public const string CheckpointPath = "Assets/GameData/Combat/Encounters/gf01_veins_checkpoint.asset";
        public const string NodeId = "gf01_veins_flow";
        public const string NodeDiscoveryId = "gf01_three_currents_discovery";
        public const string OutletGuardId = "gf01_veins_outlet_guard";
        public const string OutletGuardPath = "Assets/GameData/Combat/Encounters/gf01_veins_outlet_guard.asset";
        public const string DamId = "PZ_C1_VEN_04";
        public const string MaintenanceEliteId = "gf01_veins_maintenance_elite";
        public const string MaintenanceElitePath = "Assets/GameData/Combat/Encounters/gf01_veins_maintenance_elite.asset";
        public const string ExteriorArrivalId = "veins_exterior";

        public static void ApplyExteriorThresholdInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var world = nodes.Single(node => node.name == "Veins Greybox");
            if (world.Find("Soglia esterna delle Vene") != null) throw new InvalidOperationException("Inspect the existing threshold; do not rebuild it.");
            var sequence = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>("Assets/GameData/Story/Chapter01/Sequences/VeinsExit.asset");
            var prerequisites = new StoryConditionSet();
            prerequisites.Configure(StoryConditionMatchMode.All,
                Conditions(StoryConditionKind.ProgressFlag, GameProgressFlags.JonahJoined).Conditions
                    .Concat(Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, FirstBattitoId).Conditions)
                    .Concat(Conditions(StoryConditionKind.EncounterDefeated, "gf01_veins_patrol").Conditions)
                    .Concat(Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, GalleryId).Conditions)
                    .Concat(Conditions(StoryConditionKind.EncounterDefeated, CheckpointId).Conditions)
                    .Concat(Conditions(StoryConditionKind.PuzzleSolved, NodeId).Conditions)
                    .Concat(Conditions(StoryConditionKind.EncounterDefeated, OutletGuardId).Conditions)
                    .Concat(Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, DamId).Conditions).ToArray());
            sequence.Configure(ChapterOneContentBuilder.VeinsExitSequenceId, sequence.DisplayName, prerequisites, false, null,
                new[] { GameProgressFlags.VeinsCleared }, Array.Empty<StoryQuestStateEffect>(), "", true, TimeOfDayPhase.Dawn,
                StoryWeatherEffect.NoChange, "", "", true, "Chapter01_Veins", ExteriorArrivalId);
            sequence.ConfigureFixedExperience(122, new[] { "kaelo", "jonah" });
            EditorUtility.SetDirty(sequence);
            var stone = world.Find("Western Vein Wall").GetComponent<Renderer>().sharedMaterial;
            var bronze = world.Find("Final Dam").GetComponent<Renderer>().sharedMaterial;
            var root = new GameObject("Soglia esterna delle Vene"); root.transform.SetParent(world, false);
            root.transform.localPosition = new Vector3(0f, 0f, 35f);
            var trigger = root.AddComponent<BoxCollider>(); trigger.isTrigger = true;
            trigger.center = Vector3.up; trigger.size = new Vector3(13f, 2f, 0.35f);
            var warning = StoryText("TXT_ND_C1_016_UI_01", "Proseguendo lascerai definitivamente le Vene.");
            var recorded = StoryText("TXT_ND_C1_016_UI_02", "Uscita dalle Vene — Kaelo: +122 EXP. Jonah: +122 EXP.");
            root.AddComponent<WorldStoryThreshold>().Configure(sequence,
                nodes.Select(node => node.GetComponent<StoryFlowController>()).Single(value => value != null),
                nodes.Select(node => node.GetComponent<InteractionPromptView>()).Single(value => value != null), warning, recorded,
                GameProgressFlags.LogoShown);
            UnityEngine.Object.DestroyImmediate(nodes.Single(node => node.name == "Limite temporaneo della soglia esterna").gameObject);
            Box(world, "Suolo esterno delle Bocche", new Vector3(0f, -0.25f, 36f), new Vector3(14f, 0.5f, 8.2f), stone);
            Box(world, "Parete ovest della soglia", new Vector3(-6.7f, 1.25f, 36f), new Vector3(0.25f, 2.5f, 8f), stone);
            Box(world, "Parete est della soglia", new Vector3(6.7f, 1.25f, 36f), new Vector3(0.25f, 2.5f, 8f), stone);
            // The durable transfer is the only way through this boundary, including after a failed write.
            Box(world, "Confine definitivo delle Vene", new Vector3(0f, 1.25f, 35.6f), new Vector3(13.5f, 2.5f, 0.2f), bronze);
            Box(world, "Limite del primo spazio esterno", new Vector3(0f, 1.25f, 40f), new Vector3(13.5f, 2.5f, 0.2f), stone);
            var arrival = new GameObject("Arrivo esterno delle Bocche"); arrival.transform.SetParent(world, false);
            arrival.transform.localPosition = new Vector3(0f, 0f, 37f);
            arrival.AddComponent<SceneArrivalPoint>().Configure(ExteriorArrivalId,
                StoryText("gf01.location.bocche_exterior", "Fuori dalle Bocche"));
            var area = AssetDatabase.LoadAssetAtPath<DiviniumShardana.Mapping.MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Veins.asset");
            var areaData = new SerializedObject(area);
            areaData.FindProperty("worldBounds").boundsValue = new Bounds(new Vector3(0f, 0f, 8f), new Vector3(20f, 8f, 64f));
            areaData.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(area);
            ChapterOneOpeningContentBuilder.AddText("UI_Story", "threshold.save_failed",
                "Saving failed. The exit and reward were not recorded. Step back and cross again to retry.",
                "Salvataggio non riuscito. Uscita e premio non registrati. Torna indietro e attraversa di nuovo per riprovare.");
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the exterior threshold patch.");
            Debug.Log("External threshold added: fixed Kaelo/Jonah grant, durable exterior arrival, no logo or direct travel home.");
        }

        private static LocalizedGameText StoryText(string key, string line)
        {
            ChapterOneOpeningContentBuilder.AddText("UI_Story", key, line, line);
            var text = new LocalizedGameText(); text.Configure(key, line, line, "UI_Story"); return text;
        }

        public static void ApplyMaintenanceEliteInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var world = nodes.Single(node => node.name == "Veins Greybox");
            if (world.Find("Nicchia di manutenzione") != null) throw new InvalidOperationException("Inspect the existing niche; do not rebuild it.");
            var state = nodes.Select(node => node.GetComponent<ExplorationStateSaveComponent>()).Single(value => value != null);
            var combat = nodes.Select(node => node.GetComponent<CombatController>()).Single(value => value != null);
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Kaelo.asset");
            var jonah = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Jonah.asset");
            var approach = CreateConversation("MaintenanceEliteApproach", "gf01_maintenance_elite_approach",
                new[] { "TXT_ND_C1_012_04", "TXT_ND_C1_012_05" }, new[] { "Blocca il passaggio?", "Solo quello del deposito. Possiamo proseguire." }, new[] { kaelo, jonah });
            const string warning = "Regolatore di Pressione d'élite. Scontro facoltativo: dopo l'ingaggio non potrai usare Fuga. Puoi rinunciare adesso e continuare sulla via principale.";
            var confirmation = LoadOrCreate<DialogueAsset>(DialogueFolder + "Data/MaintenanceEliteConfirmation.asset");
            confirmation.Configure("gf01_maintenance_elite_confirmation", DialoguePresentationMode.Standard, kaelo, null, "warning",
                new List<DialogueNodeData> {
                    new DialogueNodeData { nodeId = "warning", type = DialogueNodeType.Line, text = Text("TXT_ND_C1_012_UI_04", warning), nextNodeId = "choice" },
                    new DialogueNodeData { nodeId = "choice", type = DialogueNodeType.Choice, choices = new List<DialogueChoiceData> {
                        new DialogueChoiceData { text = Text("TXT_ND_C1_012_UI_05_ACCEPT", "Affronta il custode"), nextNodeId = "accept_line" },
                        new DialogueChoiceData { text = Text("TXT_ND_C1_012_UI_05_DECLINE", "Non ora"), nextNodeId = "decline_line" }
                    } },
                    new DialogueNodeData { nodeId = "accept_line", type = DialogueNodeType.Line, speaker = kaelo, text = Text("TXT_ND_C1_012_07", "Proviamo."), nextNodeId = "accepted" },
                    new DialogueNodeData { nodeId = "decline_line", type = DialogueNodeType.Line, speaker = kaelo, text = Text("TXT_ND_C1_012_06", "Non adesso."), nextNodeId = "declined" },
                    new DialogueNodeData { nodeId = "accepted", type = DialogueNodeType.End },
                    new DialogueNodeData { nodeId = "declined", type = DialogueNodeType.End }
                });
            foreach (var node in confirmation.Nodes)
            {
                if (!string.IsNullOrEmpty(node.text.EntryKey)) AddText(node.text.EntryKey, node.text.ItalianFallback);
                foreach (var choice in node.choices) AddText(choice.text.EntryKey, choice.text.ItalianFallback);
            }
            var victory = CreateConversation("MaintenanceEliteVictory", "gf01_maintenance_elite_victory",
                new[] { "TXT_ND_C1_012_08" }, new[] { "Torniamo al bivio." }, new[] { kaelo });
            const string rewardInfo = "Frammento Bianco — Talismano. Riduce del 15% i danni Angelici ricevuti dal portatore. Si equipaggia fuori combattimento.";
            victory.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_012_UI_08", rewardInfo) }); AddText("TXT_ND_C1_012_UI_08", rewardInfo);
            var discharge = LoadOrCreate<TechniqueDefinition>("Assets/GameData/Combat/Techniques/c1_maintenance_discharge.asset");
            var hit = new TechniqueHitProfile(); hit.Configure(CombatScalingStat.Technique, DamageType.Neutral, 1.8f, 100);
            discharge.Configure("c1.maintenance_discharge", "Scarico di manutenzione", "Scarico di manutenzione",
                "Prepara uno Scarico neutrale sul gruppo e lo rilascia nel round successivo. Una volta per battaglia.",
                "Prepara uno Scarico neutrale sul gruppo e lo rilascia nel round successivo. Una volta per battaglia.",
                1, 40, 0, TechniqueTarget.AllEnemies, new[] { hit }, configuredOncePerBattle: true);
            discharge.ConfigurePreparation(true, criticalAllowed: false);
            var enemy = LoadOrCreate<EnemyDefinition>("Assets/GameData/Combat/Enemies/pressure_regulator_c1_maintenance_elite.asset");
            enemy.Configure("pressure_regulator_c1_maintenance_elite", "Regolatore di Pressione d'élite", "Regolatore di Pressione d'élite", "Costrutto", "Costrutto",
                "Custode del deposito laterale.", "Custode del deposito laterale.", 3, CombatantNature.Construct, DamageType.Angelic, DamageType.Angelic, 0.03f,
                new CombatStatBlock { maxHealth = 204, attack = 18, defense = 27, technique = 18, speed = 12, accuracy = 99, evasion = 2 },
                EnemyAiProfile.MaintenanceElite, new[] { discharge }, 90, 36, configuredElite: true, configuredStatusResistance: 0.25f);
            var entry = new EncounterEnemyEntry(); entry.Configure(enemy, 1);
            var reward = new EncounterItemReward(); reward.Configure("white_fragment", 1);
            var encounter = LoadOrCreate<EncounterDefinition>(MaintenanceElitePath);
            encounter.Configure(MaintenanceEliteId, "Custode della manutenzione", "Custode della manutenzione", "Custode facoltativo di una nicchia laterale.",
                "Custode facoltativo di una nicchia laterale.", "", "", new[] { entry }, false, 0f, new[] { reward }, 1501);
            encounter.ConfigurePresentation(new[] { "kaelo", "jonah" }, CombatText("gf01.maintenance.party", "Il Custode della manutenzione richiede Kaelo e Jonah nel gruppo attivo."),
                new EncounterTutorialHints {
                    chargePrepared = CombatText("TXT_ND_C1_012_UI_06", "Scarico di manutenzione preparato. Nel prossimo round colpirà l'intero gruppo."),
                    chargeAdvice = CombatText("TXT_ND_C1_012_UI_07", "Difendi può ridurre il danno per ciascun alleato che lo usa. Puoi anche tentare Schiva o cercare il KO del custode prima del rilascio."),
                    chargeCancelled = CombatText("gf01.maintenance.charge_cancelled", "Scarico di manutenzione annullato.")
                });
            var catalog = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            catalog.Configure(catalog.Statuses, catalog.Enemies.Concat(new[] { enemy }).Distinct().ToArray(), catalog.Encounters.Concat(new[] { encounter }).Distinct().ToArray());
            foreach (var text in new[] { discharge.DisplayName, discharge.Description, enemy.DisplayName, enemy.ArchetypeName, enemy.Description, encounter.DisplayName, encounter.Description })
                ChapterOneOpeningContentBuilder.AddText("GameData", text.EntryKey, text.EnglishFallback, text.ItalianFallback);

            var root = new GameObject("Nicchia di manutenzione"); root.transform.SetParent(world, false);
            var stone = world.Find("Western Vein Wall").GetComponent<Renderer>().sharedMaterial;
            var bronze = world.Find("Final Dam").GetComponent<Renderer>().sharedMaterial;
            // Blind niche inside the existing floor and map bounds; the main corridor stays clear.
            Box(root.transform, "Parete interna del deposito", new Vector3(3.2f, 1.2f, 14.1f), new Vector3(0.3f, 2.4f, 2.6f), stone);
            Box(root.transform, "Fondo cieco del deposito", new Vector3(5f, 1.2f, 15.5f), new Vector3(3.6f, 2.4f, 0.3f), stone);
            var required = Conditions(StoryConditionKind.EncounterDefeated, CheckpointId);
            var notDefeated = new StoryCondition(); notDefeated.Configure(StoryConditionKind.EncounterDefeated, MaintenanceEliteId, configuredNegate: true);
            var approachConditions = new StoryConditionSet(); approachConditions.Configure(StoryConditionMatchMode.All, required.Conditions.Concat(new[] { notDefeated }).ToArray());
            var threshold = new GameObject("Soglia della nicchia"); threshold.transform.SetParent(root.transform, false); threshold.transform.localPosition = new Vector3(4.9f, 0f, 13.15f);
            var thresholdBox = threshold.AddComponent<BoxCollider>(); thresholdBox.isTrigger = true; thresholdBox.center = Vector3.up; thresholdBox.size = new Vector3(2.7f, 2f, 0.4f);
            threshold.AddComponent<WorldDialogueTrigger>().Configure(approach, approachConditions);
            var safe = new GameObject("Preparativi del custode"); safe.transform.SetParent(root.transform, false); safe.transform.localPosition = new Vector3(4.4f, 0f, 12.8f);
            var actorObject = new GameObject("Custode facoltativo"); actorObject.transform.SetParent(root.transform, false); actorObject.transform.localPosition = new Vector3(5.3f, 0f, 14.15f);
            var visual = new GameObject("Regolatore visibile"); visual.transform.SetParent(actorObject.transform, false);
            Box(visual.transform, "Regolatore elite", new Vector3(0f, 0.85f, 0f), new Vector3(0.9f, 1.7f, 0.8f), bronze, false);
            var interaction = actorObject.AddComponent<BoxCollider>(); interaction.isTrigger = true; interaction.center = Vector3.up * 0.7f; interaction.size = new Vector3(0.9f, 1.4f, 0.8f);
            var actor = actorObject.AddComponent<WorldEncounterActor>(); actor.Configure(MaintenanceEliteId, encounter, WorldEncounterTriggerMode.Interaction, true, state, combat, actorObject.transform, visual.transform);
            actor.ConfigureAccess(required, returnPoint: safe.transform, victoryPresentation: victory); actor.ConfigureConfirmation(confirmation);
            var aftermath = new GameObject("Raccordo del custode sconfitto"); aftermath.transform.SetParent(root.transform, false);
            aftermath.transform.localPosition = actorObject.transform.localPosition;
            var aftermathBox = aftermath.AddComponent<BoxCollider>(); aftermathBox.isTrigger = true;
            aftermathBox.center = Vector3.up; aftermathBox.size = new Vector3(2f, 2f, 2f);
            aftermath.AddComponent<WorldDialogueTrigger>().Configure(victory, Conditions(StoryConditionKind.EncounterDefeated, MaintenanceEliteId));
            foreach (var asset in new ScriptableObject[] { approach, confirmation, victory, discharge, enemy, encounter, catalog }) EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the maintenance niche.");
            Debug.Log("Optional maintenance elite added without changing mandatory encounters, Node, Dam or exit.");
        }
        public static readonly string[] PatrolTutorialLines = {
            "Controlla chi riceverà l'effetto prima di confermare. Gli attacchi e i comandi di supporto non hanno gli stessi bersagli.",
            "Con Consiglio del Re Caduto, Jonah può sostenere Kaelo invece di attaccare. Costa 25 Energia e non è una cura. Puoi anche scegliere un'altra azione.",
            "ATK e VEL dell'alleato +20% per 2 round; prossima tecnica -10 Energia. Non puoi scegliere Jonah come bersaglio.",
            "Controlla la previsione delle azioni: scegliere Consiglio non garantisce che Jonah agisca prima di Kaelo.",
            "Il Regolatore ha scelto Valvola Chiusa. La protezione entrerà in effetto quando eseguirà il comando.",
            "Il Regolatore è in difesa: i danni che riceve sono ridotti fino alla sua prossima azione."
        };
        public static readonly string[] IntroductionLines = {
            "Mi chiamo Jonah.", "Kaelo.", "C'è un passaggio più avanti.", "Porta fuori?",
            "Non subito. Prima dobbiamo attraversare le Vene.", "Le conosci?",
            "Abbastanza da trovare l'uscita. Se i passaggi sono ancora aperti.",
            "Se incontriamo altre guardie, non sarai solo.", "Sai combattere?",
            "Sì. E preferirei farlo in due.", "Indicami la strada."
        };
        public static readonly string[] IntroductionMessages = {
            "Jonah si unisce al gruppo. In combattimento sceglierai anche le sue azioni.",
            "Consiglio del Re Caduto sostiene un alleato diverso da Jonah. Costo: 25 Energia."
        };

        public static DialogueSpeakerProfile GetOrCreateUnknownProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(UnknownProfilePath);
            if (profile != null) return profile;
            profile = ScriptableObject.CreateInstance<DialogueSpeakerProfile>();
            profile.Configure("jonah_unintroduced", false, Text("gf01.speaker.unintroduced", "Sconosciuto"));
            AssetDatabase.CreateAsset(profile, UnknownProfilePath);
            return profile;
        }

        public static DialogueAsset ConfigureIntroduction(DialogueAsset dialogue,
            DialogueSpeakerProfile kaelo, DialogueSpeakerProfile jonah, DialogueSpeakerProfile unknown)
        {
            if (dialogue == null || kaelo == null || jonah == null || unknown == null)
                throw new InvalidOperationException("The C1 introduction requires the existing dialogue and three speaker references.");
            var nodes = new List<DialogueNodeData>();
            for (int i = 0; i < IntroductionLines.Length; i++)
            {
                bool kaeloSpeaking = i == 1 || i == 3 || i == 5 || i == 8 || i == 10;
                nodes.Add(new DialogueNodeData {
                    nodeId = "TXT_ND_C1_006_" + (i + 1).ToString("00"), type = DialogueNodeType.Line,
                    speaker = i == 0 ? unknown : kaeloSpeaking ? kaelo : jonah,
                    text = Text("TXT_ND_C1_006_" + (i + 1).ToString("00"), IntroductionLines[i]),
                    nextNodeId = i + 1 == IntroductionLines.Length ? "end" : "TXT_ND_C1_006_" + (i + 2).ToString("00"),
                    autoAdvanceDelay = 2.2f
                });
            }
            nodes.Add(new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End,
                events = new List<DialogueEventData> {
                    new DialogueEventData { eventId = "gf01.jonah_joined.flag", type = DialogueEventType.UnlockFlag,
                        key = GameProgressFlags.JonahJoined },
                    new DialogueEventData { eventId = "gf01.jonah_joined.party", type = DialogueEventType.RecruitPartyMember,
                        key = "jonah", amount = 1 }
                } });
            dialogue.Configure(ChapterOneContentBuilder.JonahIntroductionDialogueId,
                DialoguePresentationMode.Standard, kaelo, null, nodes[0].nodeId, nodes);
            dialogue.ConfigureCompletionMessages(IntroductionMessages.Select((line, index) =>
                Text("TXT_ND_C1_006_UI_" + (index + 1).ToString("00"), line)).ToArray());
            EditorUtility.SetDirty(dialogue);
            return dialogue;
        }

        // Narrow patch, intentionally not a scene or catalogue rebuild.
        public static void ApplyIntroductionInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Apply this patch in the isolated verification project.");
            ConfigureIntroduction(AssetDatabase.LoadAssetAtPath<DialogueAsset>(IntroductionPath),
                AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Kaelo.asset"),
                AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Jonah.asset"),
                GetOrCreateUnknownProfile());
            for (int i = 0; i < IntroductionLines.Length; i++)
                AddText("TXT_ND_C1_006_" + (i + 1).ToString("00"), IntroductionLines[i]);
            for (int i = 0; i < IntroductionMessages.Length; i++)
                AddText("TXT_ND_C1_006_UI_" + (i + 1).ToString("00"), IntroductionMessages[i]);
            AddText("gf01.speaker.unintroduced", "Sconosciuto");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var npc = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<NpcDialogueInteractable>(true))
                .Single(actor => actor.DefaultDialogue.ConversationId == ChapterOneContentBuilder.JonahIntroductionDialogueId);
            var prompt = new LocalizedDialogueText();
            prompt.Configure("dialogue.prompt.talk", "Talk", "Parla", "UI_Dialogue");
            npc.Configure(npc.DefaultDialogue, npc.InteractionTransform, prompt);
            EditorUtility.SetDirty(npc);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Veins NPC prompt.");
            AssetDatabase.SaveAssets();
            Debug.Log("C1 Jonah introduction patched without rebuilding scenes or changing party definitions.");
        }

        private static LocalizedDialogueText Text(string key, string line)
        {
            var text = new LocalizedDialogueText();
            text.Configure(key, line, line);
            return text;
        }

        public static void ApplyReturnShortcutAndCheckpointInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var world = nodes.Single(node => node.name == "Veins Greybox");
            if (world.Find("Posto di blocco") != null) throw new InvalidOperationException("Inspect the existing checkpoint; do not rebuild it.");
            var state = nodes.Select(node => node.GetComponent<ExplorationStateSaveComponent>()).Single(value => value != null);
            var combat = nodes.Select(node => node.GetComponent<CombatController>()).Single(value => value != null);
            var shortcut = nodes.Select(node => node.GetComponent<WorldShortcutInteractable>()).Single(value => value != null && value.ShortcutId == ReturnShortcutId);
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Kaelo.asset");
            var jonah = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Jonah.asset");
            var guard = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/ConcordGuard.asset");
            var discovery = CreateConversation("ReturnGearApproach", "gf01_return_gear_approach",
                new[] { "TXT_ND_C1_011_EXP_01", "TXT_ND_C1_011_EXP_02" },
                new[] { "Questo torna al passaggio di prima.", "E il comando è da questa parte." }, new[] { kaelo, jonah });
            var opened = CreateConversation("ReturnGearOpened", "gf01_return_gear_opened",
                new[] { "TXT_ND_C1_011_04", "TXT_ND_C1_011_05" },
                new[] { "Se dobbiamo tornare, passiamo di qui.", "Una buona notizia. Cominciavano a mancarmi." }, new[] { kaelo, jonah });
            const string openLine = "La paratia è bloccata aperta dal fermo. Il passaggio è percorribile in entrambe le direzioni.";
            opened.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_011_UI_07", openLine) });
            AddText("TXT_ND_C1_011_UI_07", openLine);
            var blockadeDialogue = CreateConversation("CheckpointApproach", "gf01_veins_checkpoint_approach",
                new[] { "TXT_ND_C1_012_01", "TXT_ND_C1_012_02", "TXT_ND_C1_012_03" },
                new[] { "Abbiamo ordine di riportarvi vivi.", "Dillo anche al tuo compagno.", "Lasciateci passare." }, new[] { guard, jonah, kaelo });
            var stone = world.Find("Western Vein Wall").GetComponent<Renderer>().sharedMaterial;
            var bronze = world.Find("Final Dam").GetComponent<Renderer>().sharedMaterial;
            var galleryDone = Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, GalleryId);

            // Open two apertures in the existing eastern wall; leave all other rooms untouched.
            var wall = world.Find("Eastern Vein Wall");
            var wallPosition = wall.localPosition; var wallScale = wall.localScale;
            wall.localPosition = new Vector3(wallPosition.x, wallPosition.y, -12.5f);
            wall.localScale = new Vector3(wallScale.x, wallScale.y, 23f);
            Box(world, "Eastern wall between shortcut entrances", new Vector3(wallPosition.x, wallPosition.y, 4.2f), new Vector3(wallScale.x, wallScale.y, 6.4f), stone);
            Box(world, "Eastern wall beyond shortcut", new Vector3(wallPosition.x, wallPosition.y, 16.7f), new Vector3(wallScale.x, wallScale.y, 14.6f), stone);
            var wing = new GameObject("Ingranaggio di Ritorno"); wing.transform.SetParent(world, false);
            Box(wing.transform, "Pavimento del ritorno", new Vector3(9f, -0.2f, 3.7f), new Vector3(4f, 0.4f, 11.4f), stone);
            Box(wing.transform, "Parete esterna", new Vector3(11f, 1.5f, 3.7f), new Vector3(0.3f, 3f, 11.4f), stone);
            foreach (float z in new[] { -2f, 9.4f }) Box(wing.transform, "Fine del corridoio " + z, new Vector3(9f, 1.5f, z), new Vector3(4f, 3f, 0.3f), stone);
            shortcut.transform.SetParent(wing.transform, false); shortcut.transform.localPosition = new Vector3(9f, 0f, 5f);
            var locked = shortcut.transform.Find("Locked Shortcut").gameObject;
            var slab = locked.transform.Find("Gate"); slab.localPosition = new Vector3(0f, 1.3f, 0f); slab.localScale = new Vector3(4f, 2.6f, 0.35f);
            var lever = shortcut.transform.Find("Lever"); lever.localPosition = new Vector3(0f, 0.8f, 2.1f);
            lever.localScale = new Vector3(0.4f, 0.8f, 0.4f);
            var trigger = lever.GetComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = new Vector3(2f, 2f, 2f);
            var threshold = shortcut.transform.Find("Opened Shortcut").gameObject;
            threshold.transform.Find("Threshold").localScale = new Vector3(4f, 0.08f, 0.7f);
            shortcut.Configure(ReturnShortcutId, WorldText("gf01.return.name", "Ingranaggio di Ritorno"), state, lever,
                locked, threshold, new[] { slab.GetComponent<Collider>() }, new Collider[] { trigger });
            shortcut.ConfigureAccess(galleryDone, WorldText("TXT_ND_C1_011_EXP_UI_01", "Aziona il verricello"),
                WorldText("TXT_ND_C1_011_UI_07", openLine),
                WorldText("TXT_ND_C1_011_UI_08", "La paratia è già aperta. Il verricello non richiede altri interventi."), opened, innerSideOnly: true);
            var approach = new GameObject("Ingresso interno del ritorno"); approach.transform.SetParent(wing.transform, false);
            approach.transform.localPosition = new Vector3(9f, 0f, 8.2f);
            var approachTrigger = approach.AddComponent<BoxCollider>(); approachTrigger.isTrigger = true;
            approachTrigger.center = Vector3.up; approachTrigger.size = new Vector3(3.2f, 2f, 0.6f);
            approach.AddComponent<WorldDialogueTrigger>().Configure(discovery, galleryDone);

            // The legacy Node remains downstream, retaining its identity until its own package.
            world.Find("The Three Currents").localPosition = new Vector3(0f, 0f, 16f);
            var encounter = ConfigureCheckpoint();
            var blockade = new GameObject("Posto di blocco"); blockade.transform.SetParent(world, false);
            blockade.transform.localPosition = new Vector3(0f, 0f, 11f);
            var visual = new GameObject("Guardie visibili"); visual.transform.SetParent(blockade.transform, false);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -1.2f : 1.2f;
                Box(visual.transform, i == 0 ? "Guardia con scudo" : "Guardia con asta", new Vector3(x, 0.9f, 0f), new Vector3(0.7f, 1.8f, 0.6f), bronze, false);
                Box(visual.transform, i == 0 ? "Scudo" : "Asta", new Vector3(x + 0.5f, 0.9f, -0.3f),
                    i == 0 ? new Vector3(0.6f, 1.1f, 0.15f) : new Vector3(0.12f, 2.3f, 0.12f), stone, false);
            }
            var contact = blockade.AddComponent<BoxCollider>(); contact.isTrigger = true; contact.center = new Vector3(0f, 1f, -0.3f); contact.size = new Vector3(13.5f, 2f, 0.6f);
            var safe = new GameObject("Lato sicuro del Posto di blocco"); safe.transform.SetParent(blockade.transform, false); safe.transform.localPosition = new Vector3(0f, 0f, -1.2f);
            var actor = blockade.AddComponent<WorldEncounterActor>(); actor.Configure(CheckpointId, encounter, WorldEncounterTriggerMode.Contact, true, state, combat, blockade.transform, visual.transform);
            actor.ConfigureAccess(galleryDone, blockadeDialogue, safe.transform);
            Gate(world, "Passaggio del Posto di blocco", 12f, Conditions(StoryConditionKind.EncounterDefeated, CheckpointId), bronze, "Le guardie bloccano il passaggio.");
            EditorUtility.SetDirty(shortcut); EditorUtility.SetDirty(opened);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the return shortcut and checkpoint.");
            Debug.Log("Return shortcut and mandatory checkpoint patched without rebuilding previous rooms.");
        }

        public static void ApplyThreeCurrentsInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var world = nodes.Single(node => node.name == "Veins Greybox");
            var root = world.Find("The Three Currents");
            if (root == null || root.GetComponent<WorldPuzzleController>() == null)
                throw new InvalidOperationException("Inspect the existing Node instead of rebuilding it.");
            var state = nodes.Select(node => node.GetComponent<ExplorationStateSaveComponent>()).Single(value => value != null);
            var puzzles = nodes.Select(node => node.GetComponent<PuzzleStateSaveComponent>()).Single(value => value != null);
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Kaelo.asset");
            var jonah = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Jonah.asset");
            var discovered = CreateConversation("ThreeCurrentsDiscovery", NodeDiscoveryId,
                new[] { "TXT_ND_C1_013_EXP_01", "TXT_ND_C1_013_EXP_02" },
                new[] { "C’è un corridoio dietro la parete. Aggira il tratto crollato.", "L’apertura è qui, sul fianco." }, new[] { kaelo, jonah });
            const string objective = "Segui il corridoio di servizio fino al collettore.";
            discovered.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_013_EXP_UI_01", objective) });
            AddText("TXT_ND_C1_013_EXP_UI_01", objective);
            const string feedback = "I sigilli si accendono lungo la galleria. Alcune paratie laterali si chiudono; il passaggio verso la Diga resta aperto.";
            var restored = CreateConversation("ThreeCurrentsRestored", "gf01_three_currents_restored",
                new[] { "TXT_ND_C1_013_FB_01", "TXT_ND_C1_013_04", "TXT_ND_C1_013_05", "TXT_ND_C1_013_06" },
                new[] { feedback, "Stanno chiudendo.", "I passaggi laterali. Quello davanti è ancora aperto.", "Andiamo." }, new[] { null, kaelo, jonah, kaelo });
            var stone = world.Find("Western Vein Wall").GetComponent<Renderer>().sharedMaterial;
            var bronze = world.Find("Final Dam").GetComponent<Renderer>().sharedMaterial;
            var light = world.Find("Light Channel 18").GetComponent<Renderer>().sharedMaterial;
            foreach (var mechanism in root.GetComponentsInChildren<PuzzleMechanismInteractable>(true))
            {
                foreach (var trigger in mechanism.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(trigger);
                mechanism.transform.Find("Channel Disc").localRotation = Quaternion.Euler(90f, 0f, 0f);
                mechanism.gameObject.name = "Regolatore fisso " + mechanism.transform.GetSiblingIndex();
                UnityEngine.Object.DestroyImmediate(mechanism);
            }
            UnityEngine.Object.DestroyImmediate(root.GetComponent<WorldPuzzleController>());
            root.name = "Nodo delle Tre Correnti";
            // Existing floor stays solid below the collapsed walkway; the side opening always exists.
            Box(root, "Rivestimento del corridoio", new Vector3(-3.8f, 1.2f, 0.2f), new Vector3(0.35f, 2.4f, 4.4f), stone);
            Box(root, "Passerella crollata", new Vector3(1.6f, 0.8f, 1.2f), new Vector3(9.7f, 1.6f, 0.7f), stone);
            var outline = new GameObject("Corridoio percepito"); outline.transform.SetParent(root, false);
            Box(outline.transform, "Continuita asciutta", new Vector3(-5.4f, 0.05f, 0.5f), new Vector3(0.12f, 0.05f, 6.2f), light, false);
            var done = Conditions(StoryConditionKind.PuzzleSolved, NodeId);
            var visible = new StoryConditionSet(); visible.Configure(StoryConditionMatchMode.Any,
                done.Conditions.Concat(Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, NodeDiscoveryId).Conditions).ToArray());
            var discoveryRequirements = Conditions(StoryConditionKind.EncounterDefeated, CheckpointId);
            var notSolved = new StoryCondition(); notSolved.Configure(StoryConditionKind.PuzzleSolved, NodeId, configuredNegate: true);
            discoveryRequirements.Configure(StoryConditionMatchMode.All, discoveryRequirements.Conditions.Concat(new[] { notSolved }).ToArray());
            Interaction(root, "Percezione del corridoio", new Vector3(-2.7f, 0f, -2.4f)).Configure(NodeDiscoveryId, true,
                WorldText("gf01.node.perception", "Percezione abissale — osserva oltre il rivestimento"),
                WorldText("TXT_ND_C1_013_EXP_UI_01", objective), discoveryRequirements, state, presentation: discovered);
            var corridorObserver = new GameObject("Stato del corridoio"); corridorObserver.transform.SetParent(root, false);
            corridorObserver.AddComponent<WorldMechanismPresentation>().Configure(visible, state, Array.Empty<MovingMechanismPart>(),
                visibleWhenOpen: new[] { outline }, legacyOwner: puzzles);
            var command = Interaction(root, "Comando del collettore", new Vector3(-5.4f, 0f, 2.6f));
            Box(command.transform, "Ruota centrale di servizio", new Vector3(0f, 0.8f, 0f), new Vector3(0.7f, 0.9f, 0.3f), bronze, false);
            command.Configure(NodeId, false, WorldText("TXT_ND_C1_013_EXP_UI_02", "Riapri il collettore"),
                WorldText("TXT_ND_C1_013_EXP_UI_03", "Il collettore è in servizio. Il flusso verso la Diga è stabile."), visible, state, presentation: restored);
            command.ConfigureLegacyPuzzleCompletion(NodeId, puzzles);
            var response = new GameObject("Risposta della rete"); response.transform.SetParent(root, false);
            for (int i = 0; i < 3; i++)
            {
                Box(response.transform, "Corrente stabilizzata " + (i + 1), new Vector3(-2f + i * 2f, 0.05f, 2.4f), new Vector3(0.2f, 0.08f, 2.2f), light, false);
                // Sealed recesses are unused branches, never the return/service corridor.
                Box(response.transform, "Paratia del ramo dismesso " + (i + 1), new Vector3(6.4f, 0.8f, -2f + i * 1.4f), new Vector3(0.15f, 1.6f, 0.6f), bronze, false);
            }
            var networkObserver = new GameObject("Stato del collettore"); networkObserver.transform.SetParent(root, false);
            networkObserver.AddComponent<WorldMechanismPresentation>().Configure(done, state, Array.Empty<MovingMechanismPart>(),
                visibleWhenClosed: new[] { root.Find("Closed Channel").gameObject },
                visibleWhenOpen: new[] { root.Find("Open Channel").gameObject, response }, legacyOwner: puzzles);

            // Do not let the old local controls start the exit before the separate Dam package.
            world.Find("Final Dam Controls").GetComponent<StorySequenceInteractable>().enabled = false;
            Gate(world, "Accesso al Presidio delle Bocche", 21f, Conditions(StoryConditionKind.EncounterDefeated, OutletGuardId),
                bronze, "Il Presidio delle Bocche blocca il passaggio.");
            var exit = AssetDatabase.LoadAssetAtPath<StorySequenceDefinition>("Assets/GameData/Story/Chapter01/Sequences/VeinsExit.asset");
            var exitData = new SerializedObject(exit); var requirements = exitData.FindProperty("prerequisites.conditions");
            requirements.InsertArrayElementAtIndex(requirements.arraySize);
            var requirement = requirements.GetArrayElementAtIndex(requirements.arraySize - 1);
            requirement.FindPropertyRelative("kind").enumValueIndex = (int)StoryConditionKind.EnvironmentalInteractionCompleted;
            requirement.FindPropertyRelative("key").stringValue = DamId.ToLowerInvariant();
            requirement.FindPropertyRelative("negate").boolValue = false; exitData.ApplyModifiedPropertiesWithoutUndo();
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>("Assets/GameData/Quests/Main/gf01_escape_from_atlantis.asset");
            var text = quest.Objectives.Single(value => value.ObjectiveId == "gf01_balance_flows").Description;
            const string instruction = "Raggiungi il collettore dal corridoio di servizio e riaprilo.";
            text.Configure("quest.objective.gf01_collector.description", instruction, instruction, "GameData");
            ChapterOneOpeningContentBuilder.AddText("GameData", text.EntryKey, instruction, instruction);
            EditorUtility.SetDirty(quest); EditorUtility.SetDirty(discovered); EditorUtility.SetDirty(restored);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Three Currents patch.");
            Debug.Log("Three Currents converted; legacy completion preserved, no route bypass to the Dam/exit.");
        }

        public static void ApplyOutletGuardInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var world = nodes.Single(node => node.name == "Veins Greybox");
            if (world.Find("Presidio delle Bocche") != null) throw new InvalidOperationException("Inspect the existing outlet guard; do not rebuild it.");
            var state = nodes.Select(node => node.GetComponent<ExplorationStateSaveComponent>()).Single(value => value != null);
            var combat = nodes.Select(node => node.GetComponent<CombatController>()).Single(value => value != null);
            var stone = world.Find("Western Vein Wall").GetComponent<Renderer>().sharedMaterial;
            var bronze = world.Find("Final Dam").GetComponent<Renderer>().sharedMaterial;
            // Extend only the downstream room; all established traversal coordinates remain intact.
            Box(world, "Pavimento delle Bocche", new Vector3(0f, -0.25f, 28f), new Vector3(14f, 0.5f, 8.2f), stone);
            foreach (float x in new[] { -7f, 7f })
                Box(world, "Parete delle Bocche " + x, new Vector3(x, 1.5f, 28f), new Vector3(0.3f, 3f, 8.2f), stone);
            world.Find("Accesso al Presidio delle Bocche").localPosition = new Vector3(0f, 0f, 27f);
            world.Find("Final Dam").localPosition = new Vector3(0f, 1.35f, 30f);
            world.Find("Final Dam Controls").localPosition = new Vector3(0f, 0f, 28.5f);
            var map = AssetDatabase.LoadAssetAtPath<DiviniumShardana.Mapping.MapAreaDefinition>("Assets/Mapping/Story/Chapter01/MapArea_Chapter01_Veins.asset");
            var mapData = new SerializedObject(map);
            mapData.FindProperty("worldBounds").boundsValue = new Bounds(new Vector3(0f, 0f, 4f), new Vector3(20f, 8f, 56f));
            mapData.ApplyModifiedPropertiesWithoutUndo();
            var encounter = ConfigureOutletGuard();
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Kaelo.asset");
            var jonah = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Jonah.asset");
            var approach = CreateConversation("OutletGuardApproach", "gf01_outlet_guard_approach",
                new[] { "TXT_ND_C1_014_01", "TXT_ND_C1_014_02", "TXT_ND_C1_014_03" },
                new[] { "Altri due?", "E nessuno dei due ha l'aria di volersi spostare.", "Restami vicino." }, new[] { kaelo, jonah, kaelo });
            var root = new GameObject("Presidio delle Bocche"); root.transform.SetParent(world, false);
            root.transform.localPosition = new Vector3(0f, 0f, 25f);
            var visual = new GameObject("Costrutti visibili"); visual.transform.SetParent(root.transform, false);
            Box(visual.transform, "Regolatore di Pressione", new Vector3(-1.3f, 0.9f, 0f), new Vector3(1f, 1.8f, 0.8f), bronze, false);
            Box(visual.transform, "Pulsatore delle Vene", new Vector3(1.3f, 0.75f, 0f), new Vector3(0.8f, 1.5f, 0.8f), stone, false);
            var contact = root.AddComponent<BoxCollider>(); contact.isTrigger = true;
            contact.center = new Vector3(0f, 1f, -0.3f); contact.size = new Vector3(13.5f, 2f, 0.6f);
            var safe = new GameObject("Lato sicuro delle Bocche"); safe.transform.SetParent(root.transform, false);
            safe.transform.localPosition = new Vector3(0f, 0f, -1.5f);
            var actor = root.AddComponent<WorldEncounterActor>();
            actor.Configure(OutletGuardId, encounter, WorldEncounterTriggerMode.Contact, true, state, combat, root.transform, visual.transform);
            actor.ConfigureAccess(Conditions(StoryConditionKind.PuzzleSolved, NodeId), approach, safe.transform);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the outlet guard patch.");
            Debug.Log("Outlet guard added before the separate Dam, previous traversal preserved.");
        }

        public static void ApplyDamInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var world = nodes.Single(node => node.name == "Veins Greybox");
            var controls = world.Find("Final Dam Controls");
            if (controls.GetComponent<ContextualWorldInteractable>() != null || world.Find("Diga delle Bocche") != null)
                throw new InvalidOperationException("Inspect the existing Dam instead of rebuilding it.");
            var state = nodes.Select(node => node.GetComponent<ExplorationStateSaveComponent>()).Single(value => value != null);
            var returnGate = new SerializedObject(world.Find("Accesso al Presidio delle Bocche").GetComponent<StoryRouteGateInteractable>());
            returnGate.FindProperty("allowReturnFromBlockedSide").boolValue = true;
            returnGate.ApplyModifiedPropertiesWithoutUndo();
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Kaelo.asset");
            var jonah = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Jonah.asset");
            var approach = CreateConversation("DamApproach", "gf01_dam_approach",
                new[] { "TXT_ND_C1_015_01", "TXT_ND_C1_015_02", "TXT_ND_C1_015_03" },
                new[] { "Quanto manca?", "Oltre queste paratie c'è l'esterno.", "Apriamole." }, new[] { kaelo, jonah, kaelo });
            var opened = CreateConversation("DamOpened", "gf01_dam_opened",
                new[] { "TXT_ND_C1_015_04", "TXT_ND_C1_015_05" },
                new[] { "Ecco. Niente salti, questa volta.", "Meglio così." }, new[] { jonah, kaelo });
            var stone = world.Find("Western Vein Wall").GetComponent<Renderer>().sharedMaterial;
            var bronze = world.Find("Final Dam").GetComponent<Renderer>().sharedMaterial;
            var root = new GameObject("Diga delle Bocche"); root.transform.SetParent(world, false);
            var movingParts = new List<MovingMechanismPart>();
            var support = Box(root.transform, "Sostegno automatico", new Vector3(-4.4f, 1.2f, 29.7f), new Vector3(0.45f, 2.4f, 0.45f), bronze, false);
            var balance = Box(root.transform, "Compensazione automatica", new Vector3(4.4f, 1.2f, 29.7f), new Vector3(0.45f, 2.4f, 0.45f), bronze, false);
            var lockBar = Box(root.transform, "Interblocco automatico", new Vector3(0f, 2.65f, 29.7f), new Vector3(9f, 0.15f, 0.2f), bronze, false);
            foreach (var part in new[] { support, balance, lockBar })
                movingParts.Add(new MovingMechanismPart { transform = part.transform, closedPosition = part.transform.localPosition,
                    openPosition = part.transform.localPosition + Vector3.up * 0.5f, delay = movingParts.Count * 0.3f });
            var dam = world.Find("Final Dam");
            movingParts.Add(new MovingMechanismPart { transform = dam, closedPosition = dam.localPosition,
                openPosition = dam.localPosition + Vector3.up * 3f, delay = 0.9f, blocker = dam.GetComponent<Collider>() });
            var daylight = new GameObject("Luce esterna delle Bocche"); daylight.transform.SetParent(root.transform, false);
            daylight.transform.localPosition = new Vector3(0f, 2f, 31f);
            var light = daylight.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.85f, 0.62f);
            light.intensity = 2f; light.range = 10f; light.shadows = LightShadows.None;
            var done = Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, DamId);
            var presentation = root.AddComponent<WorldMechanismPresentation>();
            presentation.Configure(done, state, movingParts.ToArray(), visibleWhenOpen: new[] { daylight }, blockDuringAnimation: true);
            // Safe staging edge until the separate exterior threshold/exit package replaces it.
            Box(root.transform, "Limite temporaneo della soglia esterna", new Vector3(0f, 1.25f, 32f), new Vector3(13.5f, 2.5f, 0.2f), stone);
            var requirements = new StoryConditionSet(); requirements.Configure(StoryConditionMatchMode.All,
                Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, FirstBattitoId).Conditions
                .Concat(Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, GalleryId).Conditions)
                .Concat(Conditions(StoryConditionKind.PuzzleSolved, NodeId).Conditions)
                .Concat(Conditions(StoryConditionKind.EncounterDefeated, OutletGuardId).Conditions).ToArray());
            controls.GetComponent<StorySequenceInteractable>().enabled = false;
            controls.localPosition = new Vector3(0f, 0f, 29.15f);
            var command = controls.gameObject.AddComponent<ContextualWorldInteractable>();
            command.Configure(DamId, false, WorldText("TXT_ND_C1_015_EXP_UI_01", "Apri le Bocche"),
                WorldText("TXT_ND_C1_015_UI_07", "Le Bocche sono aperte. Il passaggio verso l'esterno è percorribile."),
                requirements, state, presentation: opened);
            command.ConfigureRetainedCompletion(presentation,
                WorldText("TXT_ND_C1_015_UI_08", "Salvataggio non riuscito. Le Bocche sono aperte; puoi restare nella sala e riprovare a salvare."),
                new[] {
                    WorldText("gf01.dam.missing.first", "Manca il collegamento dei Canali del Primo Battito. Torna al comando di riarmo."),
                    WorldText("gf01.dam.missing.gallery", "Le paratie della Galleria delle Pressioni non sono ancora ripristinate."),
                    WorldText("gf01.dam.missing.node", "Il collettore del Nodo delle Tre Correnti non è ancora in servizio."),
                    WorldText("gf01.dam.missing.guard", "Il Presidio delle Bocche blocca ancora il passaggio.") });
            var approachRoot = new GameObject("Avvicinamento alla Diga"); approachRoot.transform.SetParent(root.transform, false);
            approachRoot.transform.localPosition = new Vector3(0f, 0f, 28.9f);
            var trigger = approachRoot.AddComponent<BoxCollider>(); trigger.isTrigger = true;
            trigger.center = Vector3.up; trigger.size = new Vector3(13f, 2f, 0.2f);
            var notOpen = new StoryCondition(); notOpen.Configure(StoryConditionKind.EnvironmentalInteractionCompleted, DamId, configuredNegate: true);
            var approachRequirements = new StoryConditionSet(); approachRequirements.Configure(StoryConditionMatchMode.All,
                Conditions(StoryConditionKind.EncounterDefeated, OutletGuardId).Conditions.Concat(new[] { notOpen }).ToArray());
            approachRoot.AddComponent<WorldDialogueTrigger>().Configure(approach, approachRequirements);
            var quest = AssetDatabase.LoadAssetAtPath<QuestDefinition>("Assets/GameData/Quests/Main/gf01_escape_from_atlantis.asset");
            var questData = new SerializedObject(quest); var objectives = questData.FindProperty("objectives");
            int index = quest.Objectives.ToList().FindIndex(value => value.ObjectiveId == "gf01_leave_veins");
            objectives.InsertArrayElementAtIndex(index); var objective = objectives.GetArrayElementAtIndex(index);
            objective.FindPropertyRelative("objectiveId").stringValue = "gf01_open_bocche";
            objective.FindPropertyRelative("objectiveKind").enumValueIndex = (int)QuestObjectiveKind.Interaction;
            objective.FindPropertyRelative("targetId").stringValue = DamId.ToLowerInvariant();
            objective.FindPropertyRelative("requiredAmount").intValue = 1;
            objective.FindPropertyRelative("mapMarkerId").stringValue = "";
            var description = objective.FindPropertyRelative("description");
            description.FindPropertyRelative("entryKey").stringValue = "quest.objective.gf01_open_bocche.description";
            const string instruction = "Apri le Bocche dal comando della Diga.";
            description.FindPropertyRelative("englishFallback").stringValue = instruction;
            description.FindPropertyRelative("italianFallback").stringValue = instruction;
            questData.ApplyModifiedPropertiesWithoutUndo();
            ChapterOneOpeningContentBuilder.AddText("GameData", "quest.objective.gf01_open_bocche.description", instruction, instruction);
            EditorUtility.SetDirty(quest); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Dam patch.");
            Debug.Log("Dam added: one command, retained session completion on save failure; exterior exit/grant/logo remain separate.");
        }

        private static EncounterDefinition ConfigureOutletGuard()
        {
            var redistribution = LoadOrCreate<TechniqueDefinition>("Assets/GameData/Combat/Techniques/c1_outlet_redistribution.asset");
            var protection = new TechniqueEffectProfile();
            protection.Configure(TechniqueEffectKind.ApplyStatus, TechniqueEffectRecipient.ActionTargets, configuredDurationRounds: 2,
                configuredStatus: AssetDatabase.LoadAssetAtPath<StatusDefinition>("Assets/GameData/Combat/Statuses/protected.asset"));
            redistribution.Configure("c1.outlet_redistribution", "Ridistribuzione", "Ridistribuzione", "Protegge il Pulsatore per 2 round, una volta per battaglia.",
                "Protegge il Pulsatore per 2 round, una volta per battaglia.", 1, 25, 0, TechniqueTarget.SingleAlly, Array.Empty<TechniqueHitProfile>(),
                new[] { protection }, configuredAllowSelfTarget: false, configuredOncePerBattle: true);
            var discharge = LoadOrCreate<TechniqueDefinition>("Assets/GameData/Combat/Techniques/c1_outlet_discharge.asset");
            var chargedHit = new TechniqueHitProfile(); chargedHit.Configure(CombatScalingStat.Technique, DamageType.Angelic, 1.4f, 100);
            discharge.Configure("c1.outlet_discharge", "Scarica", "Scarica", "Prepara una Scarica sul bersaglio e la rilascia nel round successivo.",
                "Prepara una Scarica sul bersaglio e la rilascia nel round successivo.", 1, 25, 0, TechniqueTarget.SingleEnemy, new[] { chargedHit }, configuredOncePerBattle: true);
            discharge.ConfigurePreparation(true, criticalAllowed: false);
            var impulse = LoadOrCreate<TechniqueDefinition>("Assets/GameData/Combat/Techniques/c1_outlet_pressure_impulse.asset");
            var areaHit = new TechniqueHitProfile(); areaHit.Configure(CombatScalingStat.Technique, DamageType.Angelic, 0.6f, 100);
            var slow = new TechniqueEffectProfile(); slow.Configure(TechniqueEffectKind.ApplyStatus, TechniqueEffectRecipient.ActionTargets,
                configuredDurationRounds: 1, configuredStatus: AssetDatabase.LoadAssetAtPath<StatusDefinition>("Assets/GameData/Combat/Statuses/slowed.asset"), configuredRequiresSuccessfulHit: true);
            impulse.Configure("c1.outlet_pressure_impulse", "Impulso di Pressione", "Impulso di Pressione", "Colpisce il gruppo e rallenta per 1 round chi viene colpito. Una volta per battaglia.",
                "Colpisce il gruppo e rallenta per 1 round chi viene colpito. Una volta per battaglia.", 1, 25, 0, TechniqueTarget.AllEnemies, new[] { areaHit }, new[] { slow }, configuredOncePerBattle: true);
            var regulator = LoadOrCreate<EnemyDefinition>("Assets/GameData/Combat/Enemies/pressure_regulator_c1_outlet.asset");
            regulator.Configure("pressure_regulator_c1_outlet", "Regolatore di Pressione", "Regolatore di Pressione", "Costrutto", "Costrutto", "Presidio delle Bocche.", "Presidio delle Bocche.", 3,
                CombatantNature.Construct, DamageType.Angelic, DamageType.Angelic, 0.03f,
                new CombatStatBlock { maxHealth = 110, attack = 18, defense = 24, technique = 18, speed = 12, accuracy = 99, evasion = 2 },
                EnemyAiProfile.OutletRegulator, new[] { redistribution }, 50, 17);
            var pulsator = LoadOrCreate<EnemyDefinition>("Assets/GameData/Combat/Enemies/vein_pulsator_c1_outlet.asset");
            pulsator.Configure("vein_pulsator_c1_outlet", "Pulsatore delle Vene", "Pulsatore delle Vene", "Costrutto", "Costrutto", "Presidio delle Bocche.", "Presidio delle Bocche.", 3,
                CombatantNature.Construct, DamageType.Angelic, DamageType.Angelic, 0.03f,
                new CombatStatBlock { maxHealth = 90, attack = 17, defense = 14, technique = 22, speed = 18, accuracy = 99, evasion = 6 },
                EnemyAiProfile.OutletPulsator, new[] { discharge, impulse }, 50, 17);
            var entries = new[] { new EncounterEnemyEntry(), new EncounterEnemyEntry() }; entries[0].Configure(regulator, 1); entries[1].Configure(pulsator, 1);
            var bandage = new EncounterItemReward(); bandage.Configure("linen_bandage", 1);
            var encounter = LoadOrCreate<EncounterDefinition>(OutletGuardPath);
            encounter.Configure(OutletGuardId, "Presidio delle Bocche", "Presidio delle Bocche", "Due costrutti sorvegliano l'accesso alla Diga.", "Due costrutti sorvegliano l'accesso alla Diga.",
                "", "", entries, true, 0.75f, new[] { bandage }, 1403);
            encounter.ConfigurePresentation(new[] { "kaelo", "jonah" }, CombatText("gf01.outlet.party", "Il Presidio delle Bocche richiede Kaelo e Jonah nel gruppo attivo."), new EncounterTutorialHints {
                protectedApplied = CombatText("TXT_ND_C1_014_UI_01", "Pulsatore delle Vene: Protetto per 2 round. Il KO del Regolatore non rimuove la protezione."),
                chargePrepared = CombatText("TXT_ND_C1_014_UI_02", "Scarica preparata su {0}. Rilascio previsto nel prossimo round."),
                chargeAdvice = CombatText("TXT_ND_C1_014_UI_03", "Puoi colpire il Pulsatore anche se è Protetto. Il bersaglio della Scarica può usare Difendi o Schiva. Abbattere il Regolatore non annulla la carica."),
                chargeCancelled = CombatText("TXT_ND_C1_014_UI_04", "Scarica annullata."),
                eyeAdvice = CombatText("TXT_ND_C1_014_UI_05", "Occhio non rimuove Protetto né interrompe la carica. Il prossimo attacco di Kaelo contro il bersaglio marcato non mancherà."),
                slowedApplied = CombatText("TXT_ND_C1_014_UI_06", "{0}: Rallentato per 1 round.")
            });
            var catalog = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            catalog.Configure(catalog.Statuses, catalog.Enemies.Concat(new[] { regulator, pulsator }).Distinct().ToArray(), catalog.Encounters.Concat(new[] { encounter }).Distinct().ToArray());
            foreach (var asset in new ScriptableObject[] { redistribution, discharge, impulse, regulator, pulsator, encounter, catalog }) EditorUtility.SetDirty(asset);
            foreach (var text in new[] { redistribution.DisplayName, redistribution.Description, discharge.DisplayName, discharge.Description, impulse.DisplayName, impulse.Description,
                regulator.DisplayName, regulator.ArchetypeName, regulator.Description, pulsator.DisplayName, pulsator.ArchetypeName, pulsator.Description, encounter.DisplayName, encounter.Description })
                ChapterOneOpeningContentBuilder.AddText("GameData", text.EntryKey, text.EnglishFallback, text.ItalianFallback);
            return encounter;
        }

        private static EncounterDefinition ConfigureCheckpoint()
        {
            var lunge = LoadOrCreate<TechniqueDefinition>("Assets/GameData/Combat/Techniques/c1_checkpoint_lunge.asset");
            var hit = new TechniqueHitProfile(); hit.Configure(CombatScalingStat.Attack, DamageType.Physical, 1.5f, 100);
            lunge.Configure("c1.checkpoint_lunge", "Affondo di arresto", "Affondo di arresto", "Prepara un affondo sul bersaglio e lo rilascia nel round successivo.",
                "Prepara un affondo sul bersaglio e lo rilascia nel round successivo.", 1, 25, 0, TechniqueTarget.SingleEnemy, new[] { hit }, configuredOncePerBattle: true);
            lunge.ConfigurePreparation(true, criticalAllowed: false);
            var shield = LoadOrCreate<EnemyDefinition>("Assets/GameData/Combat/Enemies/concord_guard_c1_shield.asset");
            var pole = LoadOrCreate<EnemyDefinition>("Assets/GameData/Combat/Enemies/concord_guard_c1_pole.asset");
            shield.Configure("concord_guard_c1_shield", "Guardia con scudo", "Guardia con scudo", "Guardia", "Guardia", "Presidio delle Vene.", "Presidio delle Vene.", 2,
                CombatantNature.Biological, DamageType.Physical, DamageType.Physical, 0.03f,
                new CombatStatBlock { maxHealth = 90, attack = 17, defense = 18, technique = 10, speed = 13, accuracy = 96, evasion = 2 },
                EnemyAiProfile.CheckpointShield, Array.Empty<TechniqueDefinition>(), 40, 13);
            pole.Configure("concord_guard_c1_pole", "Guardia con asta", "Guardia con asta", "Guardia", "Guardia", "Presidio delle Vene.", "Presidio delle Vene.", 2,
                CombatantNature.Biological, DamageType.Physical, DamageType.Physical, 0.03f,
                new CombatStatBlock { maxHealth = 78, attack = 19, defense = 12, technique = 10, speed = 18, accuracy = 96, evasion = 5 },
                EnemyAiProfile.CheckpointPole, new[] { lunge }, 40, 13);
            var entries = new[] { new EncounterEnemyEntry(), new EncounterEnemyEntry() }; entries[0].Configure(shield, 1); entries[1].Configure(pole, 1);
            var reward = new EncounterItemReward(); reward.Configure("linen_bandage", 1);
            var encounter = LoadOrCreate<EncounterDefinition>(CheckpointPath);
            encounter.Configure(CheckpointId, "Posto di blocco", "Posto di blocco", "Le guardie presidiano il passaggio.", "Le guardie presidiano il passaggio.", "", "", entries, true, 0.75f, new[] { reward }, 1202);
            var hints = new EncounterTutorialHints {
                chargePrepared = CombatText("TXT_ND_C1_012_UI_01", "Affondo di arresto preparato su {0}. Rilascio previsto nel prossimo round."),
                chargeAdvice = CombatText("TXT_ND_C1_012_UI_02", "Il bersaglio dell'Affondo può usare Difendi o Schiva. Puoi anche mettere KO la guardia con asta prima del rilascio. Controlla l'ordine delle azioni."),
                chargeCancelled = CombatText("TXT_ND_C1_012_UI_03", "Affondo di arresto annullato.")
            };
            encounter.ConfigurePresentation(new[] { "kaelo", "jonah" }, CombatText("gf01.checkpoint.party", "Il Posto di blocco richiede Kaelo e Jonah nel gruppo attivo."), hints);
            var catalog = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            catalog.Configure(catalog.Statuses, catalog.Enemies.Concat(new[] { shield, pole }).Distinct().ToArray(),
                catalog.Encounters.Concat(new[] { encounter }).Distinct().ToArray());
            foreach (var asset in new ScriptableObject[] { lunge, shield, pole, encounter, catalog }) EditorUtility.SetDirty(asset);
            foreach (var text in new[] { lunge.DisplayName, lunge.Description, shield.DisplayName, shield.ArchetypeName, shield.Description,
                pole.DisplayName, pole.ArchetypeName, pole.Description, encounter.DisplayName, encounter.Description })
                ChapterOneOpeningContentBuilder.AddText("GameData", text.EntryKey, text.EnglishFallback, text.ItalianFallback);
            return encounter;
        }

        private static LocalizedGameText CombatText(string key, string line)
        {
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", key, line, line);
            var text = new LocalizedGameText(); text.Configure(key, line, line, "UI_Combat"); return text;
        }

        public static void ApplyBuriedOutletAndGalleryInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var transforms = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var world = transforms.Single(node => node.name == "Veins Greybox");
            if (world.Find("Sfogo Sepolto") != null || world.Find("Galleria delle Pressioni") != null)
                throw new InvalidOperationException("Inspect the existing rooms; do not rebuild them.");
            var state = transforms.Select(node => node.GetComponent<ExplorationStateSaveComponent>()).Single(value => value != null);
            var pickup = transforms.Select(node => node.GetComponent<WorldPickupInteractable>()).Single(value => value != null && value.PickupId == CorePickupId);
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Kaelo.asset");
            var jonah = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Jonah.asset");
            var submerged = CreateConversation("BuriedReserveDiscovery", "gf01_buried_reserve_discovery",
                new[] { "TXT_ND_C1_009_01", "TXT_ND_C1_009_02", "TXT_ND_C1_009_03", "TXT_ND_C1_009_04" },
                new[] { "C'è qualcosa sotto l'acqua.", "Riesci a capire cosa?", "Un vano, chiuso da un pannello.", "Allora vale la pena dare un'occhiata." },
                new[] { kaelo, jonah, kaelo, jonah });
            var panelDialogue = CreateConversation("BuriedReservePanel", "gf01_buried_reserve_panel",
                new[] { "TXT_ND_C1_009_05" }, new[] { "Il pannello è libero." }, new[] { kaelo });
            var itemDialogue = LoadOrCreate<DialogueAsset>(DialogueFolder + "Data/BuriedReserveContents.asset");
            itemDialogue.Configure("gf01_buried_reserve_contents", DialoguePresentationMode.Standard, kaelo, null, "end",
                new List<DialogueNodeData> { new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End } });
            const string effect = "In combattimento, ripristina 60 Energia di un personaggio, senza superarne il massimo. Si usa dalla Borsa.";
            itemDialogue.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_009_UI_04", effect) });
            AddText("TXT_ND_C1_009_UI_04", effect);
            EditorUtility.SetDirty(itemDialogue);
            var approach = CreateConversation("PressureGalleryApproach", "gf01_pressure_gallery_approach",
                new[] { "TXT_ND_C1_010_EXP_01", "TXT_ND_C1_010_EXP_02" },
                new[] { "Da questa parte si passa.", "Il comando è in fondo alla passerella." }, new[] { kaelo, jonah });
            const string objective = "Raggiungi il comando di servizio.";
            approach.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_010_EXP_UI_01", objective) });
            AddText("TXT_ND_C1_010_EXP_UI_01", objective);
            var restored = CreateConversation("PressureGalleryRestored", "gf01_pressure_gallery_restored",
                new[] { "TXT_ND_C1_010_04", "TXT_ND_C1_010_05" },
                new[] { "Questa volta niente segnalazioni?", "No. Qui si aprono soltanto le paratie." }, new[] { kaelo, jonah });
            const string result = "I pistoni restano agganciati alle staffe. Entrambe le paratie sono aperte.";
            restored.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_010_UI_12", result) });
            AddText("TXT_ND_C1_010_UI_12", result);
            var stone = world.Find("Western Vein Wall").GetComponent<Renderer>().sharedMaterial;
            var bronze = world.Find("Final Dam").GetComponent<Renderer>().sharedMaterial;
            var waterMaterial = world.Find("Water Membrane 0").GetComponent<Renderer>().sharedMaterial;
            var afterPatrol = Conditions(StoryConditionKind.EncounterDefeated, "gf01_veins_patrol");
            var drained = Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, DrainId);
            var panelOpen = Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, ReservePanelId);

            var outlet = new GameObject("Sfogo Sepolto"); outlet.transform.SetParent(world, false);
            var basin = Box(outlet.transform, "Vasca piena", new Vector3(-5.1f, 0.25f, -2.2f), new Vector3(2.6f, 0.5f, 2.4f), waterMaterial);
            // Keep the state observer active while its water visual is hidden.
            var waterObserver = new GameObject("Stato della vasca"); waterObserver.transform.SetParent(outlet.transform, false);
            waterObserver.AddComponent<WorldMechanismPresentation>().Configure(drained, state,
                Array.Empty<MovingMechanismPart>(), visibleWhenClosed: new[] { basin });
            var outline = new GameObject("Riserva percepita"); outline.transform.SetParent(outlet.transform, false);
            Box(outline.transform, "Contorno del pannello", new Vector3(-5.1f, 0.52f, -2.2f), new Vector3(1.2f, 0.03f, 0.8f), bronze, false);
            var whileSubmerged = new StoryConditionSet();
            var notDrained = new StoryCondition(); notDrained.Configure(StoryConditionKind.EnvironmentalInteractionCompleted, DrainId, configuredNegate: true);
            whileSubmerged.Configure(StoryConditionMatchMode.All, afterPatrol.Conditions.Concat(new[] { notDrained }).ToArray());
            Interaction(outlet.transform, "Percezione della riserva", new Vector3(-3f, 0f, -3.2f)).Configure(BuriedDiscoveryId, true,
                WorldText("gf01.buried.perception", "Percezione abissale — osserva la vasca"), WorldText("gf01.buried.perceived", "Un vano rettangolare è protetto sotto l'acqua."),
                whileSubmerged, state, visual: outline, presentation: submerged);
            var drain = Interaction(outlet.transform, "Scarico di manutenzione", new Vector3(-3f, 0f, -1.2f));
            Box(drain.transform, "Comando dello scarico", new Vector3(0f, 0.7f, 0f), new Vector3(0.4f, 0.8f, 0.4f), bronze, false);
            Box(outlet.transform, "Condotto in discesa verso lo scarico", new Vector3(-3.8f, 0.12f, -1.2f), new Vector3(1.6f, 0.18f, 0.2f), bronze, false);
            for (int i = 0; i < 2; i++) Box(outlet.transform, "Ramo dismesso " + (i + 1), new Vector3(-5.7f + i, 0.3f, -0.8f), new Vector3(0.3f, 0.6f, 0.3f), stone, false);
            drain.Configure(DrainId, false,
                WorldText("TXT_ND_C1_009_EXP_UI_02", "Apri lo scarico"),
                WorldText("TXT_ND_C1_009_UI_02", "L'acqua scende. La riserva incassata è ora raggiungibile."), afterPatrol, state);
            var sign = new GameObject("Contrassegno dello scarico"); sign.transform.SetParent(outlet.transform, false);
            var inspection = sign.AddComponent<ContextualWorldInteractable>();
            var signCollider = sign.AddComponent<SphereCollider>(); signCollider.isTrigger = true; signCollider.radius = 0.4f;
            sign.transform.localPosition = new Vector3(-3f, 0f, -0.35f);
            inspection.Configure("gf01_buried_drain_sign", false, WorldText("gf01.buried.sign", "Leggi il contrassegno di manutenzione"),
                WorldText("TXT_ND_C1_009_EXP_UI_01", "Il condotto scende fuori dalla vasca. Il contrassegno indica lo scarico."), afterPatrol, state);
            var panel = Interaction(outlet.transform, "Pannello della riserva", new Vector3(-5.1f, 0f, -2.2f));
            panel.Configure(ReservePanelId, false, WorldText("gf01.buried.panel", "Apri il pannello della riserva"),
                WorldText("gf01.buried.panel.open", "Il pannello della riserva è aperto."), drained, state, presentation: panelDialogue, once: true);
            var cover = Box(outlet.transform, "Pannello chiuso", new Vector3(-5.1f, 0.1f, -2.2f), new Vector3(1.3f, 0.2f, 0.9f), bronze, false);
            var panelObserver = new GameObject("Stato del pannello"); panelObserver.transform.SetParent(outlet.transform, false);
            panelObserver.AddComponent<WorldMechanismPresentation>().Configure(panelOpen, state,
                Array.Empty<MovingMechanismPart>(), visibleWhenClosed: new[] { cover });
            pickup.transform.SetParent(outlet.transform, false); pickup.transform.localPosition = new Vector3(-5.1f, 0f, -2.2f);
            pickup.ConfigurePresentation(itemDialogue, WorldText("TXT_ND_C1_009_UI_03", "Nucleo delle Vene ×1 raccolto."),
                WorldText("TXT_ND_C1_009_UI_06", "Il Nucleo è già stato raccolto."));
            pickup.ConfigureAccess(panelOpen, WorldText("TXT_ND_C1_009_UI_05", "Non puoi raccoglierlo ora. Il Nucleo resta nella riserva."), hideAfterCollection: true);
            var serializedPickup = new SerializedObject(pickup); serializedPickup.FindProperty("rotationSpeed").floatValue = 0f;
            serializedPickup.FindProperty("bobAmplitude").floatValue = 0f; serializedPickup.ApplyModifiedPropertiesWithoutUndo();

            var gallery = new GameObject("Galleria delle Pressioni"); gallery.transform.SetParent(world, false);
            var galleryOpen = Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, GalleryId);
            Box(gallery.transform, "Passerella asciutta", new Vector3(3f, 0.01f, 2f), new Vector3(2.3f, 0.02f, 4f), stone, false);
            Box(gallery.transform, "Camera allagata", new Vector3(-2f, 0.15f, 2.1f), new Vector3(7f, 0.3f, 2.8f), waterMaterial);
            string[] names = { "Spinta", "Compenso", "Tenuta" };
            for (int i = 0; i < names.Length; i++) Box(gallery.transform, "Accumulatore " + names[i], new Vector3(-4.3f + i * 2.2f, 0.8f, 2.2f), new Vector3(0.8f, 1.6f, 0.8f), bronze, false);
            var approachRoot = new GameObject("Ingresso della Galleria"); approachRoot.transform.SetParent(gallery.transform, false);
            approachRoot.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            var approachCollider = approachRoot.AddComponent<BoxCollider>(); approachCollider.isTrigger = true;
            approachCollider.center = Vector3.up; approachCollider.size = new Vector3(13.3f, 2f, 0.5f);
            approachRoot.AddComponent<WorldDialogueTrigger>().Configure(approach, afterPatrol);
            var command = Interaction(gallery.transform, "Comando delle paratie", new Vector3(3f, 0f, 3.1f));
            Box(command.transform, "Comando visibile", new Vector3(0f, 0.65f, 0f), new Vector3(0.5f, 0.8f, 0.5f), bronze, false);
            command.Configure(GalleryId, false, WorldText("TXT_ND_C1_010_EXP_UI_02", "Ripristina le paratie"),
                WorldText("TXT_ND_C1_010_EXP_UI_03", "Le paratie sono aperte. Il passaggio è stabile."), afterPatrol, state, presentation: restored);
            var moving = new List<MovingMechanismPart>();
            for (int i = 0; i < 2; i++)
            {
                var slab = Box(gallery.transform, "Paratia " + (i + 1), new Vector3(0f, 1.3f, 4.4f + i * 2f), new Vector3(13.5f, 2.6f, 0.35f), bronze);
                moving.Add(new MovingMechanismPart { transform = slab.transform, closedPosition = slab.transform.localPosition,
                    openPosition = slab.transform.localPosition + Vector3.up * 3f, delay = i * 0.45f, blocker = slab.GetComponent<Collider>() });
            }
            gallery.AddComponent<WorldMechanismPresentation>().Configure(galleryOpen, state, moving.ToArray());
            EditorUtility.SetDirty(submerged); EditorUtility.SetDirty(panelDialogue); EditorUtility.SetDirty(approach); EditorUtility.SetDirty(restored); EditorUtility.SetDirty(pickup);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the outlet and gallery patch.");
            Debug.Log("Sfogo Sepolto and Pressure Gallery patched, preserving the existing pickup identity and all other scene content.");
        }

        public static void ApplyFirstBattitoInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var transforms = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var world = transforms.Single(node => node.name == "Veins Greybox");
            if (world.Find("Primo Battito") != null) throw new InvalidOperationException("Preserve and inspect the existing First Battito rather than rebuilding it.");
            var state = transforms.Select(node => node.GetComponent<ExplorationStateSaveComponent>()).Single(value => value != null);
            var inventory = transforms.Select(node => node.GetComponent<InventorySaveComponent>()).Single(value => value != null);
            var quests = transforms.Select(node => node.GetComponent<QuestLogSaveComponent>()).Single(value => value != null);
            var actor = transforms.Select(node => node.GetComponent<WorldEncounterActor>()).Single(value => value != null && value.WorldEncounterId == "gf01_veins_patrol");
            var kaelo = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Kaelo.asset");
            var jonah = AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Jonah.asset");
            var discoveryDialogue = CreateConversation("FirstBattitoDiscovery", "gf01_first_battito_discovery",
                new[] { "TXT_ND_C1_007_EXP_01", "TXT_ND_C1_007_EXP_02" },
                new[] { "Dietro c’è un vano. Il passaggio comincia di lato.", "Ci passiamo." }, new[] { kaelo, jonah });
            discoveryDialogue.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_007_EXP_UI_02", "Raggiungi il comando nel vano di servizio.") });
            AddText("TXT_ND_C1_007_EXP_UI_02", "Raggiungi il comando nel vano di servizio.");
            var rearmDialogue = CreateConversation("FirstBattitoRearm", "gf01_first_battito_rearm",
                new[] { "TXT_ND_C1_007_04", "TXT_ND_C1_007_05", "TXT_ND_C1_007_06", "TXT_ND_C1_007_07" },
                new[] { "Una parte dell'impulso prosegue oltre la porta.", "Torna alla rete principale. Segnala che abbiamo aperto la porta.", "Potevi dirlo prima.", "Avremmo comunque dovuto aprirla." },
                new[] { kaelo, jonah, kaelo, jonah });
            string openedText = "Il sigillo è alimentato e la porta si apre. Un ramo dell'impulso torna verso la rete principale.";
            rearmDialogue.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_007_UI_09", openedText) });
            AddText("TXT_ND_C1_007_UI_09", openedText);
            var reserveDialogue = CreateConversation("FirstBattitoBandages", "gf01_intro_bandages_inspection",
                new[] { "TXT_ND_C1_008_01", "TXT_ND_C1_008_02" }, new[] { "Qui ci sono delle fasce.", "Prendiamole." }, new[] { kaelo, jonah });
            string help1 = "Ogni Fascia di lino recupera il 25% degli HP massimi di un alleato. Puoi usarla dall'inventario durante l'esplorazione o dalla Borsa in combattimento.";
            string help2 = "In combattimento l'intero gruppo può usare Borsa una sola volta per round. L'oggetto occupa l'azione di chi lo usa.";
            reserveDialogue.ConfigureCompletionMessages(new[] { Text("TXT_ND_C1_008_UI_02", help1), Text("TXT_ND_C1_008_UI_03", help2) });
            AddText("TXT_ND_C1_008_UI_02", help1); AddText("TXT_ND_C1_008_UI_03", help2);
            var guardProfile = LoadOrCreate<DialogueSpeakerProfile>(DialogueFolder + "Profiles/ConcordGuard.asset");
            guardProfile.Configure("concord_guard", false, Text("gf01.speaker.guard", "Guardia della Concordia"));
            AddText("gf01.speaker.guard", "Guardia della Concordia");
            var approachDialogue = CreateConversation("VeinsPatrolApproach", "gf01_veins_patrol_approach",
                new[] { "TXT_ND_C1_008_03", "TXT_ND_C1_008_04", "TXT_ND_C1_008_05" },
                new[] { "Ordine di rientro. Per entrambi.", "Sono riusciti a contarci. Speravo ci volesse di più.", "Non torniamo indietro." },
                new[] { guardProfile, jonah, kaelo });
            var victoryDialogue = CreateConversation("VeinsPatrolVictory", "gf01_veins_patrol_victory",
                new[] { "TXT_ND_C1_008_06" }, new[] { "Andiamo." }, new[] { kaelo });
            ConfigurePatrol();
            var root = new GameObject("Primo Battito"); root.transform.SetParent(world, false);
            var stone = world.Find("Western Vein Wall").GetComponent<Renderer>().sharedMaterial;
            var bronze = world.Find("Final Dam").GetComponent<Renderer>().sharedMaterial;
            Box(root.transform, "Rivestimento discontinuo", new Vector3(-3.6f, 1.1f, -13.7f), new Vector3(0.4f, 2.2f, 3.4f), stone);
            var outline = new GameObject("Contorni del vano di servizio"); outline.transform.SetParent(root.transform, false);
            Box(outline.transform, "Contorno sinistro", new Vector3(-6.2f, 0.04f, -13.8f), new Vector3(0.08f, 0.08f, 3f), bronze, false);
            Box(outline.transform, "Contorno destro", new Vector3(-4.2f, 0.04f, -13.8f), new Vector3(0.08f, 0.08f, 3f), bronze, false);
            Box(outline.transform, "Fondo del vano", new Vector3(-5.2f, 0.04f, -12.3f), new Vector3(2f, 0.08f, 0.08f), bronze, false);
            var observation = Interaction(root.transform, "Punto di Percezione", new Vector3(-2.7f, 0f, -14.2f));
            observation.Configure(FirstDiscoveryId, true,
                WorldText("TXT_ND_C1_007_EXP_UI_01", "Percezione abissale — esamina lo spazio oltre il rivestimento."),
                WorldText("TXT_ND_C1_007_EXP_UI_02", "Raggiungi il comando nel vano di servizio."),
                Conditions(StoryConditionKind.ProgressFlag, GameProgressFlags.JonahJoined), state, visual: outline, presentation: discoveryDialogue);
            var command = Interaction(root.transform, "Comando di riarmo", new Vector3(-5.2f, 0f, -12.6f));
            Box(command.transform, "Comando esposto", new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.8f, 0.5f), bronze, false);
            command.Configure(FirstBattitoId, false, WorldText("TXT_ND_C1_007_EXP_UI_03", "Riarma il collegamento"),
                WorldText("TXT_ND_C1_007_UI_10", "Il collegamento al sigillo è stabile. La porta è già aperta."),
                Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, FirstDiscoveryId), state,
                GameProgressFlags.VeinsPatrolActive, presentation: rearmDialogue);
            var opened = Conditions(StoryConditionKind.EnvironmentalInteractionCompleted, FirstBattitoId);
            var legacy = new StoryCondition(); legacy.Configure(StoryConditionKind.EncounterDefeated, "gf01_veins_patrol");
            opened.Configure(StoryConditionMatchMode.Any, opened.Conditions.Concat(new[] { legacy }).ToArray());
            Gate(root.transform, "Sigillo del Primo Battito", -10.5f, opened, bronze, "Raggiungi il comando di servizio e riarma il collegamento.");
            Gate(root.transform, "Passaggio della Pattuglia", -5.5f, Conditions(StoryConditionKind.EncounterDefeated, "gf01_veins_patrol"), stone,
                "La pattuglia presidia questo passaggio.");
            var reserve = new GameObject("Riserva di due Fasce"); reserve.transform.SetParent(root.transform, false);
            reserve.transform.localPosition = new Vector3(3f, 0f, -9.4f);
            var reserveTrigger = reserve.AddComponent<SphereCollider>(); reserveTrigger.isTrigger = true; reserveTrigger.radius = 0.65f;
            var visual = Box(reserve.transform, "Contenitore", new Vector3(0f, 0.35f, 0f), new Vector3(0.8f, 0.7f, 0.7f), bronze, false);
            var pickup = reserve.AddComponent<WorldPickupInteractable>();
            pickup.Configure(BandageReserveId, "linen_bandage", 2, 0, state, inventory, quests, configuredVisualRoot: visual.transform);
            pickup.ConfigurePresentation(reserveDialogue, WorldText("TXT_ND_C1_008_UI_01", "Fascia di lino ×2 raccolte."),
                WorldText("TXT_ND_C1_008_UI_04", "Le fasce sono già state raccolte."));
            var safe = new GameObject("Lato sicuro della Pattuglia"); safe.transform.SetParent(root.transform, false);
            safe.transform.localPosition = new Vector3(0f, 0f, -9.5f);
            actor.ConfigureAccess(Conditions(StoryConditionKind.ProgressFlag, GameProgressFlags.VeinsPatrolActive), approachDialogue, safe.transform, victoryDialogue);
            ConfigurePatrolVisual(actor, bronze);
            var serializedActor = new SerializedObject(actor); serializedActor.FindProperty("triggerMode").enumValueIndex = 1;
            serializedActor.ApplyModifiedPropertiesWithoutUndo();
            foreach (var collider in actor.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(collider);
            var limit = actor.gameObject.AddComponent<BoxCollider>(); limit.isTrigger = true;
            limit.center = new Vector3(0f, 1f, -0.8f); limit.size = new Vector3(13.3f, 2f, 0.8f);
            EditorUtility.SetDirty(actor); EditorUtility.SetDirty(discoveryDialogue); EditorUtility.SetDirty(rearmDialogue); EditorUtility.SetDirty(reserveDialogue);
            ChapterOneOpeningContentBuilder.AddText("UI_Exploration", "environment.retry", "The action could not be saved. Try again.", "Impossibile salvare l'azione. Riprova.");
            ChapterOneOpeningContentBuilder.AddText("UI_Exploration", "encounter.checkpoint_failed", "The attempt could not be saved. Interact with the patrol to retry.", "Impossibile salvare il tentativo. Interagisci con il presidio per riprovare.");
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save First Battito.");
            Debug.Log("First Battito and existing patrol patched without rebuilding the Veins.");
        }

        public static void FinishPatrolPresentationInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity");
            var pickup = UnityEngine.Object.FindObjectsByType<WorldPickupInteractable>(FindObjectsSortMode.None)
                .Single(value => value.PickupId == BandageReserveId);
            pickup.ConfigurePresentation(AssetDatabase.LoadAssetAtPath<DialogueAsset>(DialogueFolder + "Data/FirstBattitoBandages.asset"),
                WorldText("TXT_ND_C1_008_UI_01", "Fascia di lino ×2 raccolte."), WorldText("TXT_ND_C1_008_UI_04", "Le fasce sono già state raccolte."));
            var actor = UnityEngine.Object.FindObjectsByType<WorldEncounterActor>(FindObjectsSortMode.None)
                .Single(value => value.WorldEncounterId == "gf01_veins_patrol");
            var world = actor.transform.parent;
            ConfigurePatrolVisual(actor, world.Find("Final Dam").GetComponent<Renderer>().sharedMaterial);
            EditorUtility.SetDirty(pickup); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not finish patrol presentation.");
        }

        private static void ConfigurePatrolVisual(WorldEncounterActor actor, Material material)
        {
            var visual = (Transform)new SerializedObject(actor).FindProperty("visualRoot").objectReferenceValue;
            if (visual.Find("Regolatore di Pressione") == null)
                Box(visual, "Regolatore di Pressione", new Vector3(2f, 0.7f, 0f), new Vector3(0.8f, 1.4f, 0.8f), material, false);
        }

        public static void ApplyPatrolTutorialInIsolatedProject()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                throw new InvalidOperationException("Use only the isolated verification project.");
            ConfigurePatrolTutorial(AssetDatabase.LoadAssetAtPath<EncounterDefinition>(PatrolPath));
            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePatrolTutorial(EncounterDefinition encounter)
        {
            var texts = new LocalizedGameText[PatrolTutorialLines.Length];
            for (int i = 0; i < texts.Length; i++)
            {
                string key = "TXT_ND_C1_008_UI_" + (i + 6).ToString("00");
                texts[i] = new LocalizedGameText();
                texts[i].Configure(key, PatrolTutorialLines[i], PatrolTutorialLines[i], "UI_Combat");
                ChapterOneOpeningContentBuilder.AddText("UI_Combat", key, PatrolTutorialLines[i], PatrolTutorialLines[i]);
            }
            var warning = new LocalizedGameText();
            const string warningText = "Schiera Kaelo e Jonah nel party attivo per affrontare questo incontro.";
            warning.Configure("encounter.gf01_veins_patrol.formation", warningText, warningText);
            ChapterOneOpeningContentBuilder.AddText("GameData", warning.EntryKey, warningText, warningText);
            encounter.ConfigurePresentation(new[] { "kaelo", "jonah" }, warning, new EncounterTutorialHints {
                supportTechniqueId = "jonah.fallen_kings_counsel", defendingEnemyId = "pressure_regulator_c1_patrol",
                targetSelection = texts[0], supportSuggestion = texts[1], supportDescription = texts[2],
                timelinePreview = texts[3], defensePlanned = texts[4], defenseActive = texts[5]
            });
            EditorUtility.SetDirty(encounter);
        }

        private static void ConfigurePatrol()
        {
            var guard = LoadOrCreate<EnemyDefinition>("Assets/GameData/Combat/Enemies/concord_guard_c1_patrol.asset");
            var regulator = LoadOrCreate<EnemyDefinition>("Assets/GameData/Combat/Enemies/pressure_regulator_c1_patrol.asset");
            guard.Configure("concord_guard_c1_patrol", "Guardia della Concordia", "Guardia della Concordia", "Guardia", "Guardia", "Guardia della pattuglia.", "Guardia della pattuglia.", 1,
                CombatantNature.Biological, DamageType.Physical, DamageType.Physical, 0.03f,
                new CombatStatBlock { maxHealth = 74, attack = 15, defense = 14, technique = 10, speed = 14, accuracy = 96, evasion = 2 },
                EnemyAiProfile.IntroductoryGuard, Array.Empty<TechniqueDefinition>(), 30, 10);
            regulator.Configure("pressure_regulator_c1_patrol", "Regolatore di Pressione", "Regolatore di Pressione", "Costrutto", "Costrutto", "Costrutto di sorveglianza.", "Costrutto di sorveglianza.", 1,
                CombatantNature.Construct, DamageType.Angelic, DamageType.Angelic, 0.03f,
                new CombatStatBlock { maxHealth = 86, attack = 13, defense = 18, technique = 14, speed = 10, accuracy = 99, evasion = 2 },
                EnemyAiProfile.IntroductoryRegulator, Array.Empty<TechniqueDefinition>(), 30, 10);
            var encounter = AssetDatabase.LoadAssetAtPath<EncounterDefinition>(PatrolPath);
            var serialized = new SerializedObject(encounter);
            var entries = serialized.FindProperty("enemies");
            entries.GetArrayElementAtIndex(0).FindPropertyRelative("enemy").objectReferenceValue = guard;
            entries.GetArrayElementAtIndex(1).FindPropertyRelative("enemy").objectReferenceValue = regulator;
            var rewards = serialized.FindProperty("itemRewards"); rewards.arraySize = 1;
            rewards.GetArrayElementAtIndex(0).FindPropertyRelative("itemId").stringValue = "linen_bandage";
            rewards.GetArrayElementAtIndex(0).FindPropertyRelative("quantity").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            serialized.FindProperty("escapeChance").floatValue = 0.75f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            encounter.FieldConditionName.Configure("", "", "");
            var advice = new LocalizedGameText(); string line = "Scegli un'azione per ogni alleato in grado di agire, poi conferma il gruppo. L'ordine di esecuzione dipende da Velocità e comando, non dall'ordine in cui li selezioni.";
            advice.Configure("TXT_ND_C1_008_UI_05", line, line, "UI_Combat"); encounter.ConfigureOpeningInstruction(advice);
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "TXT_ND_C1_008_UI_05", line, line);
            ConfigurePatrolTutorial(encounter);
            foreach (var enemy in new[] { guard, regulator })
            {
                foreach (var text in new[] { enemy.DisplayName, enemy.ArchetypeName, enemy.Description })
                    ChapterOneOpeningContentBuilder.AddText("GameData", text.EntryKey, text.EnglishFallback, text.ItalianFallback);
                EditorUtility.SetDirty(enemy);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<CombatContentCatalog>("Assets/GameData/Combat/CombatContentCatalog.asset");
            var catalogData = new SerializedObject(catalog); var enemies = catalogData.FindProperty("enemies");
            foreach (var enemy in new[] { guard, regulator })
                if (!catalog.Enemies.Contains(enemy)) { enemies.InsertArrayElementAtIndex(enemies.arraySize); enemies.GetArrayElementAtIndex(enemies.arraySize - 1).objectReferenceValue = enemy; }
            catalogData.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(catalog); EditorUtility.SetDirty(encounter);
        }

        private static DialogueAsset CreateConversation(string filename, string id, string[] keys, string[] lines, DialogueSpeakerProfile[] speakers)
        {
            var asset = LoadOrCreate<DialogueAsset>(DialogueFolder + "Data/" + filename + ".asset");
            var nodes = new List<DialogueNodeData>();
            for (int i = 0; i < keys.Length; i++)
            {
                nodes.Add(new DialogueNodeData { nodeId = keys[i], type = DialogueNodeType.Line, speaker = speakers[i], text = Text(keys[i], lines[i]), nextNodeId = i + 1 < keys.Length ? keys[i + 1] : "end" });
                AddText(keys[i], lines[i]);
            }
            nodes.Add(new DialogueNodeData { nodeId = "end", type = DialogueNodeType.End });
            asset.Configure(id, DialoguePresentationMode.Standard, AssetDatabase.LoadAssetAtPath<DialogueSpeakerProfile>(DialogueFolder + "Profiles/Kaelo.asset"), null, keys[0], nodes);
            EditorUtility.SetDirty(asset); return asset;
        }
        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
        private static ContextualWorldInteractable Interaction(Transform parent, string name, Vector3 position)
        {
            var root = new GameObject(name); root.transform.SetParent(parent, false); root.transform.localPosition = position;
            var collider = root.AddComponent<SphereCollider>(); collider.isTrigger = true; collider.center = Vector3.up * 0.7f; collider.radius = 0.5f;
            return root.AddComponent<ContextualWorldInteractable>();
        }
        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = true)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name; box.transform.SetParent(parent, false);
            box.transform.localPosition = position; box.transform.localScale = size; box.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>()); return box;
        }
        private static StoryConditionSet Conditions(StoryConditionKind kind, string key)
        {
            var condition = new StoryCondition(); condition.Configure(kind, key);
            var set = new StoryConditionSet(); set.Configure(StoryConditionMatchMode.All, new[] { condition }); return set;
        }
        private static LocalizedWorldText WorldText(string key, string line)
        {
            ChapterOneOpeningContentBuilder.AddText("UI_World", key, line, line);
            var text = new LocalizedWorldText(); text.Configure(key, line, line); return text;
        }
        private static void Gate(Transform parent, string name, float z, StoryConditionSet conditions, Material material, string message)
        {
            var root = new GameObject(name); root.transform.SetParent(parent, false); root.transform.localPosition = new Vector3(0f, 0f, z);
            var visual = Box(root.transform, "Paratia", new Vector3(0f, 1.25f, 0f), new Vector3(13.5f, 2.5f, 0.35f), material);
            var title = new LocalizedGameText(); title.Configure("", name, name);
            var locked = new LocalizedGameText(); locked.Configure("", message, message);
            root.AddComponent<StoryRouteGateInteractable>().Configure(name, title, locked, conditions, root.transform, visual, null,
                new[] { visual.GetComponent<Collider>() }, Array.Empty<Collider>());
        }

        private static void AddText(string key, string line) =>
            ChapterOneOpeningContentBuilder.AddText("Dialogue", key, line, line);
    }
}
