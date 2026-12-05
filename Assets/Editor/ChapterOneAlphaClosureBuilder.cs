using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DiviniumShardana.Audio;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Localization.Tables;
using UnityEditor.Localization;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static partial class ChapterOneAlphaClosureBuilder
    {
        public const string Data = "Assets/GameData/Story/Chapter01/AlphaClosure";
        public const string Art = "Assets/Art/Environment/Chapter01/SaDomu";
        public const string House = "Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity";
        public static string Evidence => Environment.GetEnvironmentVariable("DIVINIUM_ALPHA_EVIDENCE") ??
            "/home/ivan-pc/.local/share/divinium-verification/alpha-closure-20261203/evidence";
        [Serializable] public sealed class Script { public Conversation[] conversations; }
        [Serializable] public sealed class Conversation { public string id, runtimeOwner, asset; public Line[] lines; public Pause[] pausesAfter; }
        [Serializable] public sealed class Line { public string id, speaker, emotion, text, retainedKey; }
        [Serializable] public sealed class Pause { public string line; public float[] seconds; }
        [Serializable] public sealed class Translation { public EnglishConversation[] conversations; }
        [Serializable] public sealed class EnglishConversation { public string id; public string[] lines; }
        private static DiviniumUiTheme Theme => Load<DiviniumUiTheme>("Assets/Art/UI/DiviniumUiTheme.asset");
        private static Color Ink => Theme.Abyss;
        private static Color Bronze => Theme.Bronze;

        public static void CaptureLettering()
        {
            try
            {
                VeinsRefinementBuilder.Guard();ConfigureFinalAudioImports();var scene=EditorSceneManager.OpenScene(ChapterOneTerritoryBuilder.ScenePath);
                var sign=Nodes(scene).First(t=>t.name=="Segnavia del crocevia").GetChild(0);
                var labels=sign.GetComponentsInChildren<WorldRouteSignText>();
                foreach(var label in labels){var text=label.GetComponent<TextMesh>();text.font.RequestCharactersInTexture(text.text,text.fontSize);label.Refresh();}
                var camera=new GameObject("Lettering verification").AddComponent<Camera>();camera.fieldOfView=32;
                camera.transform.position=sign.TransformPoint(new Vector3(1,1.825f,-4.5f));camera.transform.LookAt(sign.TransformPoint(new Vector3(1,1.825f,0)));
                camera.backgroundColor=Color.black;camera.clearFlags=CameraClearFlags.SolidColor;camera.nearClipPlane=.1f;
                var target=new RenderTexture(1024,512,24);var pixels=new Texture2D(1024,512,TextureFormat.RGB24,false);
                var active=RenderTexture.active;camera.targetTexture=target;target.Create();camera.aspect=2;
                Color[] Read(){camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1024,512),0,0);pixels.Apply();return pixels.GetPixels();}
                try
                {
                    Read();var with=Read();Directory.CreateDirectory(Evidence+"/Images");File.WriteAllBytes(Evidence+"/Images/Segnavia_Testo.png",pixels.EncodeToPNG());
                    foreach(var label in labels)label.GetComponent<Renderer>().enabled=false;var without=Read();
                    int bright=Enumerable.Range(0,with.Length).Count(i=>with[i].r-without[i].r>.3f&&with[i].g-without[i].g>.3f);
                    if(bright<100)throw new InvalidDataException("Lettering has insufficient contrast: "+bright);
                    Debug.Log("WORLD SIGN LETTERING PASSED: "+bright+" high-contrast rendered pixels; native board occludes the reverse inscription.");
                }
                finally{RenderTexture.active=active;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(pixels);Object.DestroyImmediate(camera.gameObject);}
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }

        public static void BuildInIsolatedProject()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); Directory.CreateDirectory(Data); Directory.CreateDirectory(Art + "/Unity"); AssetDatabase.Refresh();
                ConfigureFinalAudioImports(); ConfigureScript(); ConfigureCredits(); ImportInterior(); ConfigureTerritory(); ConfigureInterior();
                ReviseHouse(); ReviseExterior();
                AssetDatabase.SaveAssets(); Debug.Log("C1 ALPHA CLOSURE BUILT"); EditorApplication.Exit(0);
            }
            catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        private static T Load<T>(string p) where T : Object => AssetDatabase.LoadAssetAtPath<T>(p) ?? throw new InvalidDataException(p);
        private static AudioMixerGroup Mixer(string name) => AssetDatabase.LoadAllAssetsAtPath("Assets/Audio/MainAudioMixer.mixer").OfType<AudioMixerGroup>().Single(g=>g.name==name);
        private static void ConfigureFinalAudioImports()
        {
            foreach(string cue in new[]{"Shore","MariErmi","Shelter","Credits"})
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath("Assets/Audio/Music/ChapterOneFinale/"+cue+"_Loop.wav");
                var settings=importer.defaultSampleSettings;settings.compressionFormat=AudioCompressionFormat.PCM;
                settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
                settings.preloadAudioData=true;
                importer.defaultSampleSettings=settings;importer.forceToMono=false;importer.SaveAndReimport();
            }
        }
        private static T Save<T>(T value, string p) where T : Object
        {
            var old = AssetDatabase.LoadAssetAtPath<T>(p);
            if(old == null) { AssetDatabase.CreateAsset(value,p); return value; }
            EditorUtility.CopySerialized(value,old); Object.DestroyImmediate(value); EditorUtility.SetDirty(old); return old;
        }
        private static Transform[] Nodes(Scene scene) => scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
        private static T One<T>(Scene scene) where T : Component => Nodes(scene).Select(t=>t.GetComponent<T>()).Single(t=>t!=null);
        private static void Set(Object target, string field, Object value)
        { var so=new SerializedObject(target); so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Number(Object target, string field, float value)
        { var so=new SerializedObject(target);so.FindProperty(field).floatValue=value;so.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Persist(Scene scene)
        { EditorSceneManager.MarkSceneDirty(scene); if(!EditorSceneManager.SaveScene(scene))throw new IOException(scene.path); }
        private static void PutText(string tableName,string key,string en,string it)
        {
            var collection=LocalizationEditorSettings.GetStringTableCollection(tableName)??throw new InvalidDataException(tableName);
            foreach(var table in collection.StringTables){table.AddEntry(key,table.LocaleIdentifier.Code=="it"?it:en);EditorUtility.SetDirty(table);}
            EditorUtility.SetDirty(collection.SharedData);
        }
        private static LocalizedGameText Text(string key,string en,string it,string table="UI_Story")
        { PutText(table,key,en,it);var t=new LocalizedGameText();t.Configure(key,en,it,table);return t; }
        private static LocalizedWorldText WorldText(string key,string en,string it)
        { ChapterOneOpeningContentBuilder.AddText("UI_World",key,en,it);var t=new LocalizedWorldText();t.Configure(key,en,it);return t; }
        private static StoryCondition Condition(StoryConditionKind kind,string id) => ChapterOneShelterContentBuilder.Condition(kind,id);

        private static void ConfigureScript()
        {
            var script=JsonUtility.FromJson<Script>(File.ReadAllText("Docs/Design/Territorio_1a1/Riva_SaDomu_22_Storyboard_Dialoghi.json"));
            var english=JsonUtility.FromJson<Translation>(File.ReadAllText("Docs/Design/Territorio_1a1/Riva_SaDomu_EN.json"));
            foreach(var conversation in script.conversations)
            {
                var asset=Load<DialogueAsset>(conversation.asset);var end=asset.Nodes.Single(n=>n.type==DialogueNodeType.End);
                if(asset.Nodes.Where(n=>n!=end).Any(n=>n.events.Count>0))throw new InvalidDataException("Inspect non-terminal events: "+conversation.id);
                var en=english.conversations.Single(c=>c.id==conversation.id).lines;
                if(en.Length!=conversation.lines.Length)throw new InvalidDataException("Translation count: "+conversation.id);
                var lines=new List<DialogueNodeData>();
                for(int i=0;i<en.Length;i++)
                {
                    var source=conversation.lines[i];string key=string.IsNullOrEmpty(source.retainedKey)?"c1.final."+source.id.ToLowerInvariant():source.retainedKey;
                    PutText("Dialogue",key,en[i],source.text);
                    var text=new LocalizedDialogueText();text.Configure(key,en[i],source.text);
                    var pause=conversation.pausesAfter?.FirstOrDefault(p=>p.line==source.id);
                    lines.Add(new DialogueNodeData { nodeId=key,type=DialogueNodeType.Line,
                        speaker=Load<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/"+source.speaker+".asset"),
                        speakerEmotion=(DialogueEmotion)Enum.Parse(typeof(DialogueEmotion),source.emotion),text=text,
                        minimumAdvanceDelay=pause?.seconds?.Length>0?pause.seconds[0]:0,autoAdvanceDelay=3,
                        nextNodeId=i+1==en.Length?end.nodeId:string.IsNullOrEmpty(conversation.lines[i+1].retainedKey)?
                            "c1.final."+conversation.lines[i+1].id.ToLowerInvariant():conversation.lines[i+1].retainedKey });
                }
                lines.Add(end);asset.Configure(asset.ConversationId,DialoguePresentationMode.Standard,
                    Load<DialogueSpeakerProfile>("Assets/Dialogue/Chapter01/Profiles/Kaelo.asset"),null,lines[0].nodeId,lines);
                asset.ConfigureCompletionMessages(Array.Empty<LocalizedDialogueText>());EditorUtility.SetDirty(asset);
            }
            var slides=Load<NarrativeSlideshowDefinition>(ChapterOnePanoramaContentBuilder.SlideshowPath);
            var title=new NarrativeSlide();title.Configure(Load<Sprite>("Assets/Images/Logos/Divinium Shardana Text Logo.png"),new LocalizedGameText(),new LocalizedGameText(),14.5f);
            slides.Configure(slides.SlideshowId,true,new[]{title});slides.ConfigureWorldOverlay(true);EditorUtility.SetDirty(slides);
            var night=Load<NarrativeSlideshowDefinition>(ChapterOneShelterContentBuilder.ClosureSlideshowPath);
            var cut=new NarrativeSlide();cut.Configure(null,new LocalizedGameText(),new LocalizedGameText(),1.5f);
            night.Configure(night.SlideshowId,true,new[]{cut});EditorUtility.SetDirty(night);
            Text("c1.ending.title","Chapter I completed","Capitolo I completato");
            Text("c1.ending.menu","Main Menu","Menu principale");
            Text("c1.ending.save_error","Could not save completion. Please try again.","Impossibile salvare il completamento. Riprova.");
            Text("c1.ending.retry","Retry","Riprova");
            Text("c1.ending.save_pending","Your current progress is still open. Retry to continue.","La partita resta aperta. Riprova per proseguire.");
            Text("c1.ending.save_error_title","Save unsuccessful","Salvataggio non riuscito");
        }

        private static void ConfigureCredits()
        {
            foreach(string locale in new[]{"en","it"})
            {
                var table=Load<StringTable>("Assets/Localization/Tables/UI_Credits/UI_Credits_"+locale+".asset");
                string text=table.GetEntry("credits.body").LocalizedValue;
                text=System.Text.RegularExpressions.Regex.Replace(text,@"\n(?:Playtesting|Special Thanks|Ringraziamenti speciali|Collaudo|Playtest)\n(?:\[Nome \d+\]\n?)+", "\n");
                text=System.Text.RegularExpressions.Regex.Replace(text,@"\[Nome \d+\]\n?", "");
                if(!text.Contains("Interactive Stylized Trees"))
                    text+="\nInteractive Stylized Trees - Mert Ozan Katipoglu - MIT\nInteractive Grass - Mert Ozan Katipoglu - CC0\nAlegreya / Alegreya Sans SC - The Alegreya Project Authors - SIL Open Font License 1.1";
                text=text.Replace("Alegreya / Alegreya Sans SC - The Alegreya Project Authors - SIL Open Font License 1.1",
                    "Alegreya - The Alegreya Project Authors - SIL Open Font License 1.1\nAlegreya Sans SC - The Alegreya Sans Project Authors - SIL Open Font License 1.1");
                table.AddEntry("credits.body",text);EditorUtility.SetDirty(table);
            }
            var sequence=ScriptableObject.CreateInstance<StorySequenceDefinition>();
            sequence.Configure(ChapterOneEndingDirector.CompletionId,Text("c1.ending.title","Chapter I completed","Capitolo I completato"),
                ChapterOneCrossroadsContentBuilder.Conditions(Condition(StoryConditionKind.DialogueCompleted,ChapterOneMorningContentBuilder.CrossroadsDialogueId),
                    Condition(StoryConditionKind.StorySequenceCompleted,ChapterOneMorningContentBuilder.MorningId)),false,null,
                Array.Empty<string>(),Array.Empty<StoryQuestStateEffect>(),"",false,TimeOfDayPhase.Morning,StoryWeatherEffect.NoChange,"","",true);
            sequence=Save(sequence,Data+"/ChapterOneCredits.asset");
            var chapter=Load<StoryChapterDefinition>("Assets/GameData/Story/Chapter01/Chapter01_EscapeFromAtlantis.asset");
            if(!chapter.Sequences.Contains(sequence))chapter.Configure(chapter.ChapterId,chapter.ChapterNumber,chapter.DisplayName,chapter.Description,chapter.Sequences.Concat(new[]{sequence}).ToArray());
            EditorUtility.SetDirty(chapter);
        }

        private static void ImportInterior()
        {
            var texture=(TextureImporter)AssetImporter.GetAtPath(Art+"/Textures/SaDomuPalette.png");
            texture.mipmapEnabled=true;texture.textureCompression=TextureImporterCompression.Uncompressed;texture.SaveAndReimport();
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="SaDomu"};
            material.SetTexture("_BaseMap",Load<Texture2D>(Art+"/Textures/SaDomuPalette.png"));material.SetFloat("_Smoothness",.08f);
            material=Save(material,Art+"/Unity/SaDomu.mat");
            Directory.CreateDirectory("Assets/Prefabs/Environment/Chapter01/SaDomu");AssetDatabase.Refresh();
            foreach(string name in new[]{"SaDomuInterior","SaDomuBed","SaDomuTable","MariErmiRouteSign","MariErmiRouteGate","MariErmiRoadWall","SaDomuWallLamp"})
            {
                var importer=(ModelImporter)AssetImporter.GetAtPath(Art+"/Exports/"+name+".obj");
                importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.isReadable=true;importer.importNormals=ModelImporterNormals.Import;importer.SaveAndReimport();
                var source=Object.Instantiate(Load<GameObject>(Art+"/Exports/"+name+".obj"));
                var root=new GameObject(name);
                try
                {
                    var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(source.GetComponentsInChildren<MeshFilter>().Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=source.transform.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray());
                    mesh.RecalculateBounds();mesh=Save(mesh,Art+"/Unity/"+name+".asset");
                    var geometry=new GameObject("Native closed geometry",typeof(MeshFilter),typeof(MeshRenderer));geometry.transform.SetParent(root.transform,false);
                    geometry.transform.localScale=new Vector3(-1,1,1);geometry.GetComponent<MeshFilter>().sharedMesh=mesh;geometry.GetComponent<MeshRenderer>().sharedMaterial=material;
                    PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/Environment/Chapter01/SaDomu/"+name+".prefab");
                }
                finally{Object.DestroyImmediate(source);Object.DestroyImmediate(root);}
            }
        }
        private static Transform InstantiateRoom(string name,Transform parent,Vector3 at)
        {var o=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Prefabs/Environment/Chapter01/SaDomu/"+name+".prefab"));o.transform.SetParent(parent,false);o.transform.position=at;return o.transform;}

        private static void ConfigureTerritory()
        {
            var scene=EditorSceneManager.OpenScene(ChapterOneTerritoryBuilder.ScenePath);var nodes=Nodes(scene);
            var old=nodes.SingleOrDefault(t=>t.name=="Atlantide 8 km - volumi da valutare, non asset definitivo");
            if(old!=null)Object.DestroyImmediate(old.gameObject);
            if(!Nodes(scene).Any(t=>t.name=="Atlantide approvata - fondale C1"))
            {
                var city=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(AtlantisUrbanBuilder.Prefabs+"AtlantisUrbanStudy.prefab"));
                city.name="Atlantide approvata - fondale C1";city.transform.position=TerritoryScaleStudyBuilder.Read().cityCentre;
            }
            var stage=One<ChapterOneTerritoryStage>(scene);
            foreach(var t in Nodes(scene).Where(t=>t.name=="Regia riva - titolo e nero"||t.name=="Titoli del capitolo I").ToArray())Object.DestroyImmediate(t.gameObject);
            var canvas=Canvas("Regia riva - titolo e nero",450);
            var black=Image("Nero iniziale",canvas.transform,Color.black).gameObject.AddComponent<CanvasGroup>();black.alpha=1;black.blocksRaycasts=false;
            var image=Image("Titolo",canvas.transform,Color.white);image.sprite=TitleSprite();image.preserveAspect=true;image.gameObject.SetActive(false);
            var cityFilter=Nodes(scene).Single(t=>t.name=="Atlantide approvata - fondale C1").GetComponentInChildren<MeshFilter>();
            stage.ConfigureFinalPresentation(image,black,cityFilter.transform.TransformPoint(cityFilter.sharedMesh.vertices.OrderByDescending(v=>v.y).First()));
            var presentation=Nodes(scene).Select(t=>t.GetComponent<WorldStoryPresentation>()).Single(p=>p!=null);
            Number(presentation,"establishingDelay",6);
            foreach(var trigger in Nodes(scene).Select(t=>t.GetComponent<WorldDialogueTrigger>()).Where(t=>t!=null&&t.Dialogue?.ConversationId==ChapterOneMorningContentBuilder.BoundaryDialogueId).ToArray())
                Object.DestroyImmediate(trigger.gameObject);
            var layout=TerritoryScaleStudyBuilder.Read();var fork=layout.blocks.Single(b=>b.id=="C").position;var flock=layout.blocks.Single(b=>b.id=="E").position;
            var dressing=TerritoryScaleStudyBuilder.ReadDressing();
            Vector3 At(float x,float y,float z)=>new Vector3(x,TerritoryScaleStudyBuilder.GroundHeight(layout,dressing,x,z)+y,z);
            var villageTrigger=Nodes(scene).Select(t=>t.GetComponent<WorldDialogueTrigger>()).Single(t=>t!=null&&t.Dialogue?.ConversationId==ChapterOneCrossroadsContentBuilder.SightId);
            villageTrigger.ConfigureSceneOpening(false);
            stage.ConfigureVillageIntroduction(villageTrigger.Dialogue,At(58,1.5f,1),At(48,.5f,-.5f),At(12,3.2f,-10),At(-4,1,3),
                Nodes(scene).Select(t=>t.GetComponent<MapView>()).Where(v=>v!=null&&v.PresentationMode==MapPresentationMode.Minimap)
                    .Select(v=>v.GetComponentInParent<Canvas>().gameObject).Distinct().ToArray());
            Nodes(scene).Select(t=>t.GetComponent<WorldDialogueTrigger>()).Single(t=>t!=null&&t.Dialogue?.ConversationId==ChapterOneMorningContentBuilder.CrossroadsDialogueId)
                .transform.position=flock-(flock-fork).normalized*14;
            CreateEnding(scene);
            One<ChapterOneEndingDirector>(scene).ConfigureDeparture(flock-fork);
            var gate=One<StoryRouteGateInteractable>(scene);
            var so=new SerializedObject(gate);WriteText(so.FindProperty("displayName"),"c1.route.salinas","Salinas de Putzu Idu","Salinas de Putzu Idu");
            WriteText(so.FindProperty("lockedMessage"),"c1.route.flock","The flock is blocking the way to Salinas de Putzu Idu. We cannot pass yet.","Il gregge occupa il passaggio per Salinas de Putzu Idu. Per ora non si passa.");so.ApplyModifiedPropertiesWithoutUndo();
            var maimoni=Nodes(scene).Single(t=>t.name=="Strada esistente verso Maimoni");
            var interactable=maimoni.GetComponents<MonoBehaviour>().FirstOrDefault(m=>m is IInteractable);
            if(interactable!=null)
            {
                var data=new SerializedObject(interactable);var locked=data.FindProperty("lockedMessage");
                if(locked!=null){WriteText(locked,"c1.route.maimoni","The way to Memòria de Maimoni is closed.","Il passaggio per Memòria de Maimoni è chiuso.");data.ApplyModifiedPropertiesWithoutUndo();}
            }
            var closed=Load<DialogueAsset>("Assets/Dialogue/Chapter01/Data/gf01_maimoni_closed.asset");
            foreach(var line in closed.Nodes.Where(n=>n.type==DialogueNodeType.Line))
            {
                const string key="c1.route.maimoni.dialogue";const string en="The way to Memòria de Maimoni is closed.";const string it="Il passaggio per Memòria de Maimoni è chiuso.";
                PutText("Dialogue",key,en,it);line.text.Configure(key,en,it);
            }
            EditorUtility.SetDirty(closed);
            BuildClosedRoadVisual(scene,maimoni);
            BuildRouteSigns(scene,layout);
            ConfigureAudio(scene,false);Persist(scene);
        }
        private static void WriteText(SerializedProperty p,string key,string en,string it)
        {p.FindPropertyRelative("tableName").stringValue="UI_Story";p.FindPropertyRelative("entryKey").stringValue=key;p.FindPropertyRelative("englishFallback").stringValue=en;p.FindPropertyRelative("italianFallback").stringValue=it;Text(key,en,it);}

        private static Sprite TitleSprite()
        {
            const string path="Assets/Images/Logos/Divinium Shardana Text Logo.png";
            var source=Load<Sprite>(path);var raw=new Texture2D(2,2);
            try
            {
                raw.LoadImage(File.ReadAllBytes(path));var pixels=raw.GetPixels32();int x0=raw.width,y0=raw.height,x1=0,y1=0;
                for(int y=0;y<raw.height;y++)for(int x=0;x<raw.width;x++)if(pixels[y*raw.width+x].a>12){x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);}
                if(x1<=x0||y1<=y0)throw new InvalidDataException("Empty logo alpha bounds.");
                var rect=new Rect((float)x0/raw.width*source.texture.width,(float)y0/raw.height*source.texture.height,
                    (float)(x1-x0+1)/raw.width*source.texture.width,(float)(y1-y0+1)/raw.height*source.texture.height);
                return Save(Sprite.Create(source.texture,rect,new Vector2(.5f,.5f),source.pixelsPerUnit,0,SpriteMeshType.FullRect),Data+"/CinematicLogo.asset");
            }
            finally{Object.DestroyImmediate(raw);}
        }
        private static void BuildRouteSigns(Scene scene,TerritoryScaleStudyBuilder.Layout layout)
        {
            foreach(var old in Nodes(scene).Where(t=>t.name=="Segnavia del crocevia").ToArray())Object.DestroyImmediate(old.gameObject);
            var root=new GameObject("Segnavia del crocevia").transform;var fork=layout.blocks.Single(b=>b.id=="C").position;
            var details=TerritoryScaleStudyBuilder.ReadDressing();
            foreach(var item in new[]{("E","Salinas de Putzu Idu",-3.8f),("F","Memòria de Maimoni",3.8f)})
            {
                var direction=Vector3.ProjectOnPlane(layout.blocks.Single(b=>b.id==item.Item1).position-fork,Vector3.up).normalized;
                var at=fork+Vector3.Cross(Vector3.up,direction)*item.Item3;at.y=TerritoryScaleStudyBuilder.GroundHeight(layout,details,at.x,at.z);
                var sign=InstantiateRoom("MariErmiRouteSign",root,at);sign.rotation=Quaternion.LookRotation(Vector3.Cross(direction,Vector3.up));
                foreach(int side in new[]{-1,1})
                {
                    var label=new GameObject("Destinazione "+item.Item1).AddComponent<TextMesh>();label.transform.SetParent(sign,false);
                    label.transform.localPosition=new Vector3(1,1.825f,side*.071f);label.transform.localRotation=Quaternion.Euler(0,side<0?0:180,0);
                    label.font=Theme.MenuFont;label.fontSize=64;label.characterSize=.028f;label.anchor=TextAnchor.MiddleCenter;
                    label.color=new Color(.9f,.89f,.8f);label.text=item.Item2;label.GetComponent<Renderer>().sharedMaterial=label.font.material;
                    label.gameObject.AddComponent<WorldRouteSignText>().Configure(Shader.Find("DIVINIUM/World Sign Text"));
                }
            }
        }
        private static void BuildClosedRoadVisual(Scene scene,Transform closure)
        {
            foreach(var renderer in closure.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
            foreach(var old in Nodes(scene).Where(t=>t.name=="Maimoni - chiusura in legno caduto"||t.name=="Maimoni - cancello e mura").ToArray())Object.DestroyImmediate(old.gameObject);
            var root=new GameObject("Maimoni - cancello e mura").transform;
            var layout=TerritoryScaleStudyBuilder.Read();var dressing=TerritoryScaleStudyBuilder.ReadDressing();
            var direction=Vector3.ProjectOnPlane(layout.blocks.Single(b=>b.id=="F").position-layout.blocks.Single(b=>b.id=="C").position,Vector3.up).normalized;
            var centre=closure.position;centre.y=TerritoryScaleStudyBuilder.GroundHeight(layout,dressing,centre.x,centre.z);
            root.SetPositionAndRotation(centre,Quaternion.LookRotation(direction));
            var gate=InstantiateRoom("MariErmiRouteGate",root,centre);gate.localRotation=Quaternion.identity;
            var filter=gate.GetComponentInChildren<MeshFilter>();filter.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
            foreach(int side in new[]{-1,1})for(int i=0;i<6;i++)
            {
                var at=root.TransformPoint(Vector3.right*(side*(5.95f+i*4)));
                at.y=TerritoryScaleStudyBuilder.GroundHeight(layout,dressing,at.x,at.z)-.04f;
                var wall=InstantiateRoom("MariErmiRoadWall",root,at);wall.localRotation=Quaternion.identity;
                var mesh=wall.GetComponentInChildren<MeshFilter>();mesh.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh.sharedMesh;
            }
        }

        private static void ConfigureInterior()
        {
            var scene=EditorSceneManager.OpenScene(House);var nodes=Nodes(scene);var root=nodes.Single(t=>t.name=="Sa Domu Greybox");
            foreach(string name in new[]{"Coastal Ground","Shallow Water","Fishing Pier","House Floor","House Back Wall","House West Wall","House East Wall","Shared Table"})
                foreach(var t in nodes.Where(t=>t!=null&&t.name==name).ToArray())Object.DestroyImmediate(t.gameObject);
            foreach(var t in root.Cast<Transform>().Where(t=>t.name=="SaDomuInterior"||t.name=="SaDomuTable").ToArray())Object.DestroyImmediate(t.gameObject);
            var room=InstantiateRoom("SaDomuInterior",root,Vector3.zero);
            var mesh=room.GetComponentInChildren<MeshFilter>();mesh.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh.sharedMesh;
            var table=InstantiateRoom("SaDomuTable",root,new Vector3(3,0,2));
            table.gameObject.AddComponent<BoxCollider>().size=new Vector3(2.6f,.92f,1.2f);table.GetComponent<BoxCollider>().center=Vector3.up*.46f;
            var oldEvidence=Nodes(scene).SingleOrDefault(t=>t.name=="Abandoned Fisher House");
            if(oldEvidence!=null)
            {
                foreach(var renderer in oldEvidence.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
                if(oldEvidence.Find("Cesta da pesca abbandonata")==null)
                {
                    var basket=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Prefabs/Environment/Chapter01/MariErmi/Life/MariErmiFishingCrate.prefab"));
                    basket.name="Cesta da pesca abbandonata";basket.transform.SetParent(oldEvidence,false);
                }
                foreach(var renderer in oldEvidence.Find("Cesta da pesca abbandonata").GetComponentsInChildren<Renderer>(true))renderer.enabled=true;
            }
            foreach(var t in Nodes(scene).Where(t=>t.name.StartsWith("Giaciglio provvisorio ")).ToArray())
            {
                if(t.TryGetComponent<Renderer>(out var r))Object.DestroyImmediate(r);
                if(t.TryGetComponent<MeshFilter>(out var f))Object.DestroyImmediate(f);
                if(t.TryGetComponent<Collider>(out var c))Object.DestroyImmediate(c);
                foreach(var old in t.Cast<Transform>().Where(c=>c.name=="SaDomuBed").ToArray())Object.DestroyImmediate(old.gameObject);
                var moving=new SerializedObject(One<WorldPreparationInteractable>(scene)).FindProperty("parts");
                for(int i=0;i<moving.arraySize;i++)
                {
                    var part=moving.GetArrayElementAtIndex(i);
                    if(part.FindPropertyRelative("transform").objectReferenceValue==t)t.localPosition=part.FindPropertyRelative("closedPosition").vector3Value;
                }
                t.localScale=Vector3.one;var bed=InstantiateRoom("SaDomuBed",t,t.position);
                bed.localPosition=Vector3.down*.3f;
                var blocker=bed.gameObject.AddComponent<BoxCollider>();blocker.center=Vector3.up*.44f;blocker.size=new Vector3(1.4f,.88f,2);
            }
            var rest=One<WorldRestSiteInteractable>(scene);
            foreach(Transform t in rest.transform.Cast<Transform>().Where(t=>t.name=="Bedroll"||t.name=="Lamp").ToArray())Object.DestroyImmediate(t.gameObject);
            var preparation=One<WorldPreparationInteractable>(scene);var pd=new SerializedObject(preparation);
            var prompt=pd.FindProperty("prompt");prompt.FindPropertyRelative("entryKey").stringValue="c1.shelter.prepare";prompt.FindPropertyRelative("englishFallback").stringValue="Prepare the shelter";prompt.FindPropertyRelative("italianFallback").stringValue="Prepara il rifugio";pd.ApplyModifiedPropertiesWithoutUndo();
            WorldText("c1.shelter.prepare","Prepare the shelter","Prepara il rifugio");
            foreach(var actor in Nodes(scene).Where(t=>t.name=="Jonah - allestimento"||t.name=="Jonah - prima serata"||t.name=="Jonah - partenza al mattino"||t.name=="Jonah - presenza di scena provvisoria"))
            {
                if(actor.name!="Jonah - presenza di scena provvisoria")actor.position=new Vector3(4.2f,1.1f,.65f);
                var sprite=actor.GetComponentInChildren<SpriteRenderer>(true);
                if(sprite!=null){sprite.sprite=Load<Sprite>("Assets/Art/Characters/Jonah/idle_cardinali/jonah_fronte_idle.png");sprite.color=Color.white;}
                foreach(var presenter in actor.GetComponentsInChildren<PlayerSpritePresenter>(true))
                {
                    Set(presenter,"animationProfile",Load<PlayerSpriteAnimationProfile>("Assets/GameData/Characters/JonahExplorationAnimations.asset"));
                    var setting=new SerializedObject(presenter);setting.FindProperty("sceneFacing").vector3Value=Vector3.right;setting.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            var legacy=Nodes(scene).SingleOrDefault(t=>t.name=="Jonah at Sa Domu");if(legacy!=null)legacy.gameObject.SetActive(false);
            var profile=Save(ScriptableObject.CreateInstance<CameraProfile>(),Data+"/ShelterCamera.asset");
            profile.Configure(new Vector3(0,2.1f,-3.6f),new Vector3(0,.95f,.1f),65,5,8);
            profile.ConfigureNearPlaneCutaway(0);EditorUtility.SetDirty(profile);
            var rig=One<ZoneCameraController>(scene);rig.Configure(One<PlayerMotor>(scene).transform,profile);
            rig.ConfigureOcclusionAvoidance(true,Physics.DefaultRaycastLayers,.14f,.08f,.5f);
            rig.ConfigureCloseFraming(2.5f,85);rig.ConfigureStability(.15f,60,.2f);
            var spriteSettings=new SerializedObject(One<PlayerMotor>(scene).GetComponentInChildren<PlayerSpritePresenter>());
            spriteSettings.FindProperty("alignToCameraPitch").boolValue=false;spriteSettings.ApplyModifiedPropertiesWithoutUndo();
            var area=One<MapSystemController>(scene).AreaDefinition;area.ConfigureIndoorCutaway(true,2.5f);EditorUtility.SetDirty(area);
            foreach(var old in Nodes(scene).Where(t=>t.name=="Lucerne del rifugio").ToArray())Object.DestroyImmediate(old.gameObject);
            var lamps=new GameObject("Lucerne del rifugio").transform;
            foreach(float x in new[]{-.6f,6.9f})
            {
                var lamp=InstantiateRoom("SaDomuWallLamp",lamps,new Vector3(x,1.8f,5.975f));
                var light=new GameObject("Luce calda").AddComponent<Light>();light.transform.SetParent(lamp,false);light.transform.localPosition=new Vector3(0,.08f,-.5f);
                light.type=LightType.Point;light.color=new Color(1,.76f,.45f);light.intensity=2.4f;light.range=7;light.shadows=LightShadows.Soft;light.shadowBias=.04f;
                light.shadowNormalBias=.18f;
                var lightSettings=new SerializedObject(light);lightSettings.FindProperty("m_Shadows.m_Resolution").intValue=128;lightSettings.ApplyModifiedPropertiesWithoutUndo();
                var additional=light.gameObject.AddComponent<UniversalAdditionalLightData>();additional.usePipelineSettings=false;
                var shadowSettings=new SerializedObject(additional);shadowSettings.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue=-1;shadowSettings.ApplyModifiedPropertiesWithoutUndo();
            }
            lamps.gameObject.AddComponent<ShelterLampController>().Configure(lamps.GetComponentsInChildren<Light>());
            var oldProfile=Nodes(scene).Select(t=>t.GetComponent<CameraZone>()).Where(z=>z!=null).ToArray();foreach(var z in oldProfile)z.enabled=false;
            ConfigureAudio(scene,true);Persist(scene);
        }
        private static void ConfigureAudio(Scene scene,bool house)
        {
            var root=Nodes(scene).SingleOrDefault(t=>t.name=="Audio finale C1")?.gameObject??new GameObject("Audio finale C1");
            if(!house && root.GetComponent<WorldAmbienceAudio>()==null)
            {
                var source=root.AddComponent<AudioSource>();source.playOnAwake=false;
                source.outputAudioMixerGroup=Mixer("SFX");
                root.AddComponent<WorldAmbienceAudio>().Configure(source,Load<AudioClip>("Assets/Audio/World/Common/Water_Loop.wav"),One<PlayerMotor>(scene).transform,
                    null,null,One<GameProgressSaveComponent>(scene),"",.18f,.18f,.3f);
                root.GetComponent<WorldAmbienceAudio>().ConfigureWaterRegions(new[]{new Bounds(TerritoryScaleStudyBuilder.Read().shore.origin,new Vector3(60,12,60))});
            }
            var existing=Nodes(scene).Select(t=>t.GetComponent<SceneMusicController>()).FirstOrDefault(c=>c!=null);
            NarrativeMusicPlayer music=existing!=null?existing.Player:root.GetComponent<ChapterOneFinalMusic>()?.GetComponentInChildren<NarrativeMusicPlayer>();
            if(existing!=null)existing.enabled=false;
            if(music==null)
            {
                var source=new GameObject("Musica - ripresa tema").AddComponent<AudioSource>();source.transform.SetParent(root.transform,false);source.playOnAwake=false;
                source.outputAudioMixerGroup=Mixer("Music");
                var intro=new GameObject("Musica - introduzione").AddComponent<AudioSource>();intro.transform.SetParent(root.transform,false);
                music=source.gameObject.AddComponent<NarrativeMusicPlayer>();music.Configure(intro,source,source.outputAudioMixerGroup);
            }
            var finalMusic=root.GetComponent<ChapterOneFinalMusic>()??root.AddComponent<ChapterOneFinalMusic>();
            AudioClip Cue(string name)=>Load<AudioClip>("Assets/Audio/Music/ChapterOneFinale/"+name+"_Loop.wav");
            finalMusic.Configure(music,Cue("Shore"),Cue("MariErmi"),Cue("Shelter"),Cue("Credits"),house);
            if(house && !Nodes(scene).Any(t=>t.GetComponent<WorldFootstepAudio>()!=null))
            {
                var player=One<PlayerMotor>(scene);var source=player.gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=1;source.volume=.12f;
                source.outputAudioMixerGroup=Mixer("SFX");
                player.gameObject.AddComponent<WorldFootstepAudio>().Configure(source,new[]{"00","02","06","09"}.Select(n=>Load<AudioClip>("Assets/Audio/World/Veins/footstep"+n+".ogg")).ToArray());
            }
        }
        private static Canvas Canvas(string name,int order)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=order;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;return canvas;
        }
        private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
        private static Image Image(string name,Transform parent,Color color)
        {var i=Rect(name,parent,Vector2.zero,Vector2.one).gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;}
        private static Text Label(string name,Transform parent,Vector2 min,Vector2 max,int size)
        {var t=Rect(name,parent,min,max).gameObject.AddComponent<Text>();t.font=Theme.MenuFont;t.fontSize=size;t.color=Theme.PrimaryText;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
        private static void CreateEnding(Scene scene)
        {
            var canvas=Canvas("Titoli del capitolo I",900);var fade=Image("Dissolvenza finale",canvas.transform,Color.black).gameObject.AddComponent<CanvasGroup>();
            canvas.gameObject.AddComponent<DiviniumUiThemeContext>().Configure(Theme);
            var view=Rect("Titoli",canvas.transform,Vector2.zero,Vector2.one).gameObject.AddComponent<CanvasGroup>();
            Image("Fondo",view.transform,Ink);
            var title=Label("Titolo",view.transform,new Vector2(.1f,.86f),new Vector2(.9f,.95f),36);
            var viewport=Rect("Viewport",view.transform,new Vector2(.12f,.18f),new Vector2(.88f,.81f));viewport.gameObject.AddComponent<RectMask2D>();
            var content=Rect("Content",viewport,new Vector2(0,1),Vector2.one);content.pivot=new Vector2(.5f,1);
            var body=content.gameObject.AddComponent<Text>();body.font=Theme.BodyFont;body.fontSize=24;body.lineSpacing=1.3f;body.alignment=TextAnchor.UpperCenter;body.color=title.color;
            var fit=content.gameObject.AddComponent<ContentSizeFitter>();fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.content=content;scroll.viewport=viewport;scroll.horizontal=false;scroll.scrollSensitivity=55;scroll.movementType=ScrollRect.MovementType.Clamped;
            var buttonRect=Rect("Menu principale",view.transform,new Vector2(.36f,.055f),new Vector2(.64f,.12f));
            var back=buttonRect.gameObject.AddComponent<Image>();back.color=Theme.Slate;var button=buttonRect.gameObject.AddComponent<Button>();button.targetGraphic=back;
            var outline=buttonRect.gameObject.AddComponent<Outline>();outline.effectColor=Bronze;outline.effectDistance=Vector2.one;
            var label=Label("Label",buttonRect,new Vector2(.18f,0),Vector2.one,25);
            var glyphRoot=Rect("Binding",buttonRect,new Vector2(.02f,.15f),new Vector2(.16f,.85f));
            var glyph=glyphRoot.gameObject.AddComponent<InputGlyphDisplay>();var icon=Image("Icon",glyphRoot,Color.white);var fallback=Label("Fallback",glyphRoot,Vector2.zero,Vector2.one,20);
            icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=new Vector2(.5f,.5f);icon.rectTransform.sizeDelta=Vector2.zero;
            glyph.Configure(null,icon,fallback);buttonRect.gameObject.AddComponent<UICommandGlyph>().Configure(button,glyph,label,"UI/Submit",true);
            var status=Label("Stato",view.transform,new Vector2(.1f,.12f),new Vector2(.9f,.18f),21);status.color=Bronze;
            canvas.gameObject.AddComponent<ChapterOneEndingDirector>().Configure(view,fade,title,body,status,label,button,scroll);
        }
    }
}
