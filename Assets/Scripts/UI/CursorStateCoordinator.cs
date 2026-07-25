using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.UI
{
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class CursorStateCoordinator : MonoBehaviour
    {
        private static readonly HashSet<Object> VisibleOwners = new HashSet<Object>();
        private static readonly HashSet<Object> HiddenOwners = new HashSet<Object>();

        private static CursorStateCoordinator instance;
        private static bool applicationHasFocus = true;
        private static bool applicationIsPaused;

        public static bool ShouldShowCursor
        {
            get
            {
                PruneDestroyedOwners();
                return HiddenOwners.Count == 0 && VisibleOwners.Count > 0;
            }
        }

        public static bool IsHiddenForced
        {
            get
            {
                PruneDestroyedOwners();
                return HiddenOwners.Count > 0;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            VisibleOwners.Clear();
            HiddenOwners.Clear();
            instance = null;
            applicationHasFocus = true;
            applicationIsPaused = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
            ApplyState();
        }

        public static void RequestVisible(Object owner)
        {
            if (owner == null)
            {
                return;
            }

            EnsureInstance();
            HiddenOwners.Remove(owner);
            VisibleOwners.Add(owner);
            ApplyState();
        }

        public static void RequestHidden(Object owner)
        {
            if (owner == null)
            {
                return;
            }

            EnsureInstance();
            VisibleOwners.Remove(owner);
            HiddenOwners.Add(owner);
            ApplyState();
        }

        public static void Release(Object owner)
        {
            if (owner == null)
            {
                return;
            }

            VisibleOwners.Remove(owner);
            HiddenOwners.Remove(owner);
            ApplyState();
        }

        public static void Refresh()
        {
            EnsureInstance();
            ApplyState();
        }

        private static void EnsureInstance()
        {
            if (instance != null || !Application.isPlaying)
            {
                return;
            }

            instance = FindFirstObjectByType<CursorStateCoordinator>(FindObjectsInactive.Include);
            if (instance != null)
            {
                return;
            }

            var root = new GameObject("Cursor State Coordinator");
            instance = root.AddComponent<CursorStateCoordinator>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            ApplyState();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            applicationHasFocus = hasFocus;
            ApplyState();
        }

        private void OnApplicationPause(bool isPaused)
        {
            applicationIsPaused = isPaused;
            ApplyState();
        }

        private void LateUpdate()
        {
            if (PruneDestroyedOwners())
            {
                ApplyState();
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private static void ApplyState()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            PruneDestroyedOwners();
            if (!Application.isBatchMode && (!applicationHasFocus || applicationIsPaused))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            if (HiddenOwners.Count == 0 && VisibleOwners.Count > 0)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }

        private static bool PruneDestroyedOwners()
        {
            int removedVisibleOwners = VisibleOwners.RemoveWhere(owner => owner == null);
            int removedHiddenOwners = HiddenOwners.RemoveWhere(owner => owner == null);
            return removedVisibleOwners > 0 || removedHiddenOwners > 0;
        }
    }
}
