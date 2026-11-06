using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Economy;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    internal static class EconomyRevisionPlayModeChecks
    {
        public static IEnumerator Verify()
        {
            yield return ShopPresentationPlayModeChecks.Verify();
            var controller=Object.FindFirstObjectByType<ShopController>(); var view=controller.View;
            var service=controller.Service; var inventory=service.Inventory;
            var party=Object.FindFirstObjectByType<PartyRosterComponent>();
            var progress=Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var travel=Object.FindFirstObjectByType<FastTravelService>();
            var player=MapSystemController.Instance.Player;
            var original=new GameSaveData(); inventory.CaptureSave(original); service.CaptureSave(original); party.CaptureSave(original); progress.CaptureSave(original); travel.CaptureSave(original);
            var position=player.position; var rotation=player.rotation; var locale=LocalizationSettings.SelectedLocale;
            var devices=InputSystem.devices.Where(d=>d.enabled).ToArray();
            var routing=InputSystem.settings.editorInputBehaviorInPlayMode; var background=InputSystem.settings.backgroundBehavior;
            bool inBackground=Application.runInBackground;
            Mouse mouse=null;
            string directory=Path.Combine(Path.GetTempPath(),"divinium-economy23-"+Guid.NewGuid().ToString("N"));
            try
            {
                Application.runInBackground=true;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach(var device in devices) InputSystem.DisableDevice(device);
                mouse=InputSystem.AddDevice<Mouse>();
                LocalizationSettings.SelectedLocale=LocalizationSettings.AvailableLocales.Locales.Single(l=>l.Identifier.Code=="it");
                inventory.RestoreSave(new GameSaveData()); service.RestoreSave(new GameSaveData()); progress.RestoreSave(new GameSaveData());
                foreach(string id in EconomyRevisionBuilder.CityIds)
                {
                    var city=AssetDatabase.LoadAssetAtPath<CityDefinition>(EconomyRevisionBuilder.CityPath(id));
                    var inn=GameObject.Find("Preview "+id+" Inn Terminal").GetComponent<InnInteractable>();
                    var terminal=GameObject.Find("Preview "+id+" Shop Terminal").GetComponent<ShopInteractable>();
                    Require(inn.City==city&&terminal.City==city&&!inn.RegistersFastTravelVisit,"Preview references are not isolated.");
                    Approach(player,inn.transform);
                    var interaction=player.GetComponent<PlayerInteraction>();
                    Require(interaction.RefreshTarget()==inn,"Player cannot target the preview inn through its collider.");
                    var beforeTravel=new GameSaveData(); travel.CaptureSave(beforeTravel);
                    Require(!travel.RegisterInnVisited(inn)&&!travel.IsInnVisited(id),"Preview inn registered a travel visit.");
                    var afterTravel=new GameSaveData(); travel.CaptureSave(afterTravel);
                    Require(JsonUtility.ToJson(beforeTravel)==JsonUtility.ToJson(afterTravel),"Preview visit changed map save data.");
                    inventory.SetBronze(39);
                    var member=party.FindMember(party.ActiveCharacterIds[0]);
                    party.SetCurrentHealth(member.characterId,1);
                    var failed=inn.Service.TryRest(city);
                    Require(failed.Status==InnRestStatus.InsufficientBronze&&inventory.Bronze==39&&member.currentHealth==1,"Insufficient inn payment changed HP or Bronze.");
                    inventory.SetBronze(100);
                    foreach(string active in party.ActiveCharacterIds)
                    { party.SetCurrentHealth(active,0); party.ReplacePersistentStatuses(active,new[]{new PartyStatusSaveData{statusId="bleeding",remainingRounds=3}}); }
                    Require(interaction.TryInteract()&&inventory.Bronze==60,"Paid inn interaction did not use the preview tariff.");
                    foreach(string active in party.ActiveCharacterIds)
                    {
                        var restored=party.FindMember(active);
                        Require(restored.currentHealth==party.GetMaximumHealth(restored)&&restored.statuses.Count==0,"Inn did not restore active KO/status.");
                    }
                    Require(inn.Service.TryRest(city).Status==InnRestStatus.AlreadyRested&&inventory.Bronze==60,"Full party is charged again.");
                    if(city.Shop.FindEntry("three_villages_preparation") is ShopStockEntry gated)
                        Require(!service.IsUnlocked(gated),"Preview Preparato is available before its test alliance.");
                    progress.UnlockFlag(city.AllianceProgressFlag);
                    inventory.SetBronze(0); party.SetCurrentHealth(member.characterId,1);
                    Require(inn.GetPrompt().Contains("Gratis")&&inn.Service.TryRest(city).WasFree&&inventory.Bronze==0&&member.currentHealth==party.GetMaximumHealth(member),
                        "Preview alliance did not enable free recovery.");
                    inventory.RestoreSave(new GameSaveData()); inventory.SetBronze(5000);
                    Approach(player,terminal.transform);
                    Require(interaction.RefreshTarget()==terminal&&interaction.TryInteract(),"Player cannot target or open the preview shop.");
                    yield return Settle(controller);
                    var bandage=view.stockContent.GetComponentsInChildren<ShopStockButtonView>().Single(row=>row.ItemId=="linen_bandage");
                    view.stockScrollRect.GetComponent<SettingsScrollView>().EnsureVisible(bandage.Button);
                    yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)bandage.transform);
                    yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.purchaseButton.transform); yield return Settle(controller);
                    yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.confirmButton.transform); yield return Settle(controller);
                    Require(inventory.GetQuantity("linen_bandage")==1&&inventory.Bronze==4960,"Preview purchase is not atomic.");
                    yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.sellModeButton.transform);
                    yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.purchaseButton.transform); yield return Settle(controller);
                    yield return WorldMapPlayModeChecks.Click(mouse,(RectTransform)view.confirmButton.transform); yield return Settle(controller);
                    Require(inventory.GetQuantity("linen_bandage")==0&&inventory.Bronze==4980,"Preview sale did not credit the approved price.");
                    controller.ShowBuyMode();
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("Economy23_"+id+"_1920.png",1920,1080);
                    controller.CloseShop(); yield return Settle(controller);
                    var rare=city.Shop.FindEntry("purified_salt"); int quota=rare.PurchaseLimit;
                    Require(service.TryPurchase(city.Shop,rare.Item.ItemId,quota).Success,"Preview rare quota could not be purchased.");
                    Require(service.TryPurchase(city.Shop,rare.Item.ItemId,1).Failure==ShopPurchaseFailure.OutOfStock,"Preview rare quota replenished.");
                    Require(service.TrySell(city.Shop,rare.Item.ItemId,1).Success&&service.GetRemainingStock(city.Shop,rare)==0,"Preview sale replenished the shop.");
                    Require(!progress.HasFlag("world.location."+id+".revealed")&&!travel.IsInnVisited(id),"Prototype revealed campaign geography.");
                }
                var canonical=AssetDatabase.LoadAssetAtPath<CityCatalog>("Assets/GameData/Economy/CityCatalog.asset");
                var preparation=canonical.Find("maimoni").Shop.FindEntry("three_villages_preparation");
                Require(!service.IsUnlocked(preparation),"Preview alliance unlocks Maimoni's story stock.");
                Require(service.TryPurchase(canonical.Find("maimoni").Shop,preparation.Item.ItemId,1).Failure==ShopPurchaseFailure.Locked,
                    "Maimoni sells Preparato before its story alliance.");
                progress.UnlockFlag(GameProgressFlags.MaimoniAllied);
                Require(service.TryPurchase(canonical.Find("maimoni").Shop,preparation.Item.ItemId,2).Success,
                    "Maimoni does not sell its two approved Preparati after alliance.");
                var waking=canonical.Find("donigala").Shop.FindEntry("waking_salts");
                Require(service.TryPurchase(canonical.Find("donigala").Shop,waking.Item.ItemId,2).Success&&
                    service.TryPurchase(canonical.Find("donigala").Shop,waking.Item.ItemId,1).Failure==ShopPurchaseFailure.OutOfStock,
                    "Donigala's two waking salts do not enforce the persistent quota.");
                var saved=new GameSaveData{slotIndex=0,sceneName=GameSaveData.CheatRoomSceneName,saveId=Guid.NewGuid().ToString("N"),
                    createdAtUtcTicks=DateTime.UtcNow.Ticks,savedAtUtcTicks=DateTime.UtcNow.Ticks};
                inventory.CaptureSave(saved); service.CaptureSave(saved); party.CaptureSave(saved); progress.CaptureSave(saved); travel.CaptureSave(saved);
                var storage=new GameSaveStorage(directory);
                Require(storage.Write(saved,out string error),"Economy disk save failed: "+error);
                var loaded=storage.Read(0); Require(loaded.CanLoad,"Economy disk read failed.");
                inventory.RestoreSave(new GameSaveData()); service.RestoreSave(new GameSaveData()); progress.RestoreSave(new GameSaveData());
                inventory.RestoreSave(loaded.Data); service.RestoreSave(loaded.Data); party.RestoreSave(loaded.Data); progress.RestoreSave(loaded.Data); travel.RestoreSave(loaded.Data);
                Require(inventory.Bronze==saved.bronze&&inventory.GetQuantity("three_villages_preparation")==2,"Reload changed wallet or inventory.");
                foreach(string id in EconomyRevisionBuilder.CityIds)
                {
                    var city=AssetDatabase.LoadAssetAtPath<CityDefinition>(EconomyRevisionBuilder.CityPath(id));
                    Require(city.IsAllied(progress)&&service.GetRemainingStock(city.Shop,city.Shop.FindEntry("purified_salt"))==0&&
                        !travel.IsInnVisited(id)&&!progress.HasFlag("world.location."+id+".revealed"),"Reload lost prototype state or granted geography.");
                }
                Require(service.GetRemainingStock(canonical.Find("donigala").Shop,waking)==0&&service.GetRemainingStock(canonical.Find("maimoni").Shop,preparation)==0,
                    "Reload replenished canonical market quotas.");
                Debug.Log("ECONOMY23 PLAY MODE PASS: scrollbar/text separation and native shop matrix, all six prototype interactions, paid/free/KO/status/full-party inns, buy/sell/quotas, canonical stock gates, actual disk save/reload and no preview map discovery or travel visit. Isolated data and virtual inputs only.");
            }
            finally
            {
                controller.enabled=false;
                inventory.RestoreSave(original); service.RestoreSave(original); party.RestoreSave(original); progress.RestoreSave(original); travel.RestoreSave(original);
                Place(player,position); player.rotation=rotation; controller.enabled=true; LocalizationSettings.SelectedLocale=locale;
                if(mouse!=null) InputSystem.RemoveDevice(mouse);
                foreach(var device in devices) if(device.added) InputSystem.EnableDevice(device);
                InputSystem.settings.editorInputBehaviorInPlayMode=routing; InputSystem.settings.backgroundBehavior=background; Application.runInBackground=inBackground;
                if(Directory.Exists(directory)) Directory.Delete(directory,true);
            }
        }
        private static IEnumerator Settle(ShopController controller)=>WorldMapPlayModeChecks.Wait(()=>!controller.IsTransitioning,"Commerce transition stalled.");
        private static void Place(Transform player,Vector3 position)
        { var collider=player.GetComponent<CharacterController>(); bool enabled=collider!=null&&collider.enabled; if(enabled)collider.enabled=false;player.position=position;if(enabled)collider.enabled=true; }
        private static void Approach(Transform player,Transform terminal)
        { Place(player,terminal.position+new Vector3(0,.4f,-1.2f)); player.rotation=Quaternion.identity; Physics.SyncTransforms(); }
        private static void Require(bool condition,string error){if(!condition)throw new InvalidOperationException(error);}
    }
}
