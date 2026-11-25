using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    internal static class VeinsDungeonDialogueBuilder
    {
        internal const string QuestId = "gf01_quiet_waters";
        internal const string Folder = "Assets/Dialogue/Chapter01/Data/";
        internal static Dictionary<string, DialogueAsset> Build()
        {
            var all = new Dictionary<string, DialogueAsset>();
            var kaelo = Load<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Kaelo.asset");
            var jonah = Load<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Jonah.asset");
            var unknown = ChapterOneVeinsContentBuilder.GetOrCreateUnknownProfile();
            var guard = Load<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/ConcordGuard.asset");
            var slime = Get<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/VeinsSlime.asset");
            slime.Configure("veins_slime",false,Text("ven26.slime.name","Limarra")); EditorUtility.SetDirty(slime);
            Conversation C(string key, string file, string id) => new Conversation(key,file,id,kaelo,all);
            C("intro","JonahIntroduction",ChapterOneContentBuilder.JonahIntroductionDialogueId)
                .Say(unknown,"Riesci ad alzarti?").Say(kaelo,"Chi sei?",DialogueEmotion.Surprised)
                .Say(unknown,"Mi chiamo Jonah.").Say(kaelo,"Kaelo.")
                .Choice(jonah,new[]{"Voglio uscire da qui.","Come sei arrivato quaggi\u00f9?","Perch\u00e9 dovrei fidarmi di te?"},
                    new[]{"Allora vogliamo la stessa cosa.","Da una porta di servizio. Adesso \u00e8 chiusa.","Non ti chiedo questo. Ti propongo di uscire insieme."})
                .Say(jonah,"Siamo nelle Vene. I canali sotto Atlantide. C'\u00e8 una via verso l'esterno.")
                .Say(kaelo,"La conosci?").Say(jonah,"Abbastanza da provarci. Se il crollo non ha chiuso tutto.")
                .Say(kaelo,"E se troviamo altre guardie?").Say(jonah,"Le affrontiamo in due.").Say(kaelo,"Allora andiamo.")
                .Finish(new DialogueEventData {eventId="gf01.jonah_joined.flag",type=DialogueEventType.UnlockFlag,key=GameProgressFlags.JonahJoined},
                    new DialogueEventData {eventId="gf01.jonah_joined.party",type=DialogueEventType.RecruitPartyMember,key="jonah",amount=1});
            all["intro"].ConfigureCompletionMessages(new[]{Text("ven26.joined","Jonah si unisce al gruppo.")});
            var intro = all["intro"];
            intro.Configure(intro.ConversationId, DialoguePresentationMode.VisualNovel, kaelo, null,
                intro.StartNodeId, intro.Nodes.ToList());
            intro.ConfigureBlackOpening("line_1");
            C("door","VeinsServiceDoor","gf01_veins_service_door").Say(kaelo,"Sei passato da questa porta?")
                .Say(jonah,"S\u00ec. Si \u00e8 richiusa dietro di me. Da questo lato non si apre.")
                .Say(kaelo,"Quindi dobbiamo trovare un'altra strada.").Say(jonah,"Il canale prosegue. Seguiamolo.").Finish();
            C("follow","VeinsJonahFollow","gf01_veins_jonah_follow").Say(jonah,"Il canale prosegue. Seguiamolo.").Finish();
            C("first_seen","FirstBattitoDiscovery","gf01_first_battito_discovery")
                .Say(kaelo,"La parete continua... ma dietro c'\u00e8 uno spazio vuoto.",DialogueEmotion.Surprised)
                .Say(jonah,"Un vano di servizio?").Say(kaelo,"Credo di s\u00ec. L'accesso comincia sul fianco.")
                .Say(jonah,"Vediamo dove porta.").Finish();
            all["first_seen"].ConfigureCompletionMessages(new[]{Text("ven26.first.objective","Raggiungi il comando nel vano di servizio.")});
            C("first_ready","FirstBattitoRearm","gf01_first_battito_rearm")
                .Say(kaelo,"Una parte dell'impulso va oltre la porta.")
                .Say(jonah,"Torna alla rete. Segnala che qualcuno ha riattivato il passaggio.")
                .Choice(jonah,new[]{"Potevi avvertirmi.","Non avevamo un'altra via.","Qualcuno verr\u00e0 a cercarci?"},
                    new[]{"Hai ragione. Ma lasciare la porta chiusa non ci avrebbe aiutati.","No. Almeno adesso possiamo muoverci.","Potrebbero controllare il passaggio."},
                    new[]{DialogueEmotion.Angry,DialogueEmotion.Neutral,DialogueEmotion.Neutral})
                .Say(kaelo,"Prima di avanzare, controlliamo cosa ci aspetta.").Say(jonah,"D'accordo.").Finish();
            C("bandages","FirstBattitoBandages","gf01_intro_bandages_inspection")
                .Say(kaelo,"Lino. Sono fasce?").Say(jonah,"Due, ancora pulite. Potrebbero servirci.").Finish();
            C("patrol","VeinsPatrolApproach","gf01_veins_patrol_approach")
                .Say(guard,"Fermi. Ordine di rientro, per entrambi.").Say(kaelo,"Non torniamo nelle celle.")
                .Say(jonah,"Temo che non siamo d'accordo con l'ordine.").Finish();
            C("collector","VeinsCollectorView","gf01_veins_collector_view")
                .Say(kaelo,"L'acqua risuona da ogni parte.").Say(jonah,"Qui confluiscono pi\u00f9 canali. La passerella a destra continua.")
                .Say(kaelo,"Teniamo a mente questo posto.").Finish();
            C("colony_defense","VeinsColonyDefense","gf01_veins_colony_defense")
                .Say(slime,"Plip! Plip!").Say(jonah,"Sono in due. Ci stanno sbarrando il bordo della vasca.")
                .Say(kaelo,"Fermiamoci.").Finish(QuestEvent("ven26.colony.known",QuestSaveState.Active));
            C("colony_retreat","VeinsColonyRetreat","gf01_veins_colony_retreat")
                .Say(kaelo,"Non ci vengono dietro.").Say(jonah,"Restano vicino all'acqua. E continuano a voltarsi verso quel canale.")
                .Say(kaelo,"Andiamo a controllare, senza avvicinarci di nuovo alla vasca.").Finish();
            C("blob","VeinsBlobApproach","gf01_veins_blob_approach").Say(kaelo,"Che odore \u00e8?",DialogueEmotion.Disgust)
                .Say(jonah,"C'\u00e8 una crosta piena di larve sulla canaletta. E si muove.",DialogueEmotion.Disgust)
                .Say(kaelo,"Anche l'acqua si ferma l\u00ec.").Say(jonah,"Dobbiamo liberare il passaggio.").Finish();
            C("blob_won","VeinsBlobVictory","gf01_veins_blob_victory").Say(kaelo,"L'acqua passa di nuovo.")
                .Say(jonah,"Anche il rumore \u00e8 cambiato.").Finish();
            C("blob_return","VeinsBlobReturn","gf01_veins_blob_return").Say(kaelo,"Torniamo alla vasca.").Finish();
            foreach (bool defended in new[]{false,true})
            {
                string key=defended?"peace_defended":"peace_first";
                C(key,defended?"VeinsColonyPeaceDefended":"VeinsColonyPeaceFirst","gf01_veins_"+key)
                    .Say(slime,"Plip... prru!")
                    .Say(jonah,defended?"Questa volta non ci sbarrano la strada.":"Altri abitanti dei canali. Questi sembrano tranquilli.")
                    .Choice(jonah,new[]{"Credo che vogliano aiutarci.","Non capisco una parola.","Il problema era quel canale."},
                        new[]{"Possiamo lasciarli avvicinare.","Non credo fossero parole.","Adesso l'acqua arriva di nuovo alla vasca."})
                    .Say(slime,"Plip!").Say(kaelo,"Restiamo un momento.",DialogueEmotion.Happy)
                    .Finish(QuestEvent("ven26."+key+".complete",QuestSaveState.Completed));
            }
            C("heal","VeinsColonyHeal","gf01_veins_colony_heal").Say(slime,"Plip!")
                .Operation("Ricevere le cure?","Ricevi cure","Non ora").Finish();
            C("buried_seen","BuriedReserveDiscovery","gf01_buried_reserve_discovery")
                .Say(kaelo,"C'\u00e8 un contenitore sotto l'acqua. Ha un coperchio.")
                .Say(jonah,"Lo scarico \u00e8 sul bordo. Possiamo abbassare il livello.").Finish();
            C("drain","BuriedReservePanel","gf01_buried_reserve_panel").Say(jonah,"Ora il baule \u00e8 raggiungibile.").Finish();
            C("support_seen","PressureGalleryApproach","gf01_pressure_gallery_approach")
                .Say(kaelo,"La trave occupa tutto il passaggio.").Say(jonah,"Posso sollevarla. Ci sono due appoggi liberi, qui ai lati.")
                .Say(kaelo,"E tu come passi?").Say(jonah,"La poso sugli appoggi. Poi non avr\u00e0 pi\u00f9 bisogno di me.").Finish();
            all["support_seen"].ConfigureCompletionMessages(new[]{Text("ven26.support.help","Jonah pu\u00f2 usare Sostenere sugli ostacoli adatti. Usa il comando Interagisci per avviare l'azione: non serve tenere premuto.")});
            C("support_done","VeinsSupportDone","gf01_veins_support_done")
                .Choice(jonah,new[]{"Sei pi\u00f9 forte di quanto pensassi.","Meglio non toccarla pi\u00f9.","Regger\u00e0 anche al ritorno?"},
                    new[]{"Era incastrata male. Gli appoggi hanno fatto il resto.","Su questo siamo d'accordo.","S\u00ec. Adesso la tiene il sostegno, non io."},
                    new[]{DialogueEmotion.Surprised,DialogueEmotion.Neutral,DialogueEmotion.Neutral}).Finish();
            C("gallery","PressureGalleryRestored","gf01_pressure_gallery_restored")
                .Say(kaelo,"Questa volta niente segnalazioni?").Say(jonah,"No. Qui si aprono soltanto le paratie.").Finish();
            C("shortcut_seen","ReturnGearApproach","gf01_return_gear_approach")
                .Say(kaelo,"Questo passaggio torna al Collettore.").Say(jonah,"E il verricello \u00e8 finalmente dalla nostra parte.").Finish();
            C("shortcut","ReturnGearOpened","gf01_return_gear_opened").Say(kaelo,"Se dobbiamo tornare, passiamo di qui.").Finish();
            C("checkpoint","CheckpointApproach","gf01_veins_checkpoint_approach")
                .Say(guard,"Abbiamo ordine di riportarvi vivi.").Say(jonah,"Dillo anche al tuo compagno.")
                .Say(kaelo,"Lasciateci passare.").Say(guard,"Il passaggio \u00e8 chiuso. Tornate indietro.").Finish();
            C("chest","MaintenanceEliteConfirmation","gf01_maintenance_elite_confirmation")
                .Say(kaelo,"C'\u00e8 qualcosa che si muove l\u00ec dentro.").Say(jonah,"E non sembra contento di sentirci.")
                .Operation("Il baule si muove. Aprirlo pu\u00f2 provocare uno scontro facoltativo.","Apri","Non ora").Finish();
            C("node_seen","ThreeCurrentsDiscovery","gf01_three_currents_discovery")
                .Say(kaelo,"Dietro la parete c'\u00e8 un corridoio. Gira intorno al tratto crollato.")
                .Say(jonah,"C'\u00e8 un'apertura sul fianco. Ci passiamo entrambi.").Finish();
            C("node","ThreeCurrentsRestored","gf01_three_currents_restored")
                .Say(kaelo,"Il flusso prosegue dall'altra parte.").Say(jonah,"Verso le Bocche. Andiamo.").Finish();
            C("outlet","OutletGuardApproach","gf01_outlet_guard_approach")
                .Say(kaelo,"Il passaggio \u00e8 occupato.").Say(jonah,"Un Regolatore e un Pulsatore. Non si sposteranno da soli.")
                .Say(kaelo,"Restami vicino.").Finish();
            C("dam_seen","DamApproach","gf01_dam_approach")
                .Say(kaelo,"Quanto manca?").Say(jonah,"Oltre queste paratie c'\u00e8 l'esterno.")
                .Choice(jonah,new[]{"Voglio sentire di nuovo il vento.","Spero sia davvero l'ultima.","E fuori? Altre guardie?"},
                    new[]{"Il mare non \u00e8 lontano.","L'ultima di queste Vene, s\u00ec.","Non posso prometterti che sar\u00e0 sicuro. Ma almeno saremo fuori."},
                    new[]{DialogueEmotion.Sad,DialogueEmotion.Neutral,DialogueEmotion.Neutral})
                .Say(kaelo,"Apriamole.").Finish();
            C("dam","DamOpened","gf01_dam_opened").Say(jonah,"Niente salti, questa volta.")
                .Say(kaelo,"Meglio cos\u00ec.").Finish();
            foreach(var dialogue in all.Values) { EditorUtility.SetDirty(dialogue); if(!dialogue.IsValid(out string error))throw new InvalidOperationException(error); }
            return all;
        }
        internal static QuestDefinition BuildQuest()
        {
            var quest=Get<QuestDefinition>("Assets/GameData/Quests/VeinsQuietWaters.asset");
            var channel=new QuestObjectiveDefinition();channel.Configure("gf01_colony_channel","Controlla e libera il canale che alimenta la vasca.","Controlla e libera il canale che alimenta la vasca.",1,"",QuestObjectiveKind.CompleteEncounter,"gf01_veins_blob");
            var back=new QuestObjectiveDefinition();back.Configure("gf01_colony_return","Torna alla vasca e avvicinati ai Limarra.","Torna alla vasca e avvicinati ai Limarra.",1,"",QuestObjectiveKind.CompleteDialogue,"gf01_veins_peace_defended");
            quest.Configure(QuestId,QuestCategory.Secondary,"Acque tranquille","Acque tranquille",
                "Gli abitanti della vasca continuano a guardare il canale. Osserva cosa impedisce all'acqua di arrivare.",
                "Gli abitanti della vasca continuano a guardare il canale. Osserva cosa impedisce all'acqua di arrivare.",
                "Vene di Atlantide","Vene di Atlantide",2,new[]{channel,back},new QuestRewardDefinition(),false);
            EditorUtility.SetDirty(quest);return quest;
        }
        private static DialogueEventData QuestEvent(string id,QuestSaveState state) =>
            new DialogueEventData {eventId=id,type=DialogueEventType.SetQuestState,key=QuestId,questState=state};
        internal static LocalizedDialogueText Text(string key,string value)
        { string english=VeinsEnglishFirstPass.English(value);ChapterOneOpeningContentBuilder.AddText("Dialogue",key,english,value);var t=new LocalizedDialogueText();t.Configure(key,english,value);return t; }
        private static T Load<T>(string path) where T:UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException(path);
        private static T Get<T>(string path) where T:ScriptableObject
        { var asset=AssetDatabase.LoadAssetAtPath<T>(path);if(asset!=null)return asset;asset=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(asset,path);return asset; }
        private sealed class Conversation
        {
            private readonly string id; private readonly DialogueSpeakerProfile protagonist;
            private readonly List<DialogueNodeData> nodes=new List<DialogueNodeData>();
            private List<DialogueNodeData> tails=new List<DialogueNodeData>();
            private readonly DialogueAsset asset;
            internal Conversation(string key,string file,string identity,DialogueSpeakerProfile player,Dictionary<string,DialogueAsset> all)
            {
                id=identity;protagonist=player;
                asset=AssetDatabase.FindAssets("t:DialogueAsset",new[]{"Assets/Dialogue/Chapter01"})
                    .Select(g=>AssetDatabase.LoadAssetAtPath<DialogueAsset>(AssetDatabase.GUIDToAssetPath(g)))
                    .FirstOrDefault(d=>d.ConversationId==id) ?? Get<DialogueAsset>(Folder+file+".asset");all.Add(key,asset);
            }
            private DialogueNodeData Add(DialogueNodeType type,DialogueSpeakerProfile speaker=null,string text="",DialogueEmotion emotion=DialogueEmotion.Neutral)
            {
                var node=new DialogueNodeData {nodeId="line_"+nodes.Count,type=type,speaker=speaker,speakerEmotion=emotion,
                    text=Text("ven26."+id+"."+nodes.Count,text),autoAdvanceDelay=2.2f};nodes.Add(node);return node;
            }
            private void Connect(DialogueNodeData node) {foreach(var tail in tails)tail.nextNodeId=node.nodeId;tails=new List<DialogueNodeData>{node};}
            internal Conversation Say(DialogueSpeakerProfile speaker,string text,DialogueEmotion emotion=DialogueEmotion.Neutral)
            { Connect(Add(DialogueNodeType.Line,speaker,text,emotion));return this; }
            internal Conversation Choice(DialogueSpeakerProfile reply,string[] options,string[] answers,DialogueEmotion[] emotions=null)
            {
                var choice=Add(DialogueNodeType.Choice);Connect(choice);var ends=new List<DialogueNodeData>();
                for(int i=0;i<options.Length;i++)
                {
                    var line=Add(DialogueNodeType.Line,protagonist,options[i],emotions?[i]??DialogueEmotion.Neutral);
                    var response=Add(DialogueNodeType.Line,reply,answers[i]);line.nextNodeId=response.nodeId;ends.Add(response);
                    choice.choices.Add(new DialogueChoiceData {text=line.text,protagonistEmotion=emotions?[i]??DialogueEmotion.Neutral,nextNodeId=line.nodeId});
                }
                tails=ends;return this;
            }
            internal Conversation Operation(string question,string accept,string decline)
            {
                Say(null,question);var choice=Add(DialogueNodeType.Choice);Connect(choice);
                choice.choices.Add(new DialogueChoiceData {text=Text("ven26."+id+".accept",accept),nextNodeId="accepted"});
                choice.choices.Add(new DialogueChoiceData {text=Text("ven26."+id+".decline",decline),nextNodeId="declined"});
                nodes.Add(new DialogueNodeData {nodeId="accepted",type=DialogueNodeType.End});
                nodes.Add(new DialogueNodeData {nodeId="declined",type=DialogueNodeType.End});tails.Clear();return this;
            }
            internal void Finish(params DialogueEventData[] events)
            {
                if(tails.Count>0){var end=new DialogueNodeData {nodeId="end",type=DialogueNodeType.End,events=events.ToList()};nodes.Add(end);Connect(end);}
                asset.Configure(id,DialoguePresentationMode.Standard,protagonist,null,nodes[0].nodeId,nodes);
                asset.ConfigureCompletionMessages(Array.Empty<LocalizedDialogueText>());EditorUtility.SetDirty(asset);
            }
        }
    }
}
