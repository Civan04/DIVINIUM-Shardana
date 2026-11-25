using System;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Puzzles;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [Serializable]
    public sealed class MovingMechanismPart
    {
        public Transform transform;
        public Vector3 closedPosition;
        public Vector3 openPosition;
        [Min(0f)] public float delay;
        public Collider blocker;
    }

    // Presentation only: the saved interaction owns the result, never the animation.
    public sealed class WorldMechanismPresentation : MonoBehaviour
    {
        [SerializeField] private StoryConditionSet openConditions = new StoryConditionSet();
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private MovingMechanismPart[] parts = Array.Empty<MovingMechanismPart>();
        [SerializeField] private GameObject[] closedVisuals = Array.Empty<GameObject>();
        [SerializeField] private GameObject[] openVisuals = Array.Empty<GameObject>();
        [SerializeField] private PuzzleStateSaveComponent puzzleState;
        [SerializeField, Min(0.05f)] private float duration = 0.65f;
        [SerializeField] private bool blockGameplayDuringAnimation;
        [SerializeField] private bool hideOpenVisualsWhenIdle;
        private GameSaveSession blockedSession;
        private bool ownsPause;
        private bool initialized;
        private bool open;
        private float elapsed;
        private bool notifyOpening;
        public bool IsAnimating { get; private set; }
        public System.Collections.Generic.IEnumerable<MeshFilter> AbilityMeshes
        {
            get
            {
                foreach (var part in parts)
                    if (part?.transform != null)
                        foreach (var mesh in part.transform.GetComponentsInChildren<MeshFilter>())
                            if (mesh.sharedMesh != null && mesh.gameObject.layer != AbyssalVisionEffect.OutlineLayer) yield return mesh;
            }
        }
        public event Action OpeningCompleted;

        public void Configure(StoryConditionSet conditions, ExplorationStateSaveComponent owner,
            MovingMechanismPart[] movingParts, float seconds = 0.65f, GameObject[] visibleWhenClosed = null,
            GameObject[] visibleWhenOpen = null, PuzzleStateSaveComponent legacyOwner = null,
            bool blockDuringAnimation = false, bool transientOpenVisuals = false)
        {
            if (state != null) state.Changed -= Refresh;
            if (puzzleState != null) puzzleState.Changed -= Refresh;
            openConditions = conditions; state = owner; parts = movingParts; duration = Mathf.Max(0.05f, seconds);
            ReleaseAnimationBlock();
            blockGameplayDuringAnimation = blockDuringAnimation;
            hideOpenVisualsWhenIdle = transientOpenVisuals;
            closedVisuals = visibleWhenClosed ?? Array.Empty<GameObject>();
            openVisuals = visibleWhenOpen ?? Array.Empty<GameObject>(); puzzleState = legacyOwner;
            initialized = false;
            notifyOpening = false;
            if (isActiveAndEnabled && state != null) state.Changed += Refresh;
            if (isActiveAndEnabled && puzzleState != null) puzzleState.Changed += Refresh;
            Refresh();
        }

        private void OnEnable()
        {
            if (state != null) state.Changed += Refresh;
            if (puzzleState != null) puzzleState.Changed += Refresh;
            initialized = false;
            notifyOpening = false;
            Refresh();
        }
        private void OnDisable()
        {
            if (state != null) state.Changed -= Refresh;
            if (puzzleState != null) puzzleState.Changed -= Refresh;
            notifyOpening = false;
            if (initialized) Apply(true);
            IsAnimating = false;
            notifyOpening = false;
            ReleaseAnimationBlock();
        }

        private void Refresh()
        {
            bool desired = StoryConditionEvaluator.Evaluate(openConditions, StoryConditionContext.ResolveScene());
            if (!GameSaveSession.IsGameplayReady || GameSaveSession.IsRestoring) notifyOpening = false;
            else notifyOpening |= initialized && desired && !open;
            if (!initialized || GameSaveSession.IsRestoring || !desired || GameSettingsStore.ReduceMotion)
            {
                open = desired; initialized = true; IsAnimating = false;
                Apply(true);
            }
            else if (desired != open)
            {
                open = desired; elapsed = 0f; IsAnimating = true;
                if (blockGameplayDuringAnimation)
                {
                    blockedSession = FindFirstObjectByType<GameSaveSession>();
                    blockedSession?.SuspendSaving(this);
                    GameplayTimeCoordinator.Pause(this);
                    ownsPause = true;
                }
                if (parts.Length == 0) Apply(true);
            }
        }

        private void Update()
        {
            if (!IsAnimating) return;
            elapsed += Time.unscaledDeltaTime;
            Apply(GameSettingsStore.ReduceMotion);
        }

        private void Apply(bool snap)
        {
            foreach (var visual in closedVisuals) if (visual != null) visual.SetActive(!open);
            bool moving = false;
            foreach (var part in parts)
            {
                if (part?.transform == null) continue;
                float t = !open ? 0f : snap ? 1f : Mathf.Clamp01((elapsed - part.delay) / duration);
                part.transform.localPosition = Vector3.Lerp(part.closedPosition, part.openPosition, Mathf.SmoothStep(0f, 1f, t));
                if (part.blocker != null) part.blocker.enabled = !open || t < 1f;
                moving |= open && t < 1f;
            }
            IsAnimating = moving;
            foreach (var visual in openVisuals) if (visual != null) visual.SetActive(open && (!hideOpenVisualsWhenIdle || moving));
            if (!moving)
            {
                ReleaseAnimationBlock();
                bool completed = notifyOpening && open;
                notifyOpening = false;
                if (completed) OpeningCompleted?.Invoke();
            }
        }

        private void ReleaseAnimationBlock()
        {
            blockedSession?.ResumeSaving(this);
            blockedSession = null;
            if (ownsPause) GameplayTimeCoordinator.Resume(this);
            ownsPause = false;
        }
    }
}
