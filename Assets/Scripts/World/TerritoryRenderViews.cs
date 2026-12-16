using System;
using UnityEngine;

namespace DiviniumShardana.World
{
    // Reuse visibility data across all landscape chunks, once per rendered frame.
    public static class TerritoryRenderViews
    {
        public const int WorldDetailLayer = 8, MapDetailLayer = 9;
        public sealed class View
        {
            public Camera camera;
            public readonly Plane[] planes = new Plane[6];
        }
        private static Camera[] cameras = new Camera[8];
        private static View[] views = new View[8];
        private static int frame = -1, count;
        public static int Count { get { Refresh(); return count; } }
        public static View Get(int index) { Refresh(); return views[index]; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { frame = -1; count = 0; }
        private static void Refresh()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            if (Camera.allCamerasCount > cameras.Length)
            { Array.Resize(ref cameras, Camera.allCamerasCount); Array.Resize(ref views, cameras.Length); }
            int total = Camera.GetAllCameras(cameras); count = 0;
            for (int i = 0; i < total; i++)
            {
                var camera = cameras[i];
                if (!camera.isActiveAndEnabled || camera.cameraType != CameraType.Game) continue;
                camera.cullingMask = DetailMask(camera.cullingMask, camera.orthographic);
                var view = views[count] ??= new View(); view.camera = camera;
                GeometryUtility.CalculateFrustumPlanes(camera, view.planes); count++;
            }
        }
        public static int DetailMask(int mask, bool map)
        {
            // Separate layers keep instancing compatible with the near/far camera stack.
            int detail = (1 << WorldDetailLayer) | (1 << MapDetailLayer);
            return (mask & ~detail) | ((mask & 1) == 0 ? 0 : 1 << (map ? MapDetailLayer : WorldDetailLayer));
        }
        public static bool Visible(View view, Bounds bounds, int layer, float margin = 0)
        {
            if ((view.camera.cullingMask & (1 << layer)) == 0) return false;
            bounds.Expand(margin * 2);
            return GeometryUtility.TestPlanesAABB(view.planes, bounds);
        }
        public static Bounds TransformBounds(Bounds bounds, Matrix4x4 matrix)
        {
            var x = matrix.MultiplyVector(new Vector3(bounds.extents.x,0,0));
            var y = matrix.MultiplyVector(new Vector3(0,bounds.extents.y,0));
            var z = matrix.MultiplyVector(new Vector3(0,0,bounds.extents.z));
            return new Bounds(matrix.MultiplyPoint3x4(bounds.center), new Vector3(
                Mathf.Abs(x.x)+Mathf.Abs(y.x)+Mathf.Abs(z.x), Mathf.Abs(x.y)+Mathf.Abs(y.y)+Mathf.Abs(z.y), Mathf.Abs(x.z)+Mathf.Abs(y.z)+Mathf.Abs(z.z))*2);
        }
    }
}
