using System;
using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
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
    public static class RouteExplorationPrototypeBuilder
    {
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string MaterialFolder = "Assets/Materials";
        private const string PointOfInterestMaterialPath =
            MaterialFolder + "/PrototypePointOfInterest.mat";
        private const string PointOfInterestAccentMaterialPath =
            MaterialFolder + "/PrototypePointOfInterestAccent.mat";
        private const string ShortcutMaterialPath =
            MaterialFolder + "/PrototypeShortcut.mat";
        private const string RestSiteMaterialPath =
            MaterialFolder + "/PrototypeRestSite.mat";

        [MenuItem(
            "DIVINIUM/Gameplay/Rebuild Route Exploration Prototype")]
        public static void Rebuild()
        {
            CreateOrUpdateLocalization();
            EnsureFolder("Assets", "Materials");
            Material pointOfInterestMaterial =
                CreateOrUpdateMaterial(
                    PointOfInterestMaterialPath,
                    new Color(0.1f, 0.14f, 0.16f, 1f),
                    0f);
            Material pointOfInterestAccentMaterial =
                CreateOrUpdateMaterial(
                    PointOfInterestAccentMaterialPath,
                    new Color(0.06f, 0.68f, 0.68f, 1f),
                    1.8f);
            Material shortcutMaterial = CreateOrUpdateMaterial(
                ShortcutMaterialPath,
                new Color(0.17f, 0.19f, 0.2f, 1f),
                0.15f);
            Material restSiteMaterial = CreateOrUpdateMaterial(
                RestSiteMaterialPath,
                new Color(0.82f, 0.5f, 0.12f, 1f),
                1.7f);

            InstallInGameplay(
                pointOfInterestMaterial,
                pointOfInterestAccentMaterial,
                shortcutMaterial,
                restSiteMaterial);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Route exploration prototype rebuilt in Gameplay.");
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
            Material pointOfInterestMaterial,
            Material pointOfInterestAccentMaterial,
            Material shortcutMaterial,
            Material restSiteMaterial)
        {
            Scene scene = EditorSceneManager.OpenScene(
                CheatRoomScenePath,
                OpenSceneMode.Single);
            GameSaveSession saveSession =
                Object.FindFirstObjectByType<GameSaveSession>(
                    FindObjectsInactive.Include);
            ExplorationStateSaveComponent state =
                Object.FindFirstObjectByType<
                    ExplorationStateSaveComponent>(
                        FindObjectsInactive.Include);
            GameProgressSaveComponent progress =
                Object.FindFirstObjectByType<
                    GameProgressSaveComponent>(
                        FindObjectsInactive.Include);
            PartyRosterComponent party =
                Object.FindFirstObjectByType<PartyRosterComponent>(
                    FindObjectsInactive.Include);
            MapSystemController mapSystem =
                Object.FindFirstObjectByType<MapSystemController>(
                    FindObjectsInactive.Include);
            InteractionPromptView promptView =
                Object.FindFirstObjectByType<InteractionPromptView>(
                    FindObjectsInactive.Include);
            if (saveSession == null || state == null ||
                progress == null || party == null ||
                mapSystem?.AreaDefinition == null ||
                promptView == null)
            {
                throw new MissingReferenceException(
                    "Gameplay requires save, exploration, progress, Party, map and interaction systems.");
            }

            WorldPointOfInterestInteractable pointOfInterest =
                FindOrCreatePointOfInterest(
                    state,
                    progress,
                    mapSystem,
                    pointOfInterestMaterial,
                    pointOfInterestAccentMaterial);
            WorldRestSiteInteractable restSite =
                FindOrCreateRestSite(
                    party,
                    saveSession,
                    shortcutMaterial,
                    restSiteMaterial);
            WorldShortcutInteractable shortcut =
                FindOrCreateShortcut(
                    state,
                    shortcutMaterial,
                    pointOfInterestAccentMaterial);
            PartyCommentTrigger partyComment =
                FindOrCreatePartyComment(
                    state,
                    party,
                    progress,
                    promptView);
            ConfigureMapMarkers(mapSystem.AreaDefinition);

            EditorUtility.SetDirty(pointOfInterest);
            EditorUtility.SetDirty(restSite);
            EditorUtility.SetDirty(shortcut);
            EditorUtility.SetDirty(partyComment);
            EditorUtility.SetDirty(mapSystem.AreaDefinition);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static WorldPointOfInterestInteractable
            FindOrCreatePointOfInterest(
                ExplorationStateSaveComponent state,
                GameProgressSaveComponent progress,
                MapSystemController mapSystem,
                Material stoneMaterial,
                Material accentMaterial)
        {
            GameObject root = GameObject.Find(
                "Prototype Memory Stone POI");
            if (root == null)
            {
                root = new GameObject(
                    "Prototype Memory Stone POI");
                root.transform.position =
                    new Vector3(-9f, 0f, -5f);
            }

            SphereCollider interactionCollider =
                root.GetComponent<SphereCollider>();
            if (interactionCollider == null)
            {
                interactionCollider =
                    root.AddComponent<SphereCollider>();
            }
            interactionCollider.isTrigger = true;
            interactionCollider.center =
                new Vector3(0f, 0.85f, 0f);
            interactionCollider.radius = 1.05f;

            Transform visual = FindOrCreateEmpty(
                root.transform,
                "Memory Stone Visual");
            Transform stone = FindOrCreatePrimitive(
                visual,
                "Weathered Stone",
                PrimitiveType.Cube,
                true);
            stone.localPosition = new Vector3(0f, 0.8f, 0f);
            stone.localRotation = Quaternion.Euler(0f, 18f, -3f);
            stone.localScale = new Vector3(0.72f, 1.45f, 0.28f);
            SetMaterial(stone, stoneMaterial);

            Transform inscription = FindOrCreatePrimitive(
                visual,
                "Erased Inscription",
                PrimitiveType.Cube,
                true);
            inscription.localPosition =
                new Vector3(0.12f, 0.93f, 0.17f);
            inscription.localRotation =
                Quaternion.Euler(0f, 18f, -3f);
            inscription.localScale =
                new Vector3(0.38f, 0.09f, 0.025f);
            SetMaterial(inscription, accentMaterial);

            LocalizedWorldText name = WorldText(
                "poi.prototype_memory_stone.name",
                "Weathered Memory Stone",
                "Pietra della memoria consunta");
            LocalizedWorldText description = WorldText(
                "poi.prototype_memory_stone.description",
                "Most of the inscription was removed, but one name resisted the chisel.",
                "Quasi tutta l'iscrizione \u00e8 stata rimossa, ma un nome ha resistito allo scalpello.");
            WorldPointOfInterestInteractable pointOfInterest =
                root.GetComponent<
                    WorldPointOfInterestInteractable>();
            if (pointOfInterest == null)
            {
                pointOfInterest = root.AddComponent<
                    WorldPointOfInterestInteractable>();
            }
            pointOfInterest.Configure(
                "cheat_room_memory_stone",
                name,
                description,
                state,
                mapSystem,
                progress,
                "prototype.poi.memory_stone_discovered",
                4.5f,
                root.transform);
            return pointOfInterest;
        }

        private static WorldRestSiteInteractable FindOrCreateRestSite(
            PartyRosterComponent party,
            GameSaveSession saveSession,
            Material baseMaterial,
            Material flameMaterial)
        {
            GameObject root = GameObject.Find(
                "Prototype Route Rest Site");
            if (root == null)
            {
                root = new GameObject(
                    "Prototype Route Rest Site");
                root.transform.position = new Vector3(-9f, 0f, 2f);
            }

            SphereCollider interactionCollider =
                root.GetComponent<SphereCollider>();
            if (interactionCollider == null)
            {
                interactionCollider =
                    root.AddComponent<SphereCollider>();
            }
            interactionCollider.isTrigger = true;
            interactionCollider.center =
                new Vector3(0f, 0.45f, 0f);
            interactionCollider.radius = 1.15f;

            Transform visual = FindOrCreateEmpty(
                root.transform,
                "Rest Site Visual");
            Transform baseRing = FindOrCreatePrimitive(
                visual,
                "Fire Base",
                PrimitiveType.Cylinder,
                true);
            baseRing.localPosition = new Vector3(0f, 0.08f, 0f);
            baseRing.localScale = new Vector3(0.58f, 0.08f, 0.58f);
            SetMaterial(baseRing, baseMaterial);

            Transform flame = FindOrCreatePrimitive(
                visual,
                "Rest Fire",
                PrimitiveType.Sphere,
                true);
            flame.localPosition = new Vector3(0f, 0.43f, 0f);
            flame.localScale = new Vector3(0.3f, 0.48f, 0.3f);
            SetMaterial(flame, flameMaterial);

            Transform bedroll = FindOrCreatePrimitive(
                visual,
                "Bedroll",
                PrimitiveType.Cube,
                true);
            bedroll.localPosition = new Vector3(0.9f, 0.12f, 0f);
            bedroll.localRotation = Quaternion.Euler(0f, 12f, 0f);
            bedroll.localScale = new Vector3(0.85f, 0.16f, 0.42f);
            SetMaterial(bedroll, baseMaterial);

            WorldRestSiteInteractable restSite =
                root.GetComponent<WorldRestSiteInteractable>();
            if (restSite == null)
            {
                restSite =
                    root.AddComponent<WorldRestSiteInteractable>();
            }
            restSite.Configure(
                "cheat_room_route_rest_site",
                WorldText(
                    "rest_site.prototype_route.name",
                    "Route Rest Site",
                    "Luogo di sosta del percorso"),
                party,
                saveSession,
                false,
                root.transform);
            return restSite;
        }

        private static WorldShortcutInteractable FindOrCreateShortcut(
            ExplorationStateSaveComponent state,
            Material gateMaterial,
            Material accentMaterial)
        {
            GameObject root = GameObject.Find(
                "Prototype Route Shortcut");
            if (root == null)
            {
                root = new GameObject("Prototype Route Shortcut");
                root.transform.position = new Vector3(9f, 0f, -1f);
            }

            Transform lockedVisual = FindOrCreateEmpty(
                root.transform,
                "Locked Shortcut Visual");
            Transform gate = FindOrCreatePrimitive(
                lockedVisual,
                "Shortcut Gate",
                PrimitiveType.Cube,
                false);
            gate.localPosition = new Vector3(0f, 1f, 0f);
            gate.localScale = new Vector3(0.25f, 2f, 3.8f);
            SetMaterial(gate, gateMaterial);
            BoxCollider blockingCollider =
                gate.GetComponent<BoxCollider>();
            if (blockingCollider == null)
            {
                blockingCollider = gate.gameObject.AddComponent<
                    BoxCollider>();
            }
            blockingCollider.isTrigger = false;

            Transform lever = FindOrCreatePrimitive(
                root.transform,
                "Shortcut Lever",
                PrimitiveType.Cube,
                false);
            lever.localPosition = new Vector3(0.72f, 0.8f, 0f);
            lever.localScale = new Vector3(0.18f, 0.55f, 0.22f);
            SetMaterial(lever, accentMaterial);
            BoxCollider interactionCollider =
                lever.GetComponent<BoxCollider>();
            if (interactionCollider == null)
            {
                interactionCollider = lever.gameObject.AddComponent<
                    BoxCollider>();
            }
            interactionCollider.isTrigger = true;
            interactionCollider.size = new Vector3(4f, 3f, 4f);

            Transform openedVisual = FindOrCreateEmpty(
                root.transform,
                "Opened Shortcut Visual");
            Transform threshold = FindOrCreatePrimitive(
                openedVisual,
                "Open Threshold",
                PrimitiveType.Cube,
                true);
            threshold.localPosition = new Vector3(0f, 0.05f, 0f);
            threshold.localScale = new Vector3(0.3f, 0.1f, 3.8f);
            SetMaterial(threshold, accentMaterial);

            WorldShortcutInteractable shortcut =
                root.GetComponent<WorldShortcutInteractable>();
            if (shortcut == null)
            {
                shortcut =
                    root.AddComponent<WorldShortcutInteractable>();
            }
            shortcut.Configure(
                "cheat_room_route_gate",
                WorldText(
                    "shortcut.prototype_route_gate.name",
                    "Maintenance Gate",
                    "Cancello di manutenzione"),
                state,
                lever,
                lockedVisual.gameObject,
                openedVisual.gameObject,
                new Collider[] { blockingCollider },
                new Collider[] { interactionCollider });
            lockedVisual.gameObject.SetActive(true);
            openedVisual.gameObject.SetActive(false);
            blockingCollider.enabled = true;
            interactionCollider.enabled = true;
            return shortcut;
        }

        private static PartyCommentTrigger FindOrCreatePartyComment(
            ExplorationStateSaveComponent state,
            PartyRosterComponent party,
            GameProgressSaveComponent progress,
            InteractionPromptView promptView)
        {
            GameObject root = GameObject.Find(
                "Prototype Party Comment Trigger");
            if (root == null)
            {
                root = new GameObject(
                    "Prototype Party Comment Trigger");
                root.transform.position = new Vector3(-5f, 0f, -5f);
            }

            BoxCollider trigger = root.GetComponent<BoxCollider>();
            if (trigger == null)
            {
                trigger = root.AddComponent<BoxCollider>();
            }
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1f, 0f);
            trigger.size = new Vector3(2.4f, 2f, 2.4f);

            PartyCommentTrigger comment =
                root.GetComponent<PartyCommentTrigger>();
            if (comment == null)
            {
                comment = root.AddComponent<PartyCommentTrigger>();
            }
            comment.Configure(
                "cheat_room_memory_stone_approach",
                WorldText(
                    "party_comment.prototype_jonah.speaker",
                    "Jonah",
                    "Jonah"),
                WorldText(
                    "party_comment.prototype_jonah.memory_stone",
                    "Even here, someone tried to erase a name instead of answering it.",
                    "Anche qui qualcuno ha provato a cancellare un nome invece di rispondergli."),
                true,
                "jonah",
                Array.Empty<string>(),
                state,
                party,
                progress,
                promptView,
                5f);
            return comment;
        }

        private static void ConfigureMapMarkers(
            MapAreaDefinition area)
        {
            var markers = new List<MapMarkerDefinition>(area.Markers);
            UpsertMarker(
                markers,
                "memory_stone",
                "marker.memory_stone.name",
                "Memory Stone",
                "Pietra della memoria",
                "marker.memory_stone.description",
                "A weathered inscription found along the prototype route.",
                "Un'iscrizione consunta trovata lungo il percorso prototipo.",
                new Vector3(-9f, 0.8f, -5f),
                MapMarkerCategory.Landmark,
                new Color(0.06f, 0.68f, 0.68f, 1f));
            UpsertMarker(
                markers,
                "route_rest_site",
                "marker.route_rest_site.name",
                "Route Rest Site",
                "Luogo di sosta",
                "marker.route_rest_site.description",
                "A safe place where the active Party can recover.",
                "Un luogo sicuro dove il Party attivo pu\u00f2 recuperare.",
                new Vector3(-9f, 0.4f, 2f),
                MapMarkerCategory.Service,
                new Color(0.82f, 0.5f, 0.12f, 1f));
            UpsertMarker(
                markers,
                "route_shortcut",
                "marker.route_shortcut.name",
                "Maintenance Shortcut",
                "Scorciatoia di manutenzione",
                "marker.route_shortcut.description",
                "A gate that permanently opens a shorter passage.",
                "Un cancello che apre permanentemente un passaggio pi\u00f9 breve.",
                new Vector3(9f, 1f, -1f),
                MapMarkerCategory.Landmark,
                new Color(0.78f, 0.63f, 0.36f, 1f));
            area.SetMarkers(markers);
        }

        private static void UpsertMarker(
            List<MapMarkerDefinition> markers,
            string markerId,
            string nameKey,
            string englishName,
            string italianName,
            string descriptionKey,
            string englishDescription,
            string italianDescription,
            Vector3 worldPosition,
            MapMarkerCategory category,
            Color color)
        {
            MapMarkerDefinition marker = null;
            for (int i = 0; i < markers.Count; i++)
            {
                if (markers[i] != null &&
                    string.Equals(
                        markers[i].MarkerId,
                        markerId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    marker = markers[i];
                    break;
                }
            }
            if (marker == null)
            {
                marker = new MapMarkerDefinition();
                markers.Add(marker);
            }
            marker.Configure(
                markerId,
                nameKey,
                englishName,
                italianName,
                descriptionKey,
                englishDescription,
                italianDescription,
                worldPosition,
                category,
                color,
                false);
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
            PrimitiveType primitiveType,
            bool removeCollider)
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
            if (removeCollider)
            {
                Collider collider = child.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.DestroyImmediate(collider);
                }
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

        private static LocalizedWorldText WorldText(
            string key,
            string english,
            string italian)
        {
            var text = new LocalizedWorldText();
            text.Configure(key, english, italian, "UI_Exploration");
            return text;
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
                if (emissionMultiplier > 0f)
                {
                    material.EnableKeyword("_EMISSION");
                }
                else
                {
                    material.DisableKeyword("_EMISSION");
                }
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
                    ["poi.inspect"] = Pair(
                        "Inspect {0}",
                        "Esamina {0}"),
                    ["poi.unavailable"] = Pair(
                        "This point of interest cannot be examined.",
                        "Questo punto di interesse non pu\u00f2 essere esaminato."),
                    ["poi.discovered"] = Pair(
                        "Point of interest discovered: {0}. {1}",
                        "Punto di interesse scoperto: {0}. {1}"),
                    ["poi.inspected"] = Pair(
                        "{0}: {1}",
                        "{0}: {1}"),
                    ["shortcut.open"] = Pair(
                        "Open {0}",
                        "Apri {0}"),
                    ["shortcut.unavailable"] = Pair(
                        "This shortcut cannot be opened.",
                        "Questa scorciatoia non pu\u00f2 essere aperta."),
                    ["shortcut.already_open"] = Pair(
                        "The shortcut is already open.",
                        "La scorciatoia \u00e8 gi\u00e0 aperta."),
                    ["shortcut.opened"] = Pair(
                        "Shortcut opened: {0}.",
                        "Scorciatoia aperta: {0}."),
                    ["rest_site.rest"] = Pair(
                        "Rest at {0}",
                        "Riposa presso {0}"),
                    ["rest_site.recovered"] = Pair(
                        "The party rested at {0}. HP and conditions were fully restored.",
                        "Il party ha riposato presso {0}. Gli HP e le condizioni sono stati ripristinati completamente."),
                    ["rest_site.already_full"] = Pair(
                        "The party does not need to recover.",
                        "Il party non ha bisogno di cure."),
                    ["rest_site.no_party"] = Pair(
                        "There is no active party to recover.",
                        "Non c'\u00e8 un party attivo da curare."),
                    ["rest_site.unavailable"] = Pair(
                        "This rest site is unavailable.",
                        "Questo luogo di sosta non \u00e8 disponibile."),
                    ["party_comment.format"] = Pair(
                        "{0}: {1}",
                        "{0}: {1}"),
                    ["poi.prototype_memory_stone.name"] = Pair(
                        "Weathered Memory Stone",
                        "Pietra della memoria consunta"),
                    ["poi.prototype_memory_stone.description"] = Pair(
                        "Most of the inscription was removed, but one name resisted the chisel.",
                        "Quasi tutta l'iscrizione \u00e8 stata rimossa, ma un nome ha resistito allo scalpello."),
                    ["shortcut.prototype_route_gate.name"] = Pair(
                        "Maintenance Gate",
                        "Cancello di manutenzione"),
                    ["rest_site.prototype_route.name"] = Pair(
                        "Route Rest Site",
                        "Luogo di sosta del percorso"),
                    ["party_comment.prototype_jonah.speaker"] = Pair(
                        "Jonah",
                        "Jonah"),
                    ["party_comment.prototype_jonah.memory_stone"] = Pair(
                        "Even here, someone tried to erase a name instead of answering it.",
                        "Anche qui qualcuno ha provato a cancellare un nome invece di rispondergli.")
                });
            SetStringTableEntries(
                "UI_GameMenu",
                new Dictionary<string, LocalizedPair>
                {
                    ["marker.memory_stone.name"] = Pair(
                        "Memory Stone",
                        "Pietra della memoria"),
                    ["marker.memory_stone.description"] = Pair(
                        "A weathered inscription found along the prototype route.",
                        "Un'iscrizione consunta trovata lungo il percorso prototipo."),
                    ["marker.route_rest_site.name"] = Pair(
                        "Route Rest Site",
                        "Luogo di sosta"),
                    ["marker.route_rest_site.description"] = Pair(
                        "A safe place where the active Party can recover.",
                        "Un luogo sicuro dove il Party attivo pu\u00f2 recuperare."),
                    ["marker.route_shortcut.name"] = Pair(
                        "Maintenance Shortcut",
                        "Scorciatoia di manutenzione"),
                    ["marker.route_shortcut.description"] = Pair(
                        "A gate that permanently opens a shorter passage.",
                        "Un cancello che apre permanentemente un passaggio pi\u00f9 breve.")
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
