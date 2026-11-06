using System;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CombatArenaPresentationBuilder
    {
        public const string StageName = "Combat Stage - world fighters (editable)";
        public const string MarkerPath = "Assets/Materials/Characters/CombatSelection.mat";
        public const string UiSpriteMaterialPath = "Assets/Materials/Characters/CombatUiSprite.mat";

        public static void TransitionsFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                InstallTransitions(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Combat/Install Battle and Dialogue Transitions")]
        public static void InstallTransitions()
        {
            var root = PrefabUtility.LoadPrefabContents(CombatCommandHubBuilder.PrefabPath);
            try
            {
                var player = root.GetComponent<CombatView>().presentationPlayer;
                var data = new SerializedObject(player);
                if (data.FindProperty("openingMask").objectReferenceValue == null)
                {
                    var curtain = (CanvasGroup)data.FindProperty("openingCurtain").objectReferenceValue;
                    var image = curtain.GetComponent<Image>();
                    if (image != null) Object.DestroyImmediate(image);
                    var mask = curtain.gameObject.AddComponent<CombatTransitionMask>();
                    mask.color = Color.black; mask.raycastTarget = true;
                    data.FindProperty("openingMask").objectReferenceValue = mask;
                    data.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            const string dialoguePath = "Assets/Prefabs/UI/DialogueSystem.prefab";
            root = PrefabUtility.LoadPrefabContents(dialoguePath);
            try
            {
                var view = root.GetComponentInChildren<DiviniumShardana.Dialogue.DialogueView>(true);
                if (view.TransitionCurtain != null) return;
                var go = new GameObject("Battle dialogue black transition - editable", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(view.Canvas.transform, false); go.transform.SetAsLastSibling();
                var rect = (RectTransform)go.transform;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var image = go.GetComponent<Image>(); image.color = Color.black; image.raycastTarget = true;
                go.SetActive(false);
                var data = new SerializedObject(view);
                data.FindProperty("transitionCurtain").objectReferenceValue = image;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, dialoguePath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                Build(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Combat/Install Arena World Stage and Clean HUD")]
        public static void Build()
        {
            CleanHud();
            var scene = EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);
            if (scene.GetRootGameObjects().Any(go => go.GetComponent<CombatWorldStage>() != null))
            { Debug.Log("COMBAT WORLD: existing Inspector stage preserved."); return; }
            var controller = Object.FindFirstObjectByType<CombatController>(FindObjectsInactive.Include);
            var camera = Object.FindFirstObjectByType<ZoneCameraController>();
            var player = Object.FindFirstObjectByType<PlayerMotor>();
            var warrior = Object.FindFirstObjectByType<WorldEncounterActor>();
            if (controller == null || camera == null || player == null || warrior == null)
                throw new MissingReferenceException("Arena combat, actors or camera are missing.");
            var markerMaterial = AssetDatabase.LoadAssetAtPath<Material>(MarkerPath);
            if (markerMaterial == null)
            {
                markerMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Combat selection bronze" };
                markerMaterial.SetColor("_BaseColor", new Color32(199, 161, 91, 255));
                AssetDatabase.CreateAsset(markerMaterial, MarkerPath);
            }
            var root = new GameObject(StageName);
            var stage = root.AddComponent<CombatWorldStage>();
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(CharacterPlaceholderBuilder.MannequinProfile);
            var shot = new GameObject("Battle camera shot - angle and minimum distance").transform;
            shot.SetParent(root.transform, false);
            PositionCamera(shot);
            var party = Enumerable.Range(0, 4).Select(i => Fighter(root.transform, "Ally " + (i + 1), i, -1, profile, markerMaterial)).ToArray();
            var enemies = Enumerable.Range(0, 4).Select(i => Fighter(root.transform, "Enemy " + (i + 1), i, 1, profile, markerMaterial)).ToArray();
            var data = new SerializedObject(stage);
            data.FindProperty("sceneCamera").objectReferenceValue = camera.GetComponent<Camera>();
            data.FindProperty("explorationCamera").objectReferenceValue = camera;
            data.FindProperty("cameraShot").objectReferenceValue = shot;
            data.FindProperty("fallbackProfile").objectReferenceValue = profile;
            References(data.FindProperty("partySlots"), party);
            References(data.FindProperty("enemySlots"), enemies);
            References(data.FindProperty("explorationVisuals"), player.GetComponentsInChildren<Renderer>(true)
                .Concat(warrior.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray());
            data.ApplyModifiedPropertiesWithoutUndo();
            data = new SerializedObject(controller);
            data.FindProperty("worldStage").objectReferenceValue = stage;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the Arena world stage.");
            AssetDatabase.SaveAssets();
            Debug.Log("COMBAT WORLD INSTALLED: native eight-slot stage, world lighting/contact shadows, camera framing and original actor visibility; no existing art or physics rebuilt.");
        }

        private static CombatStageActorView Fighter(Transform parent, string name, int index, int side,
            PlayerSpriteAnimationProfile profile, Material markerMaterial)
        {
            var slot = new GameObject(name + " - battle position"); slot.transform.SetParent(parent, false);
            PositionFighter(slot.transform, index, side);
            var visual = JonahSpriteBuilder.CreateVisual("Existing sprite profile - replaceable battle art", profile, slot.transform, Vector3.left * side, true);
            visual.transform.SetParent(slot.transform, false);
            var actor = slot.AddComponent<CombatStageActorView>();
            actor.worldPresenter = visual.GetComponent<PlayerSpritePresenter>();
            actor.worldVisual = actor.worldPresenter.Renderer.transform;
            var marker = GameObject.CreatePrimitive(PrimitiveType.Quad);
            marker.name = "Selected fighter footprint"; marker.transform.SetParent(slot.transform, false);
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.localPosition = new Vector3(0, .025f, -.2f);
            marker.transform.localRotation = Quaternion.Euler(90, 0, 0);
            marker.transform.localScale = new Vector3(.7f, .06f, 1);
            actor.worldSelection = marker.GetComponent<MeshRenderer>();
            actor.worldSelection.sharedMaterial = markerMaterial;
            actor.worldSelection.shadowCastingMode = ShadowCastingMode.Off;
            actor.worldSelection.receiveShadows = false;
            actor.worldSelection.enabled = false;
            slot.SetActive(false);
            return actor;
        }

        public static void TuneHudFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                CleanHud(true);
                var scene = EditorSceneManager.OpenScene(ChapterOneArenaArtBuilder.ScenePath);
                var stage = Object.FindFirstObjectByType<CombatWorldStage>();
                var data = new SerializedObject(stage);
                data.FindProperty("fieldOfView").floatValue = 50;
                PositionCamera((Transform)data.FindProperty("cameraShot").objectReferenceValue);
                for (int i = 0; i < 4; i++)
                { PositionFighter(stage.PartySlots[i].transform, i, -1); PositionFighter(stage.EnemySlots[i].transform, i, 1); }
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void PositionCamera(Transform shot)
        { shot.position = new Vector3(0, 6, -10); shot.LookAt(new Vector3(0, 1, 2.3f)); }

        private static void PositionFighter(Transform slot, int index, int side)
        { slot.localPosition = new Vector3(side * ((index < 2 ? 1.8f : 3.4f) - (index % 2) * .6f), .02f, index % 2 == 0 ? .5f : 3.4f); }

        public static void SelectionFeedbackFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                InstallSelectionFeedback(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Combat/Install Selection Outlines and Arrow")]
        public static void InstallSelectionFeedback()
        {
            var root = PrefabUtility.LoadPrefabContents(CombatCommandHubBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<CombatView>();
                if (view.selectionFeedback != null && view.selectionFeedback.HasCoreReferences &&
                    view.partyStageSlots.Concat(view.enemyStageSlots).All(s => s.spriteImage.material.shader.name == "Divinium/UI/Combat Sprite"))
                { Debug.Log("COMBAT FEEDBACK: existing Inspector configuration preserved."); return; }
                var material = AssetDatabase.LoadAssetAtPath<Material>(UiSpriteMaterialPath);
                if (material == null)
                {
                    material = new Material(Shader.Find("Divinium/UI/Combat Sprite")) { name = "Combat sprite UI contours" };
                    AssetDatabase.CreateAsset(material, UiSpriteMaterialPath);
                }
                foreach (var slot in view.partyStageSlots.Concat(view.enemyStageSlots))
                {
                    var outline = slot.spriteImage.GetComponent<Outline>();
                    if (outline != null) Object.DestroyImmediate(outline);
                    slot.spriteImage.material = material;
                    slot.selectionMarker.gameObject.SetActive(false);
                }
                if (view.selectionFeedback != null)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
                    return;
                }
                var node = new GameObject("Current action arrow - editable", typeof(RectTransform), typeof(CanvasRenderer), typeof(CombatTargetArrow));
                node.layer = view.battlefieldBounds.gameObject.layer;
                var rect = node.GetComponent<RectTransform>(); rect.SetParent(view.battlefieldBounds, false);
                Place(rect, Vector2.zero, Vector2.one);
                var arrow = node.GetComponent<CombatTargetArrow>(); arrow.raycastTarget = false; arrow.Hide();
                view.selectionFeedback = root.AddComponent<CombatSelectionFeedback>();
                view.selectionFeedback.Configure(view, arrow);
                PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
                Debug.Log("COMBAT FEEDBACK INSTALLED: native silhouette outlines and current-action arrow; no sprite/model or gameplay changes.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static void CompactHudFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                InstallCompactHud(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Combat/Upgrade Compact HUD Layout")]
        public static void InstallCompactHud()
        {
            var root = PrefabUtility.LoadPrefabContents(CombatCommandHubBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<CombatView>();
                if (view.commandPanel.GetComponent<VerticalLayoutGroup>() != null &&
                    view.combatantCardTemplate.GetComponent<VerticalLayoutGroup>() != null)
                { Debug.Log("COMPACT HUD: existing Inspector layout preserved."); return; }
                var panel = view.commandPanel.gameObject.AddComponent<VerticalLayoutGroup>();
                panel.padding = new RectOffset(12, 12, 6, 6); panel.spacing = 6;
                panel.childControlWidth = panel.childControlHeight = true;
                panel.childForceExpandWidth = true; panel.childForceExpandHeight = false;
                var selection = view.selectionRoot.GetComponent<VerticalLayoutGroup>();
                selection.padding = new RectOffset();
                var selectionLayout = view.selectionRoot.GetComponent<LayoutElement>() ?? view.selectionRoot.AddComponent<LayoutElement>();
                selectionLayout.minHeight = 0; selectionLayout.preferredHeight = -1; selectionLayout.flexibleHeight = 1;
                var footer = view.backButton.transform.parent;
                var footerLayout = footer.GetComponent<LayoutElement>() ?? footer.gameObject.AddComponent<LayoutElement>();
                footerLayout.minHeight = footerLayout.preferredHeight = 36; footerLayout.flexibleHeight = 0;
                var card = view.combatantCardTemplate;
                foreach (Transform child in card.transform)
                {
                    var layout = child.GetComponent<LayoutElement>() ?? child.gameObject.AddComponent<LayoutElement>();
                    layout.ignoreLayout = true;
                }
                var cardLayout = card.gameObject.AddComponent<VerticalLayoutGroup>();
                cardLayout.padding = new RectOffset(8, 8, 4, 4); cardLayout.spacing = 2;
                cardLayout.childControlWidth = cardLayout.childControlHeight = true;
                cardLayout.childForceExpandWidth = true; cardLayout.childForceExpandHeight = false;
                var fields = new SerializedObject(card);
                var header = CardRow(card.transform, "Name and level");
                var vitals = CardRow(card.transform, "Health and Energy values");
                var tracks = CardRow(card.transform, "Health and Energy bars");
                foreach (string field in new[] { "nameText", "levelText", "healthText", "energyText" })
                {
                    var text = (Text)fields.FindProperty(field).objectReferenceValue;
                    text.transform.SetParent(field == "nameText" || field == "levelText" ? header : vitals, false);
                    text.horizontalOverflow = HorizontalWrapMode.Overflow;
                    var layout = text.GetComponent<LayoutElement>();
                    layout.ignoreLayout = false; layout.minWidth = 0;
                    layout.preferredWidth = field == "levelText" ? 48 : 0;
                    layout.flexibleWidth = field == "levelText" ? 0 : 1;
                }
                foreach (string field in new[] { "healthSlider", "energySlider" })
                {
                    var bar = (Slider)fields.FindProperty(field).objectReferenceValue;
                    bar.transform.SetParent(tracks, false);
                    var layout = bar.GetComponent<LayoutElement>();
                    layout.ignoreLayout = false; layout.minHeight = layout.preferredHeight = 8;
                    layout.minWidth = layout.preferredWidth = 0; layout.flexibleWidth = 1;
                }
                var status = (Text)fields.FindProperty("statusText").objectReferenceValue;
                status.transform.SetAsLastSibling(); status.horizontalOverflow = HorizontalWrapMode.Overflow;
                status.GetComponent<LayoutElement>().ignoreLayout = false;
                status.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
                Debug.Log("COMPACT HUD INSTALLED: content-sized command hub, collapsible footer and native card layout rows.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static Transform CardRow(Transform parent, string name)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.layer = parent.gameObject.layer; row.transform.SetParent(parent, false);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8; layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            return row.transform;
        }

        private static void CleanHud(bool force = false)
        {
            var root = PrefabUtility.LoadPrefabContents(CombatCommandHubBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<CombatView>();
                if (view.worldFrame != null && !force) return;
                if (view.worldFrame == null)
                {
                    view.worldFrame = new GameObject("World fighter framing bounds", typeof(RectTransform)).GetComponent<RectTransform>();
                    view.worldFrame.SetParent(view.battlefieldBounds, false);
                    Place(view.worldFrame, new Vector2(.245f, .16f), new Vector2(.755f, .95f));
                }
                view.fieldConditionText.gameObject.SetActive(false);
                view.undoButton.gameObject.SetActive(false);
                view.confirmButton.gameObject.SetActive(false);
                var footer = view.backButton.transform.parent.GetComponent<HorizontalLayoutGroup>();
                if (footer != null) { footer.childForceExpandWidth = false; footer.childAlignment = TextAnchor.MiddleLeft; }
                var back = view.backButton.GetComponent<LayoutElement>();
                back.minWidth = 120; back.preferredWidth = 160; back.flexibleWidth = 0;
                var card = new SerializedObject(view.combatantCardTemplate);
                Text(card, "nameText", .05f, .73f, .75f, 1, 20);
                Text(card, "levelText", .76f, .73f, .96f, 1, 18);
                Text(card, "healthText", .05f, .49f, .51f, .73f, 18);
                Text(card, "energyText", .54f, .49f, .96f, .73f, 18);
                Text(card, "statusText", .05f, .08f, .95f, .37f, 18);
                var status = (Text)card.FindProperty("statusText").objectReferenceValue;
                status.text = string.Empty; status.gameObject.SetActive(false);
                ((Text)card.FindProperty("intentText").objectReferenceValue).gameObject.SetActive(false);
                var accent = (Image)card.FindProperty("sideAccent").objectReferenceValue;
                Place(accent.rectTransform, Vector2.zero, new Vector2(0, 1));
                accent.rectTransform.offsetMin = new Vector2(0, 4); accent.rectTransform.offsetMax = new Vector2(3, -4);
                Bar((Slider)card.FindProperty("healthSlider").objectReferenceValue, .05f, .40f, .49f, .48f, new Color32(101, 164, 128, 255));
                Bar((Slider)card.FindProperty("energySlider").objectReferenceValue, .54f, .40f, .96f, .48f, new Color32(100, 163, 212, 255));
                foreach (var visual in root.GetComponentsInChildren<MenuSelectionVisual>(true))
                {
                    if (visual.Accent == null) continue;
                    Place(visual.Accent.rectTransform, Vector2.zero, new Vector2(1, 0));
                    visual.Accent.rectTransform.offsetMin = new Vector2(8, 3);
                    visual.Accent.rectTransform.offsetMax = new Vector2(-8, 5);
                    visual.Accent.raycastTarget = false;
                }
                PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void Text(SerializedObject data, string field, float x0, float y0, float x1, float y1, int size)
        {
            var text = (Text)data.FindProperty(field).objectReferenceValue;
            Place(text.rectTransform, new Vector2(x0, y0), new Vector2(x1, y1));
            text.fontSize = size; text.alignment = TextAnchor.MiddleLeft;
        }

        private static void Bar(Slider slider, float x0, float low, float x1, float high, Color fill)
        {
            Place((RectTransform)slider.transform, new Vector2(x0, low), new Vector2(x1, high));
            slider.transition = Selectable.Transition.None; slider.interactable = false;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            if (slider.handleRect != null) slider.handleRect.gameObject.SetActive(false);
            var track = slider.GetComponentsInChildren<Image>(true).First(image => image.transform != slider.fillRect);
            Place(track.rectTransform, Vector2.zero, Vector2.one);
            track.color = new Color(.025f, .04f, .065f, 1); track.raycastTarget = false;
            var area = (RectTransform)slider.fillRect.parent;
            if (area == slider.transform)
            {
                area = new GameObject("Inset fill area", typeof(RectTransform)).GetComponent<RectTransform>();
                area.SetParent(slider.transform, false); slider.fillRect.SetParent(area, false);
            }
            Place(area, Vector2.zero, Vector2.one); area.offsetMin = Vector2.one; area.offsetMax = -Vector2.one;
            Place(slider.fillRect, Vector2.zero, Vector2.one);
            var image = slider.fillRect.GetComponent<Image>();
            image.sprite = null; image.type = Image.Type.Simple; image.color = fill; image.raycastTarget = false;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void References<T>(SerializedProperty field, T[] values) where T : Object
        { field.arraySize = values.Length; for (int i = 0; i < values.Length; i++) field.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; }
    }
}
