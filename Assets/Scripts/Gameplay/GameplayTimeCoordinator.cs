using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    public static class GameplayTimeCoordinator
    {
        private static readonly HashSet<Object> PauseOwners = new HashSet<Object>();
        private static float baseTimeScale = 1f;

        public static bool IsPaused
        {
            get
            {
                PruneDestroyedOwners();
                return PauseOwners.Count > 0;
            }
        }

        public static float BaseTimeScale => baseTimeScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            PauseOwners.Clear();
            baseTimeScale = 1f;
        }

        public static void Pause(Object owner)
        {
            if (owner == null)
            {
                return;
            }

            PruneDestroyedOwners();
            if (PauseOwners.Count == 0)
            {
                baseTimeScale = Time.timeScale;
            }

            PauseOwners.Add(owner);
            Time.timeScale = 0f;
        }

        public static void Resume(Object owner)
        {
            if (owner != null)
            {
                PauseOwners.Remove(owner);
            }

            PruneDestroyedOwners();
            Time.timeScale = PauseOwners.Count > 0 ? 0f : baseTimeScale;
        }

        public static void SetBaseTimeScale(float value)
        {
            baseTimeScale = Mathf.Clamp(value, 0f, 5f);
            Time.timeScale = IsPaused ? 0f : baseTimeScale;
        }

        public static void ResetForSceneLoad(float timeScale = 1f)
        {
            PauseOwners.Clear();
            baseTimeScale = Mathf.Clamp(timeScale, 0f, 5f);
            Time.timeScale = baseTimeScale;
        }

        private static void PruneDestroyedOwners()
        {
            PauseOwners.RemoveWhere(owner => owner == null);
        }
    }
}
