using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.Audio
{
    [DisallowMultipleComponent]
    public sealed class WorldFootstepAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] clips = System.Array.Empty<AudioClip>();
        [SerializeField, Min(.1f)] private float stepDistance = .95f;
        [SerializeField] private StoryActorApproach scriptedApproach;
        private Vector3 previous;
        private float distance;
        private float lastStep;
        private int nextClip;
        private CompanionFollower follower;
        private bool initialized;
        public AudioSource Source => source;
        public StoryActorApproach ScriptedApproach => scriptedApproach;
        public int StepsPlayed { get; private set; }

        public void Configure(AudioSource output, AudioClip[] variants)
        { source = output; clips = variants ?? System.Array.Empty<AudioClip>(); }
        public void ConfigureApproach(StoryActorApproach approach) => scriptedApproach = approach;

        private void OnEnable()
        {
            previous = transform.position;
            distance = 0;
            lastStep = float.NegativeInfinity;
            follower = GetComponent<CompanionFollower>();
            initialized = false;
        }

        private void LateUpdate()
        {
            var position = transform.position;
            float travel = Vector2.Distance(new Vector2(previous.x, previous.z), new Vector2(position.x, position.z));
            previous = position;
            if (!GameSaveSession.IsGameplayReady || GameSaveSession.IsRestoring)
            { initialized = false; distance = 0; return; }
            if (!initialized)
            { initialized = true; distance = 0; return; }
            bool walking = PlayerInputReader.CanReadGameplayInput || follower != null && follower.IsPerformingAction ||
                scriptedApproach != null && scriptedApproach.IsApproaching && scriptedApproach.Actor == transform;
            // Placement, recovery and restoration are not footsteps, even when they move the actor.
            if (!walking || CombatController.IsCombatActive || travel < .0001f ||
                travel > 2f || travel > 18f * Mathf.Max(Time.unscaledDeltaTime, .001f))
            { distance = 0; return; }
            distance += travel;
            if (distance < stepDistance || Time.unscaledTime - lastStep < .2f || source == null || clips.Length == 0) return;
            distance %= stepDistance;
            lastStep = Time.unscaledTime;
            var clip = clips[nextClip++ % clips.Length];
            if (clip == null) return;
            source.PlayOneShot(clip);
            StepsPlayed++;
        }

        private void OnDisable()
        { distance = 0; if (source != null) source.Stop(); }
    }
}
