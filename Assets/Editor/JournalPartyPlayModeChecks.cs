using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    internal static class JournalPartyPlayModeChecks
    {
        public static IEnumerator Verify()
        {
            yield return WorldMapPlayModeChecks.Wait(() => GameSaveSession.IsGameplayReady && LocalizationSettings.InitializationOperation.IsDone, "CheatRoom not ready.");
            var menu = Object.FindFirstObjectByType<GameMenuController>(); var view = menu.View;
            var party = Object.FindFirstObjectByType<PartyRosterComponent>(); var inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var originalCatalog = party.CharacterCatalog; var originalItems = party.ItemCatalog;
            var fields = new SerializedObject(party);
            var balance = (CombatBalanceProfile)fields.FindProperty("balanceProfile").objectReferenceValue;
            var startingField = fields.FindProperty("startingParty");
            var starting = Enumerable.Range(0, startingField.arraySize).Select(i => startingField.GetArrayElementAtIndex(i).stringValue).ToArray();
            var baseline = new GameSaveData(); party.CaptureSave(baseline); inventory.CaptureSave(baseline);
            progress.CaptureSave(baseline);
            var locale = LocalizationSettings.SelectedLocale; var settings = GameSettingsStore.Load();
            var devices = InputSystem.devices.Where(d => d.enabled).ToArray();
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode; var background = InputSystem.settings.backgroundBehavior;
            bool runInBackground = Application.runInBackground;
            var clones = new List<CharacterDefinition>(); CharacterCatalog fixture = null;
            Mouse mouse = null; Keyboard keyboard = null; Gamepad pad = null;
            try
            {
                Application.runInBackground = true;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach (var d in devices) InputSystem.DisableDevice(d);
                mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>(); pad = InputSystem.AddDevice<Gamepad>();
                var animated = settings.Clone(); animated.reduceMotion = false; GameSettingsStore.Save(animated);
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.Single(l => l.Identifier.Code == "it");
                party.RestoreSave(new GameSaveData()); inventory.RestoreSave(new GameSaveData());
                menu.OpenGameMenu(); yield return Settle(menu, view);
                menu.ShowPartyPanel(); yield return Settle(menu, view);
                Require(view.partyOverviewPanel.gameObject.activeSelf && !view.partyCharacterPanel.gameObject.activeSelf, "Party did not open its overview.");
                Require(Tiles(view).Length == 8 && Tiles(view).Count(t => t.Button.interactable) == party.ActiveCharacterIds.Count, "Initial overview exposes a future character or omits an empty tile.");
                foreach (var size in new[] { new Vector2Int(640,480), new Vector2Int(1920,1080), new Vector2Int(2560,1080) })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("JournalParty_C1_"+size.x+".png", size.x,size.y, () => CheckLayout(view));

                // Fill only missing slots; once authored, the actual eight profiles are exercised.
                foreach (int i in Enumerable.Range(1,Mathf.Max(0,8-originalCatalog.Characters.Count)))
                {
                    var clone = Object.Instantiate(originalCatalog.Find("kaelo")); clone.name = "Party layout fixture " + i;
                    var data = new SerializedObject(clone); data.FindProperty("characterId").stringValue = "party_ui_fixture_"+i; data.ApplyModifiedPropertiesWithoutUndo();
                    clone.DisplayName.Configure(null,"Fixture "+i,"Segnaposto "+i,null); clones.Add(clone);
                }
                fixture = ScriptableObject.CreateInstance<CharacterCatalog>(); fixture.Configure(originalCatalog.Characters.Concat(clones).ToArray());
                progress.UnlockFlag("GF01_PACT_ACTIVE");
                party.Configure(fixture, originalItems, balance, starting);
                foreach (var character in fixture.Characters) party.Recruit(character.CharacterId, 3, true);
                Require(party.SetActiveParty(new[] { "kaelo","jonah","arua","silar" }), "Cannot prepare four active members.");
                inventory.AddItem("white_fragment",1); party.SetCurrentHealth("kaelo",40); party.SetCurrentHealth("jonah",0);
                party.ReplacePersistentStatuses("kaelo",new[] { new PartyStatusSaveData { statusId="bleeding",remainingRounds=3 }, new PartyStatusSaveData { statusId="fracture",remainingRounds=3 } });
                Require(Tiles(view).Length == 8 && Tiles(view).All(t=>t.Button.interactable), "Full fixture does not have eight selectable members.");
                Require(Tile(view,party,"kaelo").ConditionText.text.Contains("Sanguinamento") && Tile(view,party,"jonah").ConditionText.text.Contains("KO"), "Overview loses persistent status or KO.");
                foreach (string language in new[] { "it","en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.Single(l=>l.Identifier.Code==language);
                    yield return WorldMapPlayModeChecks.Delay(.15f);
                    foreach (var size in new[] { new Vector2Int(640,480),new Vector2Int(1920,1080),new Vector2Int(2560,1080) })
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("JournalParty_Full_"+language+"_"+size.x+".png",size.x,size.y,()=>CheckLayout(view));
                }
                EventSystem.current.SetSelectedGameObject(Tile(view,party,"kaelo").gameObject);
                yield return WorldMapPlayModeChecks.Pad(pad,GamepadButton.DpadRight);
                for(int i=0;i<3;i++)yield return WorldMapPlayModeChecks.Pad(pad,GamepadButton.DpadDown);
                Require(EventSystem.current.currentSelectedGameObject==Tile(view,party,"tiria").gameObject,"Controller cannot traverse the reserve column.");
                yield return WorldMapPlayModeChecks.Pad(pad,GamepadButton.South);yield return Settle(menu,view);
                Require(view.partyCharacterPanel.gameObject.activeSelf&&view.partyNameText.text==party.FindDefinition("tiria").DisplayName.Resolve(),"Controller Submit did not open reserve details.");
                yield return WorldMapPlayModeChecks.Pad(pad,GamepadButton.East);yield return Settle(menu,view);
                Require(EventSystem.current.currentSelectedGameObject==Tile(view,party,"tiria").gameObject,"Controller Back did not restore the reserve tile.");
                EventSystem.current.SetSelectedGameObject(Tile(view,party,"kaelo").gameObject);
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Enter); yield return Settle(menu,view);
                Require(view.partyCharacterPanel.gameObject.activeSelf && !view.partyOverviewPanel.gameObject.activeSelf && view.partyNameText.text=="Kaelo", "Keyboard Submit did not open the character page.");
                Require(!view.partyCompositionButton.interactable, "Moving a member can overflow the four reserve slots.");
                foreach (string language in new[] { "it","en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.Single(l=>l.Identifier.Code==language);
                    yield return WorldMapPlayModeChecks.Delay(.15f);
                    foreach (var size in new[] { new Vector2Int(640,480),new Vector2Int(1920,1080),new Vector2Int(2560,1080) })
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("JournalParty_Details_"+language+"_"+size.x+".png",size.x,size.y,()=>CheckLayout(view));
                }
                yield return VerifyCharacterVariants(menu,view,party,mouse,keyboard);
                var scroll = view.partyDetailsScrollRect; scroll.verticalNormalizedPosition = 0;
                yield return WorldMapPlayModeChecks.Delay(.15f);
                yield return ChapterOnePanoramaPlayModeChecks.Capture("PartyPointZero_DetailsBottom_1920.png",1920,1080);
                AssertCharacterLayout(view);
                EventSystem.current.SetSelectedGameObject(view.partyTalismanDropdown.gameObject);
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Enter);
                var toggle = view.partyTalismanDropdown.GetComponentsInChildren<Toggle>().Single(t=>t.name.StartsWith("Item 1:"));
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)toggle.transform);
                yield return WorldMapPlayModeChecks.Delay(.25f);
                Require(party.FindMember("kaelo").equippedTalismanId=="white_fragment", "Native Talisman selection did not equip the item.");
                AssertCharacterLayout(view);
                var technique = view.partyTechniquesContent.GetComponentsInChildren<GameMenuPartyTechniqueItem>().First(t=>t.IsUnlocked);
                scroll.GetComponent<SettingsScrollView>().EnsureVisible(technique.Button);
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)technique.transform);
                Require(view.partyTechniqueDetailsPanel.activeSelf && !string.IsNullOrWhiteSpace(view.partyTechniqueDetailsDescriptionText.text), "Technique details lost their description.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("JournalParty_Technique_1920.png",1920,1080,
                    () => UiTextReadabilityAssertions.AssertVisibleTextFits(view.partyTechniqueDetailsPanel.transform,"Party technique"));
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Escape);
                Require(!view.partyTechniqueDetailsPanel.activeSelf && view.partyCharacterPanel.gameObject.activeSelf, "Technique Back left the character page.");
                float beforeWheel=scroll.verticalNormalizedPosition;
                Vector2 pointer=RectTransformUtility.WorldToScreenPoint(null,technique.transform.position);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=pointer,scroll=new Vector2(0,beforeWheel<.9f?120:-120)});
                yield return WorldMapPlayModeChecks.Delay(.15f);
                Require(Mathf.Abs(scroll.verticalNormalizedPosition-beforeWheel)>.01f,"Technique row intercepts the details scroll wheel.");
                var lastTechnique=view.partyTechniquesContent.GetComponentsInChildren<GameMenuPartyTechniqueItem>().Last();
                EventSystem.current.SetSelectedGameObject(lastTechnique.gameObject);
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.DownArrow);
                yield return WorldMapPlayModeChecks.Delay(.1f);
                Require(EventSystem.current.currentSelectedGameObject==view.partyTalismanDropdown.gameObject,
                    "Keyboard navigation cannot move from the final technique to the Talisman.");
                AssertScreenInside((RectTransform)view.partyTalismanDropdown.transform,scroll.viewport,"Focused Talisman");
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Escape); yield return Settle(menu,view);
                Require(menu.IsOpen && EventSystem.current.currentSelectedGameObject==Tile(view,party,"kaelo").gameObject, "Back did not restore the same tile.");
                var snapshot = new GameSaveData(); party.CaptureSave(snapshot); inventory.CaptureSave(snapshot);
                yield return ClickMember(view,party,mouse,"tiria"); yield return Settle(menu,view);
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.partyCompositionButton.transform); yield return Settle(menu,view);
                Require(view.partyOverviewPanel.gameObject.activeSelf && view.partyReserveSlotsContent.GetComponentsInChildren<GameMenuPartySlotItem>().All(t=>!t.Button.interactable), "Replacement mode does not restrict targets to the active column.");
                Require(party.ActiveCharacterIds.SequenceEqual(snapshot.party.activeCharacterIds), "Opening replacement changed the formation.");
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Escape); yield return Settle(menu,view);
                Require(view.partyCharacterPanel.gameObject.activeSelf && party.ActiveCharacterIds.SequenceEqual(snapshot.party.activeCharacterIds), "Cancel replacement changed the formation.");
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.partyCompositionButton.transform); yield return Settle(menu,view);
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.partySlotsContent.GetComponentsInChildren<GameMenuPartySlotItem>()[1].transform); yield return Settle(menu,view);
                Require(party.ActiveCharacterIds[1]=="tiria" && party.FindMember("jonah").activeSlotIndex<0 && party.FindMember("jonah").currentHealth==0, "Swap loses the displaced member or heals a KO.");
                Require(party.FindMember("kaelo").currentHealth==40 && party.FindMember("kaelo").equippedTalismanId=="white_fragment", "Changing formation alters unrelated HP/equipment.");
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.partyMoveButton.transform); yield return Settle(menu,view);
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.partySlotsContent.GetComponentsInChildren<GameMenuPartySlotItem>()[3].transform); yield return Settle(menu,view);
                Require(party.ActiveCharacterIds[3]=="tiria", "Active position change did not swap slots.");
                var changed = new GameSaveData(); party.CaptureSave(changed); inventory.CaptureSave(changed);
                party.RestoreSave(GameSaveManager.Clone(snapshot)); party.RestoreSave(GameSaveManager.Clone(changed));
                Require(party.ActiveCharacterIds.SequenceEqual(changed.party.activeCharacterIds) && party.Members.Count==8 && party.FindMember("jonah").currentHealth==0, "Eight-member save component roundtrip changes formation or KO.");
                party.SetMemberAvailability(clones.Count > 0 ? clones.Last().CharacterId : "meris",false);
                yield return WorldMapPlayModeChecks.Delay(.1f);
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.partyCompositionButton.transform);
                Require(party.FindMember("tiria").activeSlotIndex<0 && party.ActiveCharacterIds.Count==3, "Move to reserve failed with free capacity.");
                yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.partyCompositionButton.transform);
                Require(party.FindMember("tiria").activeSlotIndex>=0 && party.ActiveCharacterIds.Count==4, "Add to an empty active slot failed.");
                foreach (var member in party.Members.Where(m=>m.characterId!="kaelo").ToArray()) party.SetMemberAvailability(member.characterId,false);
                Require(view.partyOverviewPanel.gameObject.activeSelf && !view.partyCharacterPanel.gameObject.activeSelf,
                    "An unavailable character retains an open details page.");
                party.SetActiveParty(new[] { "kaelo" });
                menu.ShowPartyPanel(); yield return Settle(menu,view);
                yield return ClickMember(view,party,mouse,"kaelo"); yield return Settle(menu,view);
                Require(!view.partyCompositionButton.interactable, "UI permits removing the final active member.");
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Escape); yield return WorldMapPlayModeChecks.Key(keyboard,Key.Escape); yield return Settle(menu,view);
                Require(menu.IsOpen && view.partyOverviewPanel.gameObject.activeSelf, "Repeated Back escaped the in-flight page transition.");
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Escape);
                yield return WorldMapPlayModeChecks.Wait(()=>!GameMenuController.IsAnyOpen,"Journal did not close.");
                Require(!GameplayTimeCoordinator.IsPaused,"Party leaked pause ownership.");
                var reduced = settings.Clone(); reduced.reduceMotion = true; GameSettingsStore.Save(reduced);
                menu.OpenGameMenu(); menu.ShowPartyPanel(); yield return Settle(menu,view);
                yield return ClickMember(view,party,mouse,"kaelo");
                Require(!menu.IsTransitioning && view.partyCharacterPanel.gameObject.activeSelf && !view.partyOverviewPanel.gameObject.activeSelf,
                    "Reduce Motion retains a party fade or overlapping subpages.");
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Escape); yield return Settle(menu,view);
                Require(view.partyOverviewPanel.gameObject.activeSelf,"Reduce Motion Back lost the overview.");
                menu.CloseGameMenu(); yield return Settle(menu,view);
                GameSettingsStore.Save(animated);
                menu.OpenGameMenu(); yield return Settle(menu,view); menu.ShowPartyPanel(); yield return Settle(menu,view);
                EventSystem.current.SetSelectedGameObject(Tile(view,party,"kaelo").gameObject);
                yield return WorldMapPlayModeChecks.Key(keyboard,Key.Enter);
                menu.enabled=false;
                Require(!GameMenuController.IsAnyOpen && !GameplayTimeCoordinator.IsPaused && !view.rootGroup.gameObject.activeSelf,
                    "Disabling the journal during a party fade leaks UI or pause ownership.");
                menu.enabled=true; menu.OpenGameMenu(); yield return Settle(menu,view); menu.ShowPartyPanel(); yield return Settle(menu,view);
                Require(view.partyOverviewPanel.gameObject.activeSelf && !view.partyCharacterPanel.gameObject.activeSelf,"Reopen retains a stale party subpage.");
                menu.CloseGameMenu(); yield return Settle(menu,view);
                Debug.Log("JOURNAL PARTY PASS: all authored character pages, maximum-level metadata, 15-percent larger text in IT/EN at three viewports, layout containment and separation including technique/Talisman/footer sections, wheel and keyboard focus; C1 privacy, eight available members in fixture only, sequential fades, native pointer/keyboard/gamepad, formation guards, HP/status/equipment/KO preservation, save component roundtrip, Reduce Motion and disable/reopen cleanup.");
            }
            finally
            {
                if (GameMenuController.IsAnyOpen) { menu.enabled=false; menu.enabled=true; }
                party.Configure(originalCatalog,originalItems,balance,starting); party.RestoreSave(baseline); inventory.RestoreSave(baseline);
                progress.RestoreSave(baseline);
                LocalizationSettings.SelectedLocale=locale; GameSettingsStore.Save(settings);
                if (fixture!=null) Object.Destroy(fixture); foreach(var clone in clones) Object.Destroy(clone);
                if(mouse!=null)InputSystem.RemoveDevice(mouse);if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(pad!=null)InputSystem.RemoveDevice(pad);
                foreach(var d in devices)if(d.added)InputSystem.EnableDevice(d);
                InputSystem.settings.editorInputBehaviorInPlayMode=routing;InputSystem.settings.backgroundBehavior=background;Application.runInBackground=runInBackground;
            }
        }

        private static GameMenuPartySlotItem[] Tiles(GameMenuView view) => view.partySlotsContent.GetComponentsInChildren<GameMenuPartySlotItem>().Concat(view.partyReserveSlotsContent.GetComponentsInChildren<GameMenuPartySlotItem>()).ToArray();
        private static IEnumerator VerifyCharacterVariants(GameMenuController menu,GameMenuView view,PartyRosterComponent party,Mouse mouse,Keyboard keyboard)
        {
            var original=new GameSaveData();party.CaptureSave(original);
            var maximum=GameSaveManager.Clone(original);
            foreach(var member in maximum.party.members)member.level=party.MaximumLevel;
            party.RestoreSave(maximum);
            try
            {
                foreach(string language in new[]{"it","en"})
                {
                    LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.Locales.Single(l=>l.Identifier.Code==language);
                    foreach(string id in party.CharacterCatalog.Characters.Where(character => !character.CharacterId.StartsWith("party_ui_fixture_")).Select(character => character.CharacterId))
                    {
                        yield return WorldMapPlayModeChecks.Key(keyboard,Key.Escape);yield return Settle(menu,view);
                        yield return ClickMember(view,party,mouse,id);yield return Settle(menu,view);
                        var fonts=view.partyCharacterPanel.GetComponentsInChildren<Text>(true)
                            .ToDictionary(t=>t,t=>(size:t.fontSize,min:t.resizeTextMinSize,max:t.resizeTextMaxSize));
                        try
                        {
                            foreach(var pair in fonts)
                            { pair.Key.fontSize=Mathf.RoundToInt(pair.Value.size*1.15f);pair.Key.resizeTextMinSize=Mathf.RoundToInt(pair.Value.min*1.15f);pair.Key.resizeTextMaxSize=Mathf.RoundToInt(pair.Value.max*1.15f); }
                            foreach(var size in new[]{new Vector2Int(640,480),new Vector2Int(1920,1080),new Vector2Int(2560,1080)})
                                yield return CaptureCharacter(view,"PartyPointZero_"+id+"_"+language+"_Large_"+size.x+".png",size,0);
                        }
                        finally
                        {
                            foreach(var pair in fonts)if(pair.Key!=null)
                            { pair.Key.fontSize=pair.Value.size;pair.Key.resizeTextMinSize=pair.Value.min;pair.Key.resizeTextMaxSize=pair.Value.max; }
                        }
                    }
                }
            }
            finally { party.RestoreSave(original); }
            yield return WorldMapPlayModeChecks.Key(keyboard,Key.Escape);yield return Settle(menu,view);
            yield return ClickMember(view,party,mouse,"kaelo");yield return Settle(menu,view);
            LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.Locales.Single(l=>l.Identifier.Code=="it");
            foreach(float position in new[]{1f,.5f,0f})
                yield return CaptureCharacter(view,"PartyPointZero_Kaelo_it_"+(position==1?"Top":position==0?"Bottom":"Stats")+"_1920.png",new Vector2Int(1920,1080),position);
        }
        private static IEnumerator CaptureCharacter(GameMenuView view,string filename,Vector2Int size,float position)
        {
            yield return ChapterOnePanoramaPlayModeChecks.Capture(filename,size.x,size.y,()=>
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)view.partyDetailsRoot.transform);
                LayoutRebuilder.ForceRebuildLayoutImmediate(view.partyDetailsScrollRect.content);
                Canvas.ForceUpdateCanvases();view.partyDetailsScrollRect.StopMovement();view.partyDetailsScrollRect.verticalNormalizedPosition=position;
            },_=>{CheckLayout(view);AssertCharacterLayout(view);});
        }
        private static GameMenuPartySlotItem Tile(GameMenuView view,PartyRosterComponent party,string id) => Tiles(view).Single(t=>t.Button.interactable&&t.NameText.text==party.FindDefinition(id).DisplayName.Resolve());
        private static IEnumerator ClickMember(GameMenuView view,PartyRosterComponent party,Mouse mouse,string id)
        { yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)Tile(view,party,id).transform); }
        private static IEnumerator Settle(GameMenuController menu,GameMenuView view)
        {
            double end=EditorApplication.timeSinceStartup+8;
            while(menu.IsTransitioning)
            {
                Require(!(view.partyOverviewPanel.gameObject.activeSelf&&view.partyCharacterPanel.gameObject.activeSelf),"Party subpages overlap during a transition.");
                Require(EditorApplication.timeSinceStartup<end,"Party transition stalled.");yield return null;
            }
            yield return null;
        }
        private static void CheckLayout(GameMenuView view)
        {
            UiTextReadabilityAssertions.AssertVisibleTextFits(view.partyPanel,"Party presentation");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(view.partyPanel,"Party presentation");
            if(view.partyOverviewPanel.gameObject.activeSelf)
            {
                Require(Tiles(view).Length==8,"Overview lost one of its eight tiles.");
                foreach(var content in new[]{view.partySlotsContent,view.partyReserveSlotsContent})
                {
                    Rect? last=null;
                    foreach(var tile in content.GetComponentsInChildren<GameMenuPartySlotItem>())
                    {
                        var rect=Bounds((RectTransform)tile.transform);
                        float width=Camera.main.targetTexture!=null?Camera.main.targetTexture.width:Screen.width;
                        Require(rect.yMin>=-1&&rect.xMin>=-1&&rect.xMax<=width+1,"Party tile leaves the screen.");
                        Require(rect.yMin>Bounds((RectTransform)view.partyOverviewBackButton.transform).yMax,"Party tile overlaps the fixed footer.");
                        if(last.HasValue)Require(!last.Value.Overlaps(rect),"Party tiles overlap.");last=rect;
                    }
                }
            }
            else Require(view.partyCharacterPanel.gameObject.activeSelf,"No party subpage is active.");
        }
        private static Rect Bounds(RectTransform rect)
        {
            var p=new Vector3[4];rect.GetWorldCorners(p);
            var canvas=rect.GetComponentInParent<Canvas>().rootCanvas;
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            Vector2 min=RectTransformUtility.WorldToScreenPoint(camera,p[0]),max=RectTransformUtility.WorldToScreenPoint(camera,p[2]);
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        private static void AssertCharacterLayout(GameMenuView view)
        {
            foreach(var button in new[]{view.partyDetailsBackButton,view.partyCompositionButton,view.partyMoveButton})
            {
                if(!button.gameObject.activeInHierarchy)continue;
                var label=button.GetComponentInChildren<Text>();
                AssertScreenInside(label.rectTransform,(RectTransform)button.transform,"Party footer label");
                var glyph=button.GetComponent<UICommandGlyph>().Glyph;
                if(glyph.gameObject.activeInHierarchy)
                    Require(Bounds(label.rectTransform).xMax+1<=Bounds((RectTransform)glyph.transform).xMin,
                        "Party footer label overlaps its command glyph.");
            }
            foreach(var layout in view.partyCharacterPanel.GetComponentsInChildren<LayoutGroup>())
            {
                var parent=(RectTransform)layout.transform;
                var children=parent.Cast<Transform>().OfType<RectTransform>()
                    .Where(t=>t.gameObject.activeSelf&&t.GetComponent<LayoutElement>()?.ignoreLayout!=true).ToArray();
                foreach(var child in children)
                    AssertScreenInside(child,parent,"Party section "+parent.name+"/"+child.name);
                for(int i=0;i<children.Length;i++)
                    for(int j=i+1;j<children.Length;j++)
                    {
                        Rect a=Bounds(children[i]),b=Bounds(children[j]);
                        float width=Mathf.Min(a.xMax,b.xMax)-Mathf.Max(a.xMin,b.xMin);
                        float height=Mathf.Min(a.yMax,b.yMax)-Mathf.Max(a.yMin,b.yMin);
                        Require(width<=1||height<=1,"Party layout overlaps "+parent.name+"/"+children[i].name+" and "+children[j].name);
                    }
            }
        }
        private static void AssertScreenInside(RectTransform child,RectTransform parent,string context)
        {
            Rect inner=Bounds(child),outer=Bounds(parent);
            Require(inner.xMin>=outer.xMin-1&&inner.xMax<=outer.xMax+1&&
                inner.yMin>=outer.yMin-1&&inner.yMax<=outer.yMax+1,context+" escapes its parent in screen pixels.");
        }
        private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    }
}
