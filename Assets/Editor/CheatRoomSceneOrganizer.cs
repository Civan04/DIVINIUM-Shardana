using System;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CheatRoomSceneOrganizer
    {
        public const string ScenePath =
            "Assets/Scenes/CheatRoom.unity";
        public const string CoreRootName = "00 - Core Systems";
        public const string InterfaceRootName = "01 - Interface";
        public const string RoomRootName = "Prototype Cheat Room";
        public const string CombatRootName = "Prototype Combat Tests";
        public const string DialogueRootName =
            "Prototype Dialogue and World Tests";
        public const string ExplorationRootName =
            "Prototype Exploration Tests";
        public const string StoryRootName = "Prototype Story Tests";
        public const string PuzzleRootName =
            "Prototype Puzzle and Investigation Tests";
        public const string MovementRootName =
            "Prototype Movement and Camera Tests";
        public const string PersistenceRootName =
            "Prototype Persistence and Transition Tests";
        public const string EconomyRootName =
            "Prototype Economy and Rest Tests";

        public const string PlayerSpawnAnchorName =
            "Anchor - Player Spawn";
        public const string WalkStartAnchorName =
            "Anchor - Walk Start";
        public const string RunStartAnchorName =
            "Anchor - Run Start";
        public const string GuideInteractionAnchorName =
            "Anchor - Guide Interaction";
        public const string TopDownEntryAnchorName =
            "Anchor - Top Down Entry";
        public const string CloseCameraEntryAnchorName =
            "Anchor - Close Camera Entry";
        public const string SaveTestAnchorName =
            "Anchor - Save Test";
        public const string OcclusionTestAnchorName =
            "Anchor - Camera Occlusion";
        public const string OcclusionObstacleName =
            "Camera Occlusion Test Wall";

        public static readonly Vector3 CombatRoomCenter =
            new Vector3(-26f, 0f, 26f);
        public static readonly Vector3 DialogueRoomCenter =
            new Vector3(0f, 0f, 26f);
        public static readonly Vector3 ExplorationRoomCenter =
            new Vector3(26f, 0f, 26f);
        public static readonly Vector3 PuzzleRoomCenter =
            new Vector3(-26f, 0f, 0f);
        public static readonly Vector3 HubCenter = Vector3.zero;
        public static readonly Vector3 StoryRoomCenter =
            new Vector3(26f, 0f, 0f);
        public static readonly Vector3 MovementRoomCenter =
            new Vector3(-26f, 0f, -26f);
        public static readonly Vector3 PersistenceRoomCenter =
            new Vector3(0f, 0f, -26f);
        public static readonly Vector3 EconomyRoomCenter =
            new Vector3(26f, 0f, -26f);

        private const string ThemePath =
            "Assets/Art/UI/DiviniumUiTheme.asset";
        private const string MapAreaPath =
            "Assets/Mapping/Prototype/MapArea_GameplayCheatRoom.asset";
        private const string FloorMaterialPath =
            "Assets/Gameplay/Prototype/MAT_FloorStone.mat";
        private const string WallMaterialPath =
            "Assets/Gameplay/Prototype/MAT_WallStone.mat";
        private const string GoldMaterialPath =
            "Assets/Gameplay/Prototype/MAT_GoldAccent.mat";
        private const string TealMaterialPath =
            "Assets/Gameplay/Prototype/MAT_TealAccent.mat";
        private const string BurgundyMaterialPath =
            "Assets/Gameplay/Prototype/MAT_BurgundyAccent.mat";

        private const string ArchitectureGroupName =
            "00 - Modular Architecture";
        private const string LegacyArchitectureGroupName =
            "98 - Legacy Architecture (Disabled)";
        private const string LightingGroupName =
            "99 - Legacy Lighting (Disabled)";
        private const string HubGroupName = "10 - Central Hub";
        private const string BasicInteractionGroupName =
            "20 - Dialogue and World Controls";
        private const string CameraGroupName = "30 - Camera Tests";
        private const string EconomyGroupName = "40 - Economy and Rest";
        private const string AreaGuideGroupName = "90 - Area Guides";
        private const string GeneratedFacilityName =
            "Generated Modular Facility";
        private const float RoomSpacing = 26f;
        private const float RoomSize = 20f;
        private const float DoorWidth = 6f;
        private const float FloorThickness = 0.4f;
        private const float WallHeight = 1.6f;
        private const float WallThickness = 0.45f;

        private sealed class RoomSpec
        {
            public readonly string Name;
            public readonly Vector2Int Grid;
            public readonly Vector3 Center;
            public readonly string AccentMaterialPath;
            public readonly Color LightColor;

            public RoomSpec(
                string name,
                Vector2Int grid,
                Vector3 center,
                string accentMaterialPath,
                Color lightColor)
            {
                Name = name;
                Grid = grid;
                Center = center;
                AccentMaterialPath = accentMaterialPath;
                LightColor = lightColor;
            }
        }

        private static readonly RoomSpec[] Rooms =
        {
            new RoomSpec(
                "Combat Room",
                new Vector2Int(-1, 1),
                CombatRoomCenter,
                BurgundyMaterialPath,
                new Color32(180, 76, 88, 255)),
            new RoomSpec(
                "Dialogue and World Room",
                new Vector2Int(0, 1),
                DialogueRoomCenter,
                TealMaterialPath,
                new Color32(88, 150, 142, 255)),
            new RoomSpec(
                "Exploration Room",
                new Vector2Int(1, 1),
                ExplorationRoomCenter,
                TealMaterialPath,
                new Color32(87, 145, 116, 255)),
            new RoomSpec(
                "Puzzle and Investigation Room",
                new Vector2Int(-1, 0),
                PuzzleRoomCenter,
                TealMaterialPath,
                new Color32(75, 107, 178, 255)),
            new RoomSpec(
                "Central Hub",
                Vector2Int.zero,
                HubCenter,
                GoldMaterialPath,
                new Color32(199, 161, 91, 255)),
            new RoomSpec(
                "Story Room",
                new Vector2Int(1, 0),
                StoryRoomCenter,
                GoldMaterialPath,
                new Color32(199, 161, 91, 255)),
            new RoomSpec(
                "Movement and Camera Room",
                new Vector2Int(-1, -1),
                MovementRoomCenter,
                TealMaterialPath,
                new Color32(84, 134, 150, 255)),
            new RoomSpec(
                "Persistence and Transition Room",
                new Vector2Int(0, -1),
                PersistenceRoomCenter,
                GoldMaterialPath,
                new Color32(182, 145, 83, 255)),
            new RoomSpec(
                "Economy and Rest Room",
                new Vector2Int(1, -1),
                EconomyRoomCenter,
                GoldMaterialPath,
                new Color32(172, 119, 68, 255))
        };

        private static readonly string[] CoreObjects =
        {
            "Main Camera",
            "Directional Light",
            "Game Save System",
            "Player State",
            "Dialogue System",
            "World Environment",
            "Combat System"
        };

        private static readonly string[] InterfaceObjects =
        {
            "Gameplay HUD",
            "Game Menu",
            "Pause Menu",
            "Shop UI",
            "Game Over UI"
        };

        private static readonly string[] ArchitectureObjects =
        {
            "Floor",
            "Central Path",
            "North Wall",
            "South Wall",
            "East Wall",
            "West Wall",
            "North-East Column",
            "North-West Column",
            "East Plinth",
            "West Plinth"
        };

        private static readonly string[] LightingObjects =
        {
            "Gold Room Light",
            "Teal Room Light"
        };

        private static readonly string[] BasicInteractionObjects =
        {
            "Guide Beacon",
            "Shard Console",
            "Weather Terminal"
        };

        private static readonly string[] CameraObjects =
        {
            "Top-Down Camera Zone",
            "Top-Down Zone Pad",
            "Close Camera Zone",
            "Close Zone Pad"
        };

        private static readonly string[] EconomyObjects =
        {
            "salinas Shop Terminal",
            "donigala Shop Terminal",
            "maimoni Shop Terminal",
            "salinas Inn Terminal",
            "donigala Inn Terminal",
            "maimoni Inn Terminal"
        };

        private static readonly string[] CombatObjects =
        {
            "Combat Trial Console",
            "Prototype Visible Enemy",
            "Prototype Visible Enemy Patrol Route",
            "Prototype Respawning Enemy",
            "Prototype Respawning Enemy Patrol Route"
        };

        private static readonly string[] ExplorationObjects =
        {
            "Prototype Sparkling Pickup",
            "Prototype Route Shortcut",
            "Prototype Memory Stone POI",
            "Prototype Party Comment Trigger"
        };

        private static readonly string[] StoryObjects =
        {
            "Story Flow",
            "Prototype Story Memory",
            "Prototype Story Route Gate"
        };

        private static readonly string[] PersistenceObjects =
        {
            "Prototype Checkpoint",
            "Prototype Story Route Arrival",
            "Prototype Story Route Exit"
        };

        private static readonly string[] PuzzleObjects =
        {
            "Prototype Seal Sequence Puzzle",
            "Prototype Hydraulic Puzzle",
            "Prototype Evidence Worn Sequence",
            "Prototype Evidence Channel Geometry",
            "Prototype Evidence Sluice Record",
            "Prototype Investigation Board",
            "Prototype Investigation Gate"
        };

        [MenuItem("DIVINIUM/Cheat Room/Organize Scene")]
        public static void OrganizeScene()
        {
            Scene scene = EditorSceneManager.OpenScene(
                ScenePath,
                OpenSceneMode.Single);

            Transform core = EnsureRoot(scene, CoreRootName);
            Transform interfaceRoot = EnsureRoot(
                scene,
                InterfaceRootName);
            Transform room = RequireSceneObject(
                scene,
                RoomRootName).transform;
            room.SetParent(null, true);

            ReparentNamed(scene, core, CoreObjects);
            ReparentPlayer(scene, core);
            ReparentNamed(scene, interfaceRoot, InterfaceObjects);

            Transform architecture = EnsureSceneGroup(
                scene,
                room,
                ArchitectureGroupName,
                "00 - Architecture");
            Transform legacyArchitecture = EnsureChild(
                architecture,
                LegacyArchitectureGroupName);
            Transform lighting = EnsureSceneGroup(
                scene,
                room,
                LightingGroupName,
                "10 - Lighting");
            Transform hub = EnsureChild(room, HubGroupName);
            Transform interactions = EnsureSceneGroup(
                scene,
                room,
                DialogueRootName,
                BasicInteractionGroupName);
            Transform combat = EnsureSceneGroup(
                scene,
                room,
                CombatRootName);
            Transform exploration = EnsureSceneGroup(
                scene,
                room,
                ExplorationRootName);
            Transform puzzles = EnsureSceneGroup(
                scene,
                room,
                PuzzleRootName);
            Transform story = EnsureSceneGroup(
                scene,
                room,
                StoryRootName);
            Transform cameras = EnsureSceneGroup(
                scene,
                room,
                MovementRootName,
                CameraGroupName);
            Transform persistence = EnsureSceneGroup(
                scene,
                room,
                PersistenceRootName);
            Transform economy = EnsureSceneGroup(
                scene,
                room,
                EconomyRootName,
                EconomyGroupName);
            Transform guides = EnsureChild(room, AreaGuideGroupName);

            ReparentNamed(scene, legacyArchitecture, ArchitectureObjects);
            ReparentNamed(scene, lighting, LightingObjects);
            ReparentNamed(scene, interactions, BasicInteractionObjects);
            ReparentNamed(scene, cameras, CameraObjects);
            ReparentNamed(scene, economy, EconomyObjects);
            ReparentNamed(
                scene,
                economy,
                new[] { "Prototype Route Rest Site" });
            ReparentNamed(scene, combat, CombatObjects);
            ReparentNamed(scene, exploration, ExplorationObjects);
            ReparentNamed(scene, story, StoryObjects);
            ReparentNamed(scene, puzzles, PuzzleObjects);
            ReparentNamed(scene, persistence, PersistenceObjects);

            legacyArchitecture.gameObject.SetActive(false);
            lighting.gameObject.SetActive(false);
            BuildModularFacility(architecture);
            ArrangeInteractiveStations(scene);
            BuildOcclusionTestStation(cameras);
            BuildTestAnchors(hub, interactions, cameras, persistence);
            BuildAreaGuides(guides);
            ConfigureMapArea();
            UpdateLegacySceneExit(scene);
            SetRootOrder(
                core,
                interfaceRoot,
                room);
            SetRootOrder(
                architecture,
                hub,
                combat,
                interactions,
                exploration,
                puzzles,
                story,
                cameras,
                persistence,
                economy,
                guides,
                lighting);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log(
                "CheatRoom rebuilt as a modular 3x3 test facility with " +
                "eight dedicated feature rooms and a central hub.");
        }

        public static void OrganizeFromCommandLine()
        {
            OrganizeScene();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        private static void ArrangeInteractiveStations(Scene scene)
        {
            SetWorldXZ(
                scene,
                "Player",
                HubCenter.x,
                HubCenter.z);

            SetWorldXZ(
                scene,
                "Guide Beacon",
                DialogueRoomCenter.x - 5f,
                DialogueRoomCenter.z + 1.5f);
            SetWorldXZ(
                scene,
                "Shard Console",
                DialogueRoomCenter.x,
                DialogueRoomCenter.z + 2f);
            SetWorldXZ(
                scene,
                "Weather Terminal",
                DialogueRoomCenter.x + 5f,
                DialogueRoomCenter.z + 1.5f);

            SetWorldXZ(
                scene,
                "salinas Shop Terminal",
                EconomyRoomCenter.x - 5f,
                EconomyRoomCenter.z + 3f);
            SetWorldXZ(
                scene,
                "donigala Shop Terminal",
                EconomyRoomCenter.x,
                EconomyRoomCenter.z + 3f);
            SetWorldXZ(
                scene,
                "maimoni Shop Terminal",
                EconomyRoomCenter.x + 5f,
                EconomyRoomCenter.z + 3f);
            SetWorldXZ(
                scene,
                "salinas Inn Terminal",
                EconomyRoomCenter.x - 5f,
                EconomyRoomCenter.z - 3f);
            SetWorldXZ(
                scene,
                "donigala Inn Terminal",
                EconomyRoomCenter.x,
                EconomyRoomCenter.z - 3f);
            SetWorldXZ(
                scene,
                "maimoni Inn Terminal",
                EconomyRoomCenter.x + 5f,
                EconomyRoomCenter.z - 3f);
            SetWorldXZ(
                scene,
                "Prototype Route Rest Site",
                EconomyRoomCenter.x - 6.5f,
                EconomyRoomCenter.z);

            SetWorldXZ(
                scene,
                "Combat Trial Console",
                CombatRoomCenter.x,
                CombatRoomCenter.z + 6f);
            MoveWithCompanion(
                scene,
                "Prototype Visible Enemy",
                "Prototype Visible Enemy Patrol Route",
                CombatRoomCenter + new Vector3(-4f, 0f, -1f));
            MoveWithCompanion(
                scene,
                "Prototype Respawning Enemy",
                "Prototype Respawning Enemy Patrol Route",
                CombatRoomCenter + new Vector3(4f, 0f, -1f));

            SetWorldXZ(
                scene,
                "Prototype Sparkling Pickup",
                ExplorationRoomCenter.x - 4f,
                ExplorationRoomCenter.z + 3f);
            SetWorldXZ(
                scene,
                "Prototype Route Shortcut",
                ExplorationRoomCenter.x + 4f,
                ExplorationRoomCenter.z + 3f);
            SetWorldXZ(
                scene,
                "Prototype Memory Stone POI",
                ExplorationRoomCenter.x - 4f,
                ExplorationRoomCenter.z - 3f);
            SetWorldXZ(
                scene,
                "Prototype Party Comment Trigger",
                ExplorationRoomCenter.x + 4f,
                ExplorationRoomCenter.z - 3f);

            SetWorldXZ(
                scene,
                "Prototype Seal Sequence Puzzle",
                PuzzleRoomCenter.x - 5f,
                PuzzleRoomCenter.z + 4f);
            SetWorldXZ(
                scene,
                "Prototype Hydraulic Puzzle",
                PuzzleRoomCenter.x + 5f,
                PuzzleRoomCenter.z + 4f);
            SetWorldXZ(
                scene,
                "Prototype Investigation Board",
                PuzzleRoomCenter.x,
                PuzzleRoomCenter.z);
            SetWorldXZ(
                scene,
                "Prototype Evidence Worn Sequence",
                PuzzleRoomCenter.x - 5f,
                PuzzleRoomCenter.z - 4f);
            SetWorldXZ(
                scene,
                "Prototype Evidence Channel Geometry",
                PuzzleRoomCenter.x,
                PuzzleRoomCenter.z - 4f);
            SetWorldXZ(
                scene,
                "Prototype Evidence Sluice Record",
                PuzzleRoomCenter.x + 5f,
                PuzzleRoomCenter.z - 4f);
            SetWorldXZ(
                scene,
                "Prototype Investigation Gate",
                PuzzleRoomCenter.x,
                PuzzleRoomCenter.z + 8f);

            SetWorldXZ(
                scene,
                "Story Flow",
                StoryRoomCenter.x,
                StoryRoomCenter.z);
            SetWorldXZ(
                scene,
                "Prototype Story Memory",
                StoryRoomCenter.x - 4f,
                StoryRoomCenter.z + 2f);
            SetWorldXZ(
                scene,
                "Prototype Story Route Gate",
                StoryRoomCenter.x + 4f,
                StoryRoomCenter.z + 2f);

            SetWorldXZ(
                scene,
                "Top-Down Camera Zone",
                MovementRoomCenter.x - 5f,
                MovementRoomCenter.z + 1f);
            SetWorldXZ(
                scene,
                "Top-Down Zone Pad",
                MovementRoomCenter.x - 5f,
                MovementRoomCenter.z + 1f);
            SetWorldXZ(
                scene,
                "Close Camera Zone",
                MovementRoomCenter.x + 5f,
                MovementRoomCenter.z + 1f);
            SetWorldXZ(
                scene,
                "Close Zone Pad",
                MovementRoomCenter.x + 5f,
                MovementRoomCenter.z + 1f);

            SetWorldXZ(
                scene,
                "Prototype Checkpoint",
                PersistenceRoomCenter.x - 5f,
                PersistenceRoomCenter.z + 2f);
            SetWorldXZ(
                scene,
                "Prototype Story Route Arrival",
                PersistenceRoomCenter.x,
                PersistenceRoomCenter.z + 2f);
            SetWorldXZ(
                scene,
                "Prototype Story Route Exit",
                PersistenceRoomCenter.x + 5f,
                PersistenceRoomCenter.z + 2f);
        }

        private static void BuildModularFacility(Transform architecture)
        {
            Transform existing = FindDirectChild(
                architecture,
                GeneratedFacilityName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            Transform facility = EnsureChild(
                architecture,
                GeneratedFacilityName);
            Transform roomShells = EnsureChild(facility, "00 - Room Shells");
            Transform corridors = EnsureChild(facility, "10 - Corridors");

            Material floorMaterial = RequireAsset<Material>(
                FloorMaterialPath);
            Material wallMaterial = RequireAsset<Material>(
                WallMaterialPath);
            Material corridorAccent = RequireAsset<Material>(
                GoldMaterialPath);

            for (int i = 0; i < Rooms.Length; i++)
            {
                RoomSpec room = Rooms[i];
                Material accentMaterial = RequireAsset<Material>(
                    room.AccentMaterialPath);
                BuildRoomShell(
                    roomShells,
                    room,
                    floorMaterial,
                    wallMaterial,
                    accentMaterial);

                RoomSpec east = FindRoom(room.Grid + Vector2Int.right);
                if (east != null)
                {
                    BuildCorridor(
                        corridors,
                        room,
                        east,
                        true,
                        floorMaterial,
                        wallMaterial,
                        corridorAccent);
                }

                RoomSpec north = FindRoom(room.Grid + Vector2Int.up);
                if (north != null)
                {
                    BuildCorridor(
                        corridors,
                        room,
                        north,
                        false,
                        floorMaterial,
                        wallMaterial,
                        corridorAccent);
                }
            }
        }

        private static void BuildRoomShell(
            Transform parent,
            RoomSpec room,
            Material floorMaterial,
            Material wallMaterial,
            Material accentMaterial)
        {
            Transform shell = EnsureChild(parent, room.Name + " Shell");
            shell.localPosition = room.Center;

            CreatePrimitive(
                shell,
                "Floor - " + room.Name,
                PrimitiveType.Cube,
                new Vector3(0f, -FloorThickness * 0.5f, 0f),
                new Vector3(RoomSize, FloorThickness, RoomSize),
                floorMaterial,
                true);
            CreatePrimitive(
                shell,
                "Accent - " + room.Name,
                PrimitiveType.Cube,
                new Vector3(0f, 0.025f, 0f),
                new Vector3(4.5f, 0.05f, 4.5f),
                accentMaterial,
                false);

            BuildRoomWall(
                shell,
                "North",
                Vector3.forward,
                HasRoom(room.Grid + Vector2Int.up),
                wallMaterial);
            BuildRoomWall(
                shell,
                "South",
                Vector3.back,
                HasRoom(room.Grid + Vector2Int.down),
                wallMaterial);
            BuildRoomWall(
                shell,
                "East",
                Vector3.right,
                HasRoom(room.Grid + Vector2Int.right),
                wallMaterial);
            BuildRoomWall(
                shell,
                "West",
                Vector3.left,
                HasRoom(room.Grid + Vector2Int.left),
                wallMaterial);

            CreateRoomLight(shell, room);
        }

        private static void BuildRoomWall(
            Transform parent,
            string side,
            Vector3 direction,
            bool hasDoor,
            Material material)
        {
            bool horizontal = Mathf.Abs(direction.z) > 0.5f;
            Vector3 edge = direction * (RoomSize * 0.5f);
            edge.y = WallHeight * 0.5f;
            if (!hasDoor)
            {
                CreatePrimitive(
                    parent,
                    "Wall - " + side,
                    PrimitiveType.Cube,
                    edge,
                    horizontal
                        ? new Vector3(
                            RoomSize,
                            WallHeight,
                            WallThickness)
                        : new Vector3(
                            WallThickness,
                            WallHeight,
                            RoomSize),
                    material,
                    true);
                return;
            }

            float segmentLength = (RoomSize - DoorWidth) * 0.5f;
            float segmentOffset = DoorWidth * 0.5f +
                segmentLength * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                float offset = i == 0 ? -segmentOffset : segmentOffset;
                Vector3 position = edge + (horizontal
                    ? Vector3.right * offset
                    : Vector3.forward * offset);
                CreatePrimitive(
                    parent,
                    "Wall - " + side + " " + (i + 1),
                    PrimitiveType.Cube,
                    position,
                    horizontal
                        ? new Vector3(
                            segmentLength,
                            WallHeight,
                            WallThickness)
                        : new Vector3(
                            WallThickness,
                            WallHeight,
                            segmentLength),
                    material,
                    true);
            }
        }

        private static void BuildCorridor(
            Transform parent,
            RoomSpec from,
            RoomSpec to,
            bool horizontal,
            Material floorMaterial,
            Material wallMaterial,
            Material accentMaterial)
        {
            string corridorName = "Corridor - " + from.Name +
                " to " + to.Name;
            Transform corridor = EnsureChild(parent, corridorName);
            corridor.localPosition = (from.Center + to.Center) * 0.5f;
            float length = RoomSpacing - RoomSize + WallThickness;
            Vector3 floorScale = horizontal
                ? new Vector3(length, FloorThickness, DoorWidth)
                : new Vector3(DoorWidth, FloorThickness, length);
            CreatePrimitive(
                corridor,
                "Floor",
                PrimitiveType.Cube,
                new Vector3(0f, -FloorThickness * 0.5f, 0f),
                floorScale,
                floorMaterial,
                true);

            Vector3 accentScale = horizontal
                ? new Vector3(length, 0.05f, 0.2f)
                : new Vector3(0.2f, 0.05f, length);
            CreatePrimitive(
                corridor,
                "Guide Line",
                PrimitiveType.Cube,
                new Vector3(0f, 0.025f, 0f),
                accentScale,
                accentMaterial,
                false);

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Vector3 railPosition = horizontal
                    ? new Vector3(
                        0f,
                        WallHeight * 0.35f,
                        side * DoorWidth * 0.5f)
                    : new Vector3(
                        side * DoorWidth * 0.5f,
                        WallHeight * 0.35f,
                        0f);
                Vector3 railScale = horizontal
                    ? new Vector3(
                        length,
                        WallHeight * 0.7f,
                        WallThickness)
                    : new Vector3(
                        WallThickness,
                        WallHeight * 0.7f,
                        length);
                CreatePrimitive(
                    corridor,
                    "Rail " + (i + 1),
                    PrimitiveType.Cube,
                    railPosition,
                    railScale,
                    wallMaterial,
                    true);
            }
        }

        private static void CreateRoomLight(
            Transform parent,
            RoomSpec room)
        {
            GameObject lightObject = new GameObject("Light - " + room.Name);
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = new Vector3(0f, 5.5f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = room.LightColor;
            light.intensity = 2.1f;
            light.range = 15f;
            light.shadows = LightShadows.None;
        }

        private static Transform CreatePrimitive(
            Transform parent,
            string name,
            PrimitiveType primitiveType,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool keepCollider)
        {
            GameObject gameObject = GameObject.CreatePrimitive(primitiveType);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localRotation = Quaternion.identity;
            gameObject.transform.localScale = localScale;
            Renderer renderer = gameObject.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
            if (!keepCollider)
            {
                Collider collider = gameObject.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.DestroyImmediate(collider);
                }
            }
            return gameObject.transform;
        }

        private static RoomSpec FindRoom(Vector2Int grid)
        {
            for (int i = 0; i < Rooms.Length; i++)
            {
                if (Rooms[i].Grid == grid)
                {
                    return Rooms[i];
                }
            }
            return null;
        }

        private static bool HasRoom(Vector2Int grid)
        {
            return FindRoom(grid) != null;
        }

        private static void BuildTestAnchors(
            Transform hub,
            Transform interactions,
            Transform cameras,
            Transform persistence)
        {
            ConfigureAnchor(hub, PlayerSpawnAnchorName, HubCenter);
            ConfigureAnchor(
                cameras,
                WalkStartAnchorName,
                MovementRoomCenter + new Vector3(-5f, 0f, -6f));
            ConfigureAnchor(
                cameras,
                RunStartAnchorName,
                MovementRoomCenter + new Vector3(5f, 0f, -6f));
            ConfigureAnchor(
                interactions,
                GuideInteractionAnchorName,
                DialogueRoomCenter + new Vector3(-5f, 0f, -0.2f));
            ConfigureAnchor(
                cameras,
                TopDownEntryAnchorName,
                MovementRoomCenter + new Vector3(-5f, 0f, -0.8f));
            ConfigureAnchor(
                cameras,
                CloseCameraEntryAnchorName,
                MovementRoomCenter + new Vector3(5f, 0f, -0.8f));
            ConfigureAnchor(
                cameras,
                OcclusionTestAnchorName,
                MovementRoomCenter + new Vector3(0f, 0f, 6f));
            ConfigureAnchor(
                persistence,
                SaveTestAnchorName,
                PersistenceRoomCenter + new Vector3(0f, 0f, -3f));
        }

        private static void BuildOcclusionTestStation(Transform parent)
        {
            Material wallMaterial = RequireAsset<Material>(WallMaterialPath);
            Material accentMaterial = RequireAsset<Material>(TealMaterialPath);
            ConfigureStationPrimitive(
                parent,
                OcclusionObstacleName,
                MovementRoomCenter + new Vector3(0f, 3f, 1.8f),
                new Vector3(4.5f, 6f, 0.6f),
                wallMaterial,
                true);
            ConfigureStationPrimitive(
                parent,
                "Camera Occlusion Test Pad",
                MovementRoomCenter + new Vector3(0f, 0.03f, 6f),
                new Vector3(3.2f, 0.06f, 2.4f),
                accentMaterial,
                false);
        }

        private static void ConfigureStationPrimitive(
            Transform parent,
            string name,
            Vector3 worldPosition,
            Vector3 scale,
            Material material,
            bool keepCollider)
        {
            Transform value = FindDirectChild(parent, name);
            if (value == null)
            {
                value = GameObject.CreatePrimitive(PrimitiveType.Cube)
                    .transform;
                value.name = name;
                value.SetParent(parent, true);
            }
            value.position = worldPosition;
            value.rotation = Quaternion.identity;
            value.localScale = scale;

            Renderer renderer = value.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
            Collider collider = value.GetComponent<Collider>();
            if (keepCollider && collider == null)
            {
                value.gameObject.AddComponent<BoxCollider>();
            }
            else if (!keepCollider && collider != null)
            {
                Object.DestroyImmediate(collider);
            }
        }

        private static void ConfigureAnchor(
            Transform parent,
            string name,
            Vector3 worldPosition)
        {
            Transform anchor = FindDirectChild(parent, name);
            if (anchor == null)
            {
                anchor = new GameObject(name).transform;
                anchor.SetParent(parent, false);
            }
            anchor.position = worldPosition;
            anchor.rotation = Quaternion.identity;
            anchor.localScale = Vector3.one;
        }

        private static void ConfigureMapArea()
        {
            MapAreaDefinition area = AssetDatabase.LoadAssetAtPath<
                MapAreaDefinition>(MapAreaPath);
            if (area == null)
            {
                throw new MissingReferenceException(
                    "CheatRoom map area is missing at " + MapAreaPath + ".");
            }

            area.Configure(
                area.AreaId,
                new Bounds(
                    new Vector3(0f, 3f, 0f),
                    new Vector3(76f, 8f, 76f)),
                8f,
                48f,
                area.RevealRadius,
                area.FogResolution,
                area.CameraBackground);

            var serializedArea = new SerializedObject(area);
            SerializedProperty markers = serializedArea.FindProperty("markers");
            for (int i = 0; i < markers.arraySize; i++)
            {
                SerializedProperty marker = markers.GetArrayElementAtIndex(i);
                string markerId = marker.FindPropertyRelative("markerId")
                    .stringValue;
                if (!TryGetMarkerLayout(
                        markerId,
                        out Vector3 markerPosition,
                        out bool updateArrival,
                        out Vector3 arrivalPosition,
                        out float arrivalYaw))
                {
                    continue;
                }

                marker.FindPropertyRelative("worldPosition").vector3Value =
                    markerPosition;
                if (updateArrival)
                {
                    marker.FindPropertyRelative("fastTravelPoint").boolValue =
                        true;
                    marker.FindPropertyRelative(
                        "useCustomFastTravelArrival").boolValue = true;
                    marker.FindPropertyRelative(
                        "fastTravelArrivalPosition").vector3Value =
                        arrivalPosition;
                    marker.FindPropertyRelative(
                        "fastTravelArrivalYaw").floatValue = arrivalYaw;
                }
            }
            serializedArea.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(area);
        }

        private static bool TryGetMarkerLayout(
            string markerId,
            out Vector3 markerPosition,
            out bool updateArrival,
            out Vector3 arrivalPosition,
            out float arrivalYaw)
        {
            markerPosition = Vector3.zero;
            updateArrival = false;
            arrivalPosition = Vector3.zero;
            arrivalYaw = 0f;
            switch (markerId)
            {
                case "central_hall":
                    markerPosition = HubCenter + new Vector3(0f, 0.1f, 0f);
                    updateArrival = true;
                    arrivalPosition = HubCenter;
                    return true;
                case "shard_console":
                    markerPosition = DialogueRoomCenter +
                        new Vector3(0f, 0.7f, 2f);
                    updateArrival = true;
                    arrivalPosition = DialogueRoomCenter +
                        new Vector3(0f, 0f, -1.5f);
                    return true;
                case "weather_terminal":
                    markerPosition = DialogueRoomCenter +
                        new Vector3(5f, 0.7f, 1.5f);
                    updateArrival = true;
                    arrivalPosition = DialogueRoomCenter +
                        new Vector3(5f, 0f, -1.5f);
                    return true;
                case "memory_stone":
                    markerPosition = ExplorationRoomCenter +
                        new Vector3(-4f, 0.8f, -3f);
                    return true;
                case "route_rest_site":
                    markerPosition = EconomyRoomCenter +
                        new Vector3(-6.5f, 0.4f, 0f);
                    return true;
                case "route_shortcut":
                    markerPosition = ExplorationRoomCenter +
                        new Vector3(4f, 1f, 3f);
                    return true;
                default:
                    return false;
            }
        }

        private static void BuildAreaGuides(Transform parent)
        {
            DiviniumUiTheme theme = AssetDatabase.LoadAssetAtPath<
                DiviniumUiTheme>(ThemePath);
            Font font = theme != null ? theme.MenuFont : null;
            Color background = theme != null
                ? Color.Lerp(theme.Abyss, theme.Slate, 0.42f)
                : new Color32(25, 35, 55, 248);
            background.a = 0.96f;
            Color text = theme != null
                ? theme.PrimaryText
                : new Color32(243, 232, 206, 255);
            Color bronze = theme != null
                ? theme.Bronze
                : new Color32(169, 120, 60, 255);
            Color teal = theme != null
                ? theme.NaturalAccent
                : new Color32(88, 117, 109, 255);
            Color leviathan = theme != null
                ? theme.Leviathan
                : new Color32(37, 62, 120, 255);
            Color burgundy = new Color32(124, 54, 65, 255);

            ConfigureSign(
                parent,
                "Cheat Room Title Sign",
                "CHEAT ROOM HUB",
                new Vector3(0f, 2.65f, -8.9f),
                Quaternion.Euler(0f, 180f, 0f),
                new Vector2(560f, 90f),
                background,
                text,
                bronze,
                font,
                42);
            ConfigureSign(
                parent,
                "Combat Area Sign",
                "COMBAT",
                new Vector3(-26f, 2.65f, 16.55f),
                Quaternion.identity,
                new Vector2(420f, 72f),
                background,
                text,
                burgundy,
                font,
                36);
            ConfigureSign(
                parent,
                "World Controls Area Sign",
                "DIALOGUE & WORLD",
                new Vector3(0f, 2.65f, 16.55f),
                Quaternion.identity,
                new Vector2(500f, 72f),
                background,
                text,
                teal,
                font,
                32);
            ConfigureSign(
                parent,
                "Exploration Area Sign",
                "EXPLORATION",
                new Vector3(26f, 2.65f, 16.55f),
                Quaternion.identity,
                new Vector2(420f, 72f),
                background,
                text,
                teal,
                font,
                36);
            ConfigureSign(
                parent,
                "Puzzle Area Sign",
                "PUZZLES & CLUES",
                new Vector3(-16.55f, 2.65f, 0f),
                Quaternion.Euler(0f, -90f, 0f),
                new Vector2(460f, 72f),
                background,
                text,
                leviathan,
                font,
                32);
            ConfigureSign(
                parent,
                "Story Area Sign",
                "STORY",
                new Vector3(16.55f, 2.65f, 0f),
                Quaternion.Euler(0f, 90f, 0f),
                new Vector2(380f, 72f),
                background,
                text,
                bronze,
                font,
                36);
            ConfigureSign(
                parent,
                "Movement Area Sign",
                "MOVEMENT & CAMERA",
                new Vector3(-26f, 2.65f, -16.55f),
                Quaternion.Euler(0f, 180f, 0f),
                new Vector2(510f, 72f),
                background,
                text,
                teal,
                font,
                31);
            ConfigureSign(
                parent,
                "Camera Occlusion Sign",
                "CAMERA OCCLUSION",
                new Vector3(-26f, 2.45f, -18.25f),
                Quaternion.identity,
                new Vector2(470f, 68f),
                background,
                text,
                teal,
                font,
                30);
            ConfigureSign(
                parent,
                "Persistence Area Sign",
                "SAVE & TRANSITIONS",
                new Vector3(0f, 2.65f, -16.55f),
                Quaternion.Euler(0f, 180f, 0f),
                new Vector2(500f, 72f),
                background,
                text,
                bronze,
                font,
                31);
            ConfigureSign(
                parent,
                "Economy Area Sign",
                "SHOPS & INNS",
                new Vector3(26f, 2.65f, -16.55f),
                Quaternion.Euler(0f, 180f, 0f),
                new Vector2(440f, 72f),
                background,
                text,
                bronze,
                font,
                34);
        }

        private static void ConfigureSign(
            Transform parent,
            string objectName,
            string label,
            Vector3 worldPosition,
            Quaternion worldRotation,
            Vector2 size,
            Color backgroundColor,
            Color textColor,
            Color accentColor,
            Font font,
            int fontSize)
        {
            Transform existing = FindDirectChild(parent, objectName);
            RectTransform root = existing as RectTransform;
            if (existing != null && root == null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }
            if (root == null)
            {
                GameObject sign = new GameObject(
                    objectName,
                    typeof(RectTransform),
                    typeof(Canvas));
                root = sign.GetComponent<RectTransform>();
                root.SetParent(parent, false);
            }

            root.position = worldPosition;
            root.rotation = worldRotation;
            root.localScale = Vector3.one * 0.01f;
            root.sizeDelta = size;

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 2;

            Image background = EnsureImageChild(root, "Background");
            Stretch(background.rectTransform);
            background.color = backgroundColor;
            background.raycastTarget = false;

            Image accent = EnsureImageChild(root, "Accent");
            RectTransform accentRect = accent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(1f, 0f);
            accentRect.pivot = new Vector2(0.5f, 0f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(0f, 7f);
            accent.color = accentColor;
            accent.raycastTarget = false;

            Text text = EnsureTextChild(root, "Label");
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(16f, 10f);
            text.rectTransform.offsetMax = new Vector2(-16f, -8f);
            text.text = label;
            text.font = font != null
                ? font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = textColor;
            text.raycastTarget = false;
        }

        private static Image EnsureImageChild(
            Transform parent,
            string name)
        {
            Transform child = FindDirectChild(parent, name);
            if (child == null)
            {
                GameObject gameObject = new GameObject(
                    name,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                child = gameObject.transform;
                child.SetParent(parent, false);
            }
            return child.GetComponent<Image>() ??
                child.gameObject.AddComponent<Image>();
        }

        private static Text EnsureTextChild(
            Transform parent,
            string name)
        {
            Transform child = FindDirectChild(parent, name);
            if (child == null)
            {
                GameObject gameObject = new GameObject(
                    name,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Text));
                child = gameObject.transform;
                child.SetParent(parent, false);
            }
            return child.GetComponent<Text>() ??
                child.gameObject.AddComponent<Text>();
        }

        private static void UpdateLegacySceneExit(Scene scene)
        {
            GameObject exit = FindSceneObject(
                scene,
                "Prototype Story Route Exit");
            if (exit == null)
            {
                return;
            }

            StorySceneExitInteractable sceneExit =
                exit.GetComponent<StorySceneExitInteractable>();
            if (sceneExit == null ||
                !string.Equals(
                    sceneExit.DestinationSceneName,
                    "Gameplay",
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            SerializedObject serializedExit =
                new SerializedObject(sceneExit);
            serializedExit.FindProperty("destinationSceneName")
                .stringValue = "CheatRoom";
            serializedExit.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ReparentPlayer(Scene scene, Transform parent)
        {
            GameObject player = FindSceneObject(scene, "Player");
            if (player == null)
            {
                PlayerMotor motor = Object.FindFirstObjectByType<
                    PlayerMotor>(FindObjectsInactive.Include);
                player = motor != null && motor.gameObject.scene == scene
                    ? motor.gameObject
                    : null;
            }
            if (player != null)
            {
                player.transform.SetParent(parent, true);
            }
        }

        private static void ReparentNamed(
            Scene scene,
            Transform parent,
            string[] objectNames)
        {
            for (int i = 0; i < objectNames.Length; i++)
            {
                GameObject value = RequireSceneObject(
                    scene,
                    objectNames[i]);
                value.transform.SetParent(parent, true);
            }
        }

        private static void SetWorldXZ(
            Scene scene,
            string objectName,
            float x,
            float z)
        {
            Transform target = RequireSceneObject(scene, objectName)
                .transform;
            Vector3 position = target.position;
            position.x = x;
            position.z = z;
            target.position = position;
        }

        private static void MoveWithCompanion(
            Scene scene,
            string objectName,
            string companionName,
            Vector3 targetPosition)
        {
            Transform target = RequireSceneObject(scene, objectName)
                .transform;
            Transform companion = RequireSceneObject(scene, companionName)
                .transform;
            Vector3 destination = new Vector3(
                targetPosition.x,
                target.position.y,
                targetPosition.z);
            Vector3 delta = destination - target.position;
            target.position = destination;
            companion.position += delta;
        }

        private static Transform EnsureRoot(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name)
                {
                    return roots[i].transform;
                }
            }

            GameObject root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            ResetLocalTransform(root.transform);
            return root.transform;
        }

        private static Transform EnsureChild(
            Transform parent,
            string name)
        {
            Transform child = FindDirectChild(parent, name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }
            ResetLocalTransform(child);
            return child;
        }

        private static Transform EnsureSceneGroup(
            Scene scene,
            Transform parent,
            string name,
            string legacyName = null)
        {
            GameObject value = FindSceneObject(scene, name);
            if (value == null && !string.IsNullOrWhiteSpace(legacyName))
            {
                value = FindSceneObject(scene, legacyName);
            }
            if (value == null)
            {
                value = new GameObject(name);
                SceneManager.MoveGameObjectToScene(value, scene);
            }

            value.name = name;
            value.transform.SetParent(parent, false);
            ResetLocalTransform(value.transform);
            return value.transform;
        }

        private static T RequireAsset<T>(string path)
            where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new MissingReferenceException(
                    "CheatRoom is missing asset '" + path + "'.");
            }
            return asset;
        }

        private static GameObject RequireSceneObject(
            Scene scene,
            string name)
        {
            GameObject value = FindSceneObject(scene, name);
            if (value == null)
            {
                throw new MissingReferenceException(
                    "CheatRoom is missing scene object '" + name + "'.");
            }
            return value;
        }

        private static GameObject FindSceneObject(
            Scene scene,
            string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] values = roots[i]
                    .GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < values.Length; j++)
                {
                    if (values[j].name == name)
                    {
                        return values[j].gameObject;
                    }
                }
            }
            return null;
        }

        private static Transform FindDirectChild(
            Transform parent,
            string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name)
                {
                    return child;
                }
            }
            return null;
        }

        private static void SetRootOrder(params Transform[] roots)
        {
            for (int i = 0; i < roots.Length; i++)
            {
                roots[i].SetSiblingIndex(i);
            }
        }

        private static void ResetLocalTransform(Transform transform)
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }
    }
}
