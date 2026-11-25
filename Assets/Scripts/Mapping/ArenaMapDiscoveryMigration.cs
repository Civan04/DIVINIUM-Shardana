using System;
using System.Linq;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Mapping
{
    public static class ArenaMapDiscoveryMigration
    {
        public const string VersionKey="map.geometry.chapter01_arena.20261121";
        public static Bounds CurrentBounds=>new Bounds(new Vector3(0,0,5.2f),new Vector3(68,8,68));
        public static bool Applies(MapAreaDefinition area)=>area!=null&&area.AreaId=="chapter01_arena"&&area.WorldBounds==CurrentBounds;
        public static bool IsMarked(GameSaveData data)=>data.customData.Any(e=>e?.key==VersionKey&&e.value=="1");
        public static void Mark(GameSaveData data){data.customData.RemoveAll(e=>e?.key==VersionKey);data.customData.Add(new SaveKeyValue{key=VersionKey,value="1"});}
        public static string Remap(string encoded,int resolution,int targetResolution)
        {
            if(string.IsNullOrEmpty(encoded)||resolution<=0||resolution>256||targetResolution<=0||targetResolution>256)return null;
            byte[] source;try{source=Convert.FromBase64String(encoded);}catch(FormatException){return null;}
            if(source.Length*8<resolution*resolution)return null;
            var result=new byte[(targetResolution*targetResolution+7)/8];var bounds=CurrentBounds;
            // Scatter the old cell footprint so narrow explored paths survive the larger map.
            for(int y=0;y<resolution;y++)for(int x=0;x<resolution;x++){
                int i=y*resolution+x;if((source[i>>3]&(1<<(i&7)))==0)continue;
                float minX=(-12+24f*x/resolution-bounds.min.x)/bounds.size.x*targetResolution;
                float maxX=(-12+24f*(x+1)/resolution-bounds.min.x)/bounds.size.x*targetResolution;
                float minY=(-12+24f*y/resolution-bounds.min.z)/bounds.size.z*targetResolution;
                float maxY=(-12+24f*(y+1)/resolution-bounds.min.z)/bounds.size.z*targetResolution;
                for(int row=Mathf.Max(0,Mathf.FloorToInt(minY));row<=Mathf.Min(targetResolution-1,Mathf.CeilToInt(maxY)-1);row++)
                    for(int col=Mathf.Max(0,Mathf.FloorToInt(minX));col<=Mathf.Min(targetResolution-1,Mathf.CeilToInt(maxX)-1);col++){
                        int cell=row*targetResolution+col;result[cell>>3]|=(byte)(1<<(cell&7));
                    }
            }
            return Convert.ToBase64String(result);
        }
    }
}
