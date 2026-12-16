using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class ChapterOneAlphaBuild
    {
        [Serializable] private sealed class Report
        {
            public string result, output, unity, platform; public string[] scenes; public ulong bytes;
            public int errors, warnings; public double seconds;
        }
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Linux x86_64", "Linux", "DIVINIUM_Shardana.x86_64");
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Windows x86_64", "Windows", "DIVINIUM_Shardana.exe");

        private static void Build(BuildTarget target, string platform, string directorySuffix, string executable)
        {
            if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build from batch mode outside Play Mode.");
            string company=PlayerSettings.companyName,product=PlayerSettings.productName;
            string audioPath="ProjectSettings/AudioManager.asset";byte[] audio=File.ReadAllBytes(audioPath);
            int code=1;
            try
            {
                var output=Environment.GetEnvironmentVariable("DIVINIUM_ALPHA_BUILD")??
                    "/home/ivan-pc/DIVINIUM Shardana/Builds/Alpha_C1_"+directorySuffix;
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))
                    throw new InvalidOperationException("Missing Unity build support: "+platform);
                Directory.CreateDirectory(output);
                PlayerSettings.companyName="Divano Studios";PlayerSettings.productName="DIVINIUM Shardana";
                var settings=AssetDatabase.LoadAllAssetsAtPath(audioPath).First();var serialized=new SerializedObject(settings);
                serialized.FindProperty("m_DisableAudio").boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
                var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled&&(s.path=="Assets/Scenes/MainMenu.unity"||
                    s.path.StartsWith("Assets/Scenes/Story/Chapter01/",StringComparison.Ordinal))).Select(s=>s.path).ToArray();
                if(scenes.Length!=6||scenes[0]!="Assets/Scenes/MainMenu.unity")throw new InvalidDataException("Unexpected C1 scene list.");
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,
                    locationPathName=Path.Combine(output,executable),target=target,options=BuildOptions.None});
                var summary=report.summary;Directory.CreateDirectory(ChapterOneAlphaClosureBuilder.Evidence);
                File.WriteAllText(ChapterOneAlphaClosureBuilder.Evidence+"/StandaloneBuild.json",JsonUtility.ToJson(new Report{
                    result=summary.result.ToString(),output=output,unity=Application.unityVersion,platform=platform,scenes=scenes,
                    bytes=summary.totalSize,errors=(int)summary.totalErrors,warnings=(int)summary.totalWarnings,
                    seconds=summary.totalTime.TotalSeconds},true));
                if(summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Standalone build: "+summary.result);
                foreach(var item in new[]{
                    ("Assets/ThirdParty/StylizedTrees/LICENSE.txt","StylizedTrees-MIT.txt"),
                    ("Assets/ThirdParty/InteractiveGrass/LICENSE.txt","InteractiveGrass-CC0.txt"),
                    ("Assets/ThirdParty/InteractiveStylizedWater/LICENSE","InteractiveWater-MIT.txt"),
                    ("Assets/Fonts/Alegreya/OFL.txt","Alegreya-OFL.txt"),
                    ("Assets/Fonts/Alegraya_Sans_SC/OFL.txt","AlegreyaSansSC-OFL.txt"),
                    ("Audio/ChapterOneFinaleR2/FluidR3-LICENSE.txt","FluidR3-MIT.txt"),
                    ("Audio/WorldEffects/ExteriorSources.json","Exterior-Ambience-CC0.json")})
                {
                    Directory.CreateDirectory(Path.Combine(output,"Licenses"));
                    File.Copy(item.Item1,Path.Combine(output,"Licenses",item.Item2),true);
                }
                File.WriteAllText(Path.Combine(output,"README.txt"),
                    "DIVINIUM Shardana - Chapter I alpha\n"+platform+"\n\nRun "+executable+". Keep the executable, _Data folder and shared libraries together.\n"+
                    "Includes Chapter I through Mari Ermi / Sa domu and the departure toward Salinas de Putzu Idu.\nLater chapters and explorable Atlantis are outside this build. Includes the approved C1 NPC and creature sprites; Regolatore accepted for this delivery.\n"+
                    "Keyboard, mouse and controller bindings are available in Settings. Existing credits and attributions are accessible from the menu.\n");
                Debug.Log("C1 STANDALONE BUILD PASSED: "+output);code=0;
            }
            catch(Exception e){Debug.LogException(e);}
            finally
            {
                PlayerSettings.companyName=company;PlayerSettings.productName=product;AssetDatabase.SaveAssets();
                File.WriteAllBytes(audioPath,audio);
            }
            EditorApplication.Exit(code);
        }
    }
}
