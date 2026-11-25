using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class VeinsSurfaceLightingChecks
    {
        private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        public static void AuditInIsolatedProject()
        {
            try{
                Require(Application.isBatchMode&&Application.companyName=="Divinium Save Verification","Use the isolated verification project.");
                EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);VeinsApprovedLayoutChecks.AuditGeometry();EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }

        internal static void AuditCurrentScene()
        {
            var layout=VeinsApprovedLayoutBuilder.ReadLayout();Require(layout.surfaceRevision==2,"Hydraulic surface refinement manifest is missing.");
            var grid=layout.ground.ToDictionary(t=>Mathf.RoundToInt(t.x*4)+","+Mathf.RoundToInt(t.y*4));
            var errors=new List<string>();int wetWalls=0,beds=0;bool backfaces=Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces=false;Physics.SyncTransforms();
            try{
                foreach(var tile in layout.ground.Where((t,i)=>!string.IsNullOrEmpty(t.water)&&i%12==0)){
                    // This bed is intentionally covered by G's solid submerged staircase.
                    if(tile.x>=94&&tile.x<96&&tile.y>=158&&tile.y<162)continue;
                    var p=VeinsApprovedLayoutBuilder.At(tile.x+.125f,tile.y+.125f,tile.bed);
                    if(!Physics.RaycastAll(p+Vector3.up*.45f,Vector3.down,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>h.collider is MeshCollider&&h.normal.y>.4f&&Mathf.Abs(h.point.y-p.y)<.15f)&&errors.Count<10)errors.Add("Bed "+tile.x+","+tile.y);
                    beds++;
                }
                foreach(var tile in layout.ground.Where(t=>!string.IsNullOrEmpty(t.water)&&t.floor-t.bed>.2f)){
                    int i=Mathf.RoundToInt(tile.x*4),j=Mathf.RoundToInt(tile.y*4);
                    foreach(var step in new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left}){
                        if(grid.TryGetValue((i+step.x)+","+(j+step.y),out var next)&&!string.IsNullOrEmpty(next.water))continue;
                        float top=next!=null?Mathf.Min(next.floor,tile.floor):tile.floor;
                        foreach(float level in new[]{tile.bed+.12f,(tile.bed+top)/2,top-.12f}){
                            if(next!=null&&!string.IsNullOrEmpty(next.covered)&&level<next.floor-.31f)continue;
                            if(step==Vector2Int.right&&tile.x>=104.75f&&tile.x<105&&tile.y>=113&&tile.y<115&&level<tile.floor-.36f)continue;
                            var origin=VeinsApprovedLayoutBuilder.At(tile.x+.125f,tile.y+.125f,level);var direction=new Vector3(step.x,0,-step.y);
                            if(!Physics.RaycastAll(origin,direction,.23f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>h.collider is MeshCollider&&Vector3.Dot(h.normal,-direction)>.75f)&&errors.Count<10)errors.Add("Wet wall "+tile.x+","+tile.y+" level="+level+" side="+step);
                            wetWalls++;
                        }
                    }
                }
            }finally{Physics.queriesHitBackfaces=backfaces;}
            Require(errors.Count==0,"Missing inward basin surface: "+string.Join("; ",errors));

            foreach(var corner in new[]{new Vector2(132,100),new Vector2(78,162),new Vector2(132,138)})
                foreach(float dx in new[]{-.75f,-.25f,.25f,.75f})foreach(float dy in new[]{-.75f,-.25f,.25f,.75f}){
                    string key=Mathf.FloorToInt((corner.x+dx)*4)+","+Mathf.FloorToInt((corner.y+dy)*4);
                    Require(grid.TryGetValue(key,out var tile)&&!string.IsNullOrEmpty(tile.water),"Dry grey corner inside the channel: "+key);
                }
            Require(!layout.ground.Any(t=>t.x>=105&&t.x<108&&t.y>=113&&t.y<115),"The F exterior appendage is still present.");
            Require(!layout.water.SelectMany(z=>z.tiles).Any(t=>t.y<20),"A free water surface must not sit above the submerged R tunnel roofs.");
            foreach(var bank in new[]{new Vector2(133.75f,99.5f),new Vector2(76.25f,162.5f)}){
                string key=Mathf.FloorToInt(bank.x*4)+","+Mathf.FloorToInt(bank.y*4);
                Require(grid.TryGetValue(key,out var tile)&&string.IsNullOrEmpty(tile.water),"Legacy corner relocation must land on a dry bank.");
            }

            // Every authored floor cell belongs to the connected dungeon envelope.
            var visited=new HashSet<string>();var queue=new Queue<string>();string first=grid.Keys.First();visited.Add(first);queue.Enqueue(first);
            while(queue.Count>0){var key=queue.Dequeue();var tile=grid[key];int i=Mathf.RoundToInt(tile.x*4),j=Mathf.RoundToInt(tile.y*4);
                foreach(var step in new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left}){string neighbor=(i+step.x)+","+(j+step.y);if(grid.ContainsKey(neighbor)&&visited.Add(neighbor))queue.Enqueue(neighbor);}}
            Require(visited.Count==grid.Count,"Disconnected architectural floor island.");

            var world=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name==VeinsApprovedLayoutBuilder.RootName);
            var lighting=world.Find("Luci artificiali coerenti");var fixtures=lighting.Cast<Transform>().Where(t=>t.name=="VeinsLamp").ToArray();
            Require(fixtures.Length>=45&&fixtures.Length<=100,"Unexpected fixture budget: "+fixtures.Length);
            foreach(var fixture in fixtures){
                var inward=fixture.forward;var origin=fixture.position+inward*.35f+Vector3.up*.35f;
                Require(Physics.RaycastAll(origin,-inward,.55f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>h.collider is MeshCollider&&Vector3.Dot(h.normal,inward)>.8f),"Floating or incorrectly oriented wall sconce: "+fixture.position);
                var flame=fixture.GetComponentInChildren<WorldFlamePresentation>();Require(flame!=null,"Missing flame.");
                var flameRoot=fixture.Find("LowPolyFlame");
                Require(flameRoot!=null&&Vector3.Distance(flameRoot.localPosition,new Vector3(0,.49f,.31f))<.01f,"Flame is not seated in its cup.");
            }
            var lights=lighting.GetComponentsInChildren<Light>(true);Require(lights.Count(l=>l.name=="Alba oltre la bocca")==3,"Dawn exit cues changed.");
            AuditDawnAndCollectors(lighting);
            Require(lights.Count(l=>l.shadows!=LightShadows.None)==1,"Point shadow budget changed.");
            foreach(var r in layout.plan.rooms.Where(r=>new[]{"D","N","Q"}.Contains(r.id))){int count=fixtures.Count(f=>{float x=f.position.x+45.5f,y=133.5f-f.position.z;return x>=r.box[0]-.2f&&x<=r.box[0]+r.box[2]+.2f&&y>=r.box[1]-.2f&&y<=r.box[1]+r.box[3]+.2f;});Require(count>=4,"Insufficient light coverage in "+r.id);}
            var stage=new SerializedObject(Object.FindFirstObjectByType<CombatWorldStage>()).FindProperty("explorationVisuals");
            var hidden=Enumerable.Range(0,stage.arraySize).Select(i=>stage.GetArrayElementAtIndex(i).objectReferenceValue).ToHashSet();
            Require(world.GetComponentsInChildren<Renderer>(true).All(r=>hidden.Contains(r)),"An added exploration renderer will leak into combat.");
            Debug.Log("VEINS SURFACE AUDIT PASS: "+beds+" flooded-bed rays, "+wetWalls+" inward bank/basin rays at three heights, square elbows, F flush, connected envelope, "+fixtures.Length+" anchored sconces and preserved dawn/shadow/combat visibility contracts.");
        }

        private static void AuditDawnAndCollectors(Transform lighting)
        {
            var skies=lighting.Cast<Transform>().Where(t=>t.name=="Chiarore d'alba").ToArray();
            Require(skies.Length==3,"Each original mouth needs its own fitted light surface.");
            foreach(var aperture in skies){var sky=aperture.GetComponent<MeshRenderer>();
                Require(sky!=null&&aperture.GetComponent<Collider>()==null,"The aperture light must not block the exit.");
                Require(sky.bounds.min.y< -9.3f&&sky.bounds.max.y> -4&&sky.bounds.size.x>=3.7f-.01f,"The light does not cover the full opening, including its upper edge.");
                Require(Mathf.Abs(aperture.position.z-119.9f)<.01f,"Do not extend or recess the original mouths.");
            }
            Require(!lighting.Cast<Transform>().Any(t=>t.name.StartsWith("Soglia alba R")),"The rejected tunnel extensions must not be rebuilt.");
            var bands=lighting.Cast<Transform>().Where(t=>t.name.StartsWith("Incisioni luminose")).ToArray();
            Require(bands.Length==9,"Expected one luminous inlay on each of I/N's nine collectors.");
            foreach(var band in bands){
                Require(band.GetComponentsInChildren<Collider>().Length==0,"Collector inlays must not alter collision or interaction.");
                var mesh=band.GetComponentInChildren<MeshFilter>().sharedMesh;
                Require(Mathf.Abs(mesh.bounds.size.y-.69f)<.01f&&Mathf.Abs(mesh.bounds.size.x-1.632f)<.01f,"The native two-band profile no longer fits its collector.");
                var light=band.GetComponentInChildren<Light>();
                Require(light!=null&&light.shadows==LightShadows.None&&light.range<=3&&light.intensity<=1,"Collector accents exceed their local light budget.");
                foreach(var renderer in band.GetComponentsInChildren<MeshRenderer>())Require(renderer.sharedMaterial.IsKeywordEnabled("_EMISSION")&&renderer.sharedMaterial.GetFloat("_Surface")==0,"Collector inlay must be opaque and emissive.");
            }
            Debug.Log("VEINS DAWN/COLLECTOR AUDIT PASS: three fitted aperture lights, no tunnel extensions, nine unchanged collector inlays, no new collision or shadow sources.");
        }
    }
}
