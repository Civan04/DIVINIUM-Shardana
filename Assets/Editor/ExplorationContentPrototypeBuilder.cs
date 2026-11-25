using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ExplorationContentPrototypeBuilder
    {
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string MaterialFolder = "Assets/Materials";
        private const string PickupMaterialPath =
            MaterialFolder + "/PrototypeWorldPickup.mat";
        private const string EnemyMaterialPath =
            MaterialFolder + "/PrototypeWorldEnemy.mat";
        private const string EnemyAccentMaterialPath =
            MaterialFolder + "/PrototypeWorldEnemyAccent.mat";

        [MenuItem(
            "DIVINIUM/Gameplay/Rebuild Exploration Content Prototype")]
        public static void Rebuild()
        {
            CreateOrUpdateLocalization();
            EnsureFolder("Assets", "Materials");
            Material pickupMaterial = CreateOrUpdateMaterial(
                PickupMaterialPath,
                new Color(0.05f, 0.72f, 0.72f, 1f),
                2.3f);
            Material enemyMaterial = CreateOrUpdateMaterial(
                EnemyMaterialPath,
                new Color(0.28f, 0.035f, 0.04f, 1f),
                0.25f);
            Material enemyAccentMaterial = CreateOrUpdateMaterial(
                EnemyAccentMaterialPath,
                new Color(0.82f, 0.56f, 0.12f, 1f),
                1.2f);

            InstallInGameplay(
                pickupMaterial,
                enemyMaterial,
                enemyAccentMaterial);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Exploration pickup and advanced world enemies rebuilt in Gameplay.");
        }

        public static void RebuildFromCommandLine()
        {
            try
            {
                Rebuild();
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw;
            }
        }

        private static void InstallInGameplay(
            Material pickupMaterial,
            Material enemyMaterial,
            Material enemyAccentMaterial)
        {
            Scene scene = EditorSceneManager.OpenScene(
                CheatRoomScenePath,
                OpenSceneMode.Single);
            GameSaveSession saveSession =
                Object.FindFirstObjectByType<GameSaveSession>(
                    FindObjectsInactive.Include);
            InventorySaveComponent inventory =
                Object.FindFirstObjectByType<InventorySaveComponent>(
                    FindObjectsInactive.Include);
            QuestLogSaveComponent questLog =
                Object.FindFirstObjectByType<QuestLogSaveComponent>(
                    FindObjectsInactive.Include);
            CombatController combat =
                Object.FindFirstObjectByType<CombatController>(
                    FindObjectsInactive.Include);
            if (saveSession == null || inventory == null ||
                questLog == null || combat == null)
            {
                throw new MissingReferenceException(
                    "Gameplay requires save, inventory, quest and combat systems.");
            }

            EncounterDefinition encounter =
                combat.ContentCatalog?.FindEncounter(
                    "mixed_resonance_trial");
            if (encounter == null)
            {
                throw new MissingReferenceException(
                    "The mixed_resonance_trial encounter is missing.");
            }
            EncounterDefinition respawningEncounter =
                combat.ContentCatalog?.FindEncounter(
                    "veins_pressure_trial") ?? encounter;

            ExplorationStateSaveComponent state =
                saveSession.GetComponent<ExplorationStateSaveComponent>();
            if (state == null)
            {
                state = saveSession.gameObject.AddComponent<
                    ExplorationStateSaveComponent>();
            }

            WorldPickupInteractable pickup = FindOrCreatePickup(
                state,
                inventory,
                questLog,
                pickupMaterial);
            WorldEncounterActor enemy = FindOrCreateEnemy(
                state,
                combat,
                encounter,
                enemyMaterial,
                enemyAccentMaterial);
            WorldEncounterActor respawningEnemy =
                FindOrCreateRespawningEnemy(
                    state,
                    combat,
                    respawningEncounter,
                    enemyMaterial,
                    enemyAccentMaterial);

            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(pickup);
            EditorUtility.SetDirty(enemy);
            EditorUtility.SetDirty(respawningEnemy);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static WorldPickupInteractable FindOrCreatePickup(
            ExplorationStateSaveComponent state,
            InventorySaveComponent inventory,
            QuestLogSaveComponent questLog,
            Material material)
        {
            GameObject root = GameObject.Find(
                "Prototype Sparkling Pickup");
            if (root == null)
            {
                root = new GameObject("Prototype Sparkling Pickup");
                root.transform.position = new Vector3(7f, 0f, -5f);
            }

            SphereCollider interactionCollider =
                root.GetComponent<SphereCollider>();
            if (interactionCollider == null)
            {
                interactionCollider = root.AddComponent<SphereCollider>();
            }
            interactionCollider.isTrigger = true;
            interactionCollider.center = new Vector3(0f, 0.72f, 0f);
            interactionCollider.radius = 0.9f;

            Transform visual = FindOrCreateEmpty(
                root.transform,
                "Pickup Visual");
            visual.localPosition = new Vector3(0f, 0.78f, 0f);

            Transform shard = FindOrCreatePrimitive(
                visual,
                "Clear Infusion Shard",
                PrimitiveType.Cube);
            shard.localPosition = Vector3.zero;
            shard.localRotation = Quaternion.Euler(45f, 0f, 45f);
            shard.localScale = new Vector3(0.32f, 0.32f, 0.32f);
            SetMaterial(shard, material);

            Transform halo = FindOrCreatePrimitive(
                visual,
                "Pickup Halo",
                PrimitiveType.Cylinder);
            halo.localPosition = new Vector3(0f, -0.34f, 0f);
            halo.localRotation = Quaternion.identity;
            halo.localScale = new Vector3(0.52f, 0.025f, 0.52f);
            SetMaterial(halo, material);

            WorldPickupInteractable pickup =
                root.GetComponent<WorldPickupInteractable>();
            if (pickup == null)
            {
                pickup = root.AddComponent<WorldPickupInteractable>();
            }
            pickup.Configure(
                "cheat_room_clear_infusion",
                "clear_infusion",
                1,
                25,
                state,
                inventory,
                questLog,
                Array.Empty<QuestInteractionProgressBinding>(),
                root.transform,
                visual);
            return pickup;
        }

        private static WorldEncounterActor FindOrCreateEnemy(
            ExplorationStateSaveComponent state,
            CombatController combat,
            EncounterDefinition encounter,
            Material bodyMaterial,
            Material accentMaterial)
        {
            GameObject root = GameObject.Find(
                "Prototype Visible Enemy");
            if (root == null)
            {
                root = new GameObject("Prototype Visible Enemy");
                root.transform.position = new Vector3(8f, 0f, 5f);
                root.transform.rotation =
                    Quaternion.Euler(0f, -90f, 0f);
            }

            BoxCollider interactionCollider =
                root.GetComponent<BoxCollider>();
            if (interactionCollider == null)
            {
                interactionCollider = root.AddComponent<BoxCollider>();
            }
            interactionCollider.isTrigger = true;
            interactionCollider.center = new Vector3(0f, 0.9f, 0f);
            interactionCollider.size = new Vector3(1.5f, 1.9f, 1.5f);

            Transform visual = FindOrCreateEmpty(
                root.transform,
                "Enemy Visual");
            visual.localPosition = Vector3.zero;

            Transform body = FindOrCreatePrimitive(
                visual,
                "Enemy Body",
                PrimitiveType.Capsule);
            body.localPosition = new Vector3(0f, 0.78f, 0f);
            body.localRotation = Quaternion.identity;
            body.localScale = new Vector3(0.48f, 0.72f, 0.48f);
            SetMaterial(body, bodyMaterial);

            Transform crest = FindOrCreatePrimitive(
                visual,
                "Enemy Crest",
                PrimitiveType.Cube);
            crest.localPosition = new Vector3(0f, 1.56f, 0f);
            crest.localRotation = Quaternion.Euler(0f, 0f, 45f);
            crest.localScale = new Vector3(0.34f, 0.34f, 0.16f);
            SetMaterial(crest, accentMaterial);

            Transform eye = FindOrCreatePrimitive(
                visual,
                "Enemy Eye",
                PrimitiveType.Sphere);
            eye.localPosition = new Vector3(0f, 1.24f, 0.45f);
            eye.localRotation = Quaternion.identity;
            eye.localScale = new Vector3(0.18f, 0.11f, 0.08f);
            SetMaterial(eye, accentMaterial);

            WorldEncounterActor actor =
                root.GetComponent<WorldEncounterActor>();
            if (actor == null)
            {
                actor = root.AddComponent<WorldEncounterActor>();
            }
            actor.Configure(
                "cheat_room_mixed_resonance",
                encounter,
                WorldEncounterTriggerMode.Interaction,
                true,
                state,
                combat,
                root.transform,
                visual);

            WorldEnemyPatrolRoute route = FindOrCreatePatrolRoute(
                "Prototype Visible Enemy Patrol Route",
                root.transform.position,
                WorldEnemyPatrolMode.Loop,
                new[]
                {
                    Vector3.zero,
                    new Vector3(0f, 0f, -4f),
                    new Vector3(2f, 0f, -4f),
                    new Vector3(2f, 0f, 0f)
                });
            WorldEnemyController controller =
                root.GetComponent<WorldEnemyController>();
            if (controller == null)
            {
                controller = root.AddComponent<WorldEnemyController>();
            }
            controller.Configure(
                actor,
                route,
                1.45f,
                3.65f,
                6.5f,
                115f,
                0.22f,
                10f,
                1.35f,
                1.3f,
                0.5f,
                true);
            EditorUtility.SetDirty(route);
            EditorUtility.SetDirty(controller);
            return actor;
        }

        private static WorldEncounterActor FindOrCreateRespawningEnemy(
            ExplorationStateSaveComponent state,
            CombatController combat,
            EncounterDefinition encounter,
            Material bodyMaterial,
            Material accentMaterial)
        {
            GameObject root = GameObject.Find(
                "Prototype Respawning Enemy");
            if (root == null)
            {
                root = new GameObject("Prototype Respawning Enemy");
                root.transform.position = new Vector3(-8f, 0f, 5f);
                root.transform.rotation =
                    Quaternion.Euler(0f, 90f, 0f);
            }

            BoxCollider interactionCollider =
                root.GetComponent<BoxCollider>();
            if (interactionCollider == null)
            {
                interactionCollider = root.AddComponent<BoxCollider>();
            }
            interactionCollider.isTrigger = true;
            interactionCollider.center = new Vector3(0f, 0.9f, 0f);
            interactionCollider.size = new Vector3(1.5f, 1.9f, 1.5f);

            Transform visual = FindOrCreateEmpty(
                root.transform,
                "Enemy Visual");
            visual.localPosition = Vector3.zero;

            Transform body = FindOrCreatePrimitive(
                visual,
                "Enemy Body",
                PrimitiveType.Capsule);
            body.localPosition = new Vector3(0f, 0.78f, 0f);
            body.localRotation = Quaternion.identity;
            body.localScale = new Vector3(0.46f, 0.68f, 0.46f);
            SetMaterial(body, bodyMaterial);

            Transform crest = FindOrCreatePrimitive(
                visual,
                "Enemy Crest",
                PrimitiveType.Cube);
            crest.localPosition = new Vector3(0f, 1.5f, 0f);
            crest.localRotation = Quaternion.Euler(45f, 45f, 0f);
            crest.localScale = new Vector3(0.28f, 0.28f, 0.28f);
            SetMaterial(crest, accentMaterial);

            Transform eye = FindOrCreatePrimitive(
                visual,
                "Enemy Eye",
                PrimitiveType.Sphere);
            eye.localPosition = new Vector3(0f, 1.2f, 0.44f);
            eye.localRotation = Quaternion.identity;
            eye.localScale = new Vector3(0.16f, 0.1f, 0.08f);
            SetMaterial(eye, accentMaterial);

            WorldEncounterActor actor =
                root.GetComponent<WorldEncounterActor>();
            if (actor == null)
            {
                actor = root.AddComponent<WorldEncounterActor>();
            }
            actor.Configure(
                "cheat_room_respawning_enemy",
                encounter,
                WorldEncounterTriggerMode.Contact,
                false,
                state,
                combat,
                root.transform,
                visual,
                WorldEncounterRespawnMode.Timed,
                8f);

            WorldEnemyPatrolRoute route = FindOrCreatePatrolRoute(
                "Prototype Respawning Enemy Patrol Route",
                root.transform.position,
                WorldEnemyPatrolMode.PingPong,
                new[]
                {
                    Vector3.zero,
                    new Vector3(0f, 0f, -4f),
                    new Vector3(-2f, 0f, -4f),
                    new Vector3(-2f, 0f, 0f)
                });
            WorldEnemyController controller =
                root.GetComponent<WorldEnemyController>();
            if (controller == null)
            {
                controller = root.AddComponent<WorldEnemyController>();
            }
            controller.Configure(
                actor,
                route,
                1.8f,
                4.1f,
                7.2f,
                125f,
                0.12f,
                12f,
                1.7f,
                1.25f,
                0.3f,
                true);
            EditorUtility.SetDirty(route);
            EditorUtility.SetDirty(controller);
            return actor;
        }

        private static WorldEnemyPatrolRoute FindOrCreatePatrolRoute(
            string routeName,
            Vector3 origin,
            WorldEnemyPatrolMode mode,
            IReadOnlyList<Vector3> waypointOffsets)
        {
            GameObject routeRoot = GameObject.Find(routeName);
            if (routeRoot == null)
            {
                routeRoot = new GameObject(routeName);
            }

            var waypoints = new List<Transform>();
            for (int i = 0; i < waypointOffsets.Count; i++)
            {
                string waypointName = "Waypoint " + (i + 1);
                Transform waypoint = routeRoot.transform.Find(
                    waypointName);
                if (waypoint == null)
                {
                    var waypointObject = new GameObject(waypointName);
                    waypoint = waypointObject.transform;
                    waypoint.SetParent(routeRoot.transform, true);
                }
                waypoint.position = origin + waypointOffsets[i];
                waypoints.Add(waypoint);
            }

            WorldEnemyPatrolRoute route =
                routeRoot.GetComponent<WorldEnemyPatrolRoute>();
            if (route == null)
            {
                route = routeRoot.AddComponent<WorldEnemyPatrolRoute>();
            }
            route.Configure(mode, waypoints);
            return route;
        }

        private static Transform FindOrCreateEmpty(
            Transform parent,
            string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                return child;
            }

            var childObject = new GameObject(name);
            childObject.transform.SetParent(parent, false);
            return childObject.transform;
        }

        private static Transform FindOrCreatePrimitive(
            Transform parent,
            string name,
            PrimitiveType primitiveType)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                GameObject childObject =
                    GameObject.CreatePrimitive(primitiveType);
                childObject.name = name;
                childObject.transform.SetParent(parent, false);
                child = childObject.transform;
            }

            Collider collider = child.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
            return child;
        }

        private static void SetMaterial(
            Transform target,
            Material material)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static Material CreateOrUpdateMaterial(
            string path,
            Color color,
            float emissionMultiplier)
        {
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader =
                    Shader.Find("Universal Render Pipeline/Lit") ??
                    Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor(
                    "_EmissionColor",
                    color * emissionMultiplier);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void CreateOrUpdateLocalization()
        {
            SetStringTableEntries(
                "UI_Exploration",
                new Dictionary<string, LocalizedPair>
                {
                    ["pickup.collect"] = Pair(
                        "Collect {0}",
                        "Raccogli {0}"),
                    ["pickup.unavailable"] = Pair(
                        "This pickup is no longer available.",
                        "Questo oggetto non \u00e8 pi\u00f9 disponibile."),
                    ["pickup.inventory_full"] = Pair(
                        "There is not enough inventory space.",
                        "Non c'\u00e8 abbastanza spazio nell'inventario."),
                    ["pickup.failed"] = Pair(
                        "The pickup could not be collected.",
                        "Impossibile raccogliere l'oggetto."),
                    ["pickup.bronze_name"] = Pair(
                        "Bronze cache",
                        "Scorta di Bronzo"),
                    ["pickup.collected_item"] = Pair(
                        "Collected {0} x{1}.",
                        "Hai raccolto {0} x{1}."),
                    ["pickup.collected_bronze"] = Pair(
                        "Found {0} Bronze.",
                        "Hai trovato {0} Bronzo."),
                    ["encounter.engage"] = Pair(
                        "Engage {0}",
                        "Affronta {0}"),
                    ["encounter.unavailable"] = Pair(
                        "The enemy cannot be engaged right now.",
                        "Non puoi affrontare questo nemico ora.")
                });
        }

        private static void SetStringTableEntries(
            string collectionName,
            IReadOnlyDictionary<string, LocalizedPair> entries)
        {
            StringTableCollection collection =
                LocalizationEditorSettings.GetStringTableCollection(
                    collectionName);
            if (collection == null)
            {
                string directory =
                    "Assets/Localization/Tables/" + collectionName;
                EnsureFolder(
                    "Assets/Localization/Tables",
                    collectionName);
                collection = LocalizationEditorSettings
                    .CreateStringTableCollection(
                        collectionName,
                        directory);
            }

            SetTableEntries(
                collection.GetTable("en") as StringTable,
                entries,
                false);
            SetTableEntries(
                collection.GetTable("it") as StringTable,
                entries,
                true);
        }

        private static void SetTableEntries(
            StringTable table,
            IReadOnlyDictionary<string, LocalizedPair> entries,
            bool italian)
        {
            if (table == null)
            {
                throw new MissingReferenceException(
                    "Localization table is missing.");
            }

            foreach (KeyValuePair<string, LocalizedPair> pair in entries)
            {
                StringTableEntry entry = table.GetEntry(pair.Key);
                string value = italian
                    ? pair.Value.Italian
                    : pair.Value.English;
                if (entry == null)
                {
                    table.AddEntry(pair.Key, value);
                }
                else
                {
                    entry.Value = value;
                }
            }
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(table.SharedData);
        }

        private static LocalizedPair Pair(
            string english,
            string italian)
        {
            return new LocalizedPair(english, italian);
        }

        private static void EnsureFolder(
            string parent,
            string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private readonly struct LocalizedPair
        {
            public LocalizedPair(string english, string italian)
            {
                English = english;
                Italian = italian;
            }

            public string English { get; }
            public string Italian { get; }
        }
    }
}
