using System;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Audio
{
    [DisallowMultipleComponent]
    public sealed class WorldAmbienceAudio : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip loop;
        [SerializeField] private Transform listenerTarget;
        [SerializeField] private Renderer[] waterSurfaces = Array.Empty<Renderer>();
        [SerializeField] private Bounds[] waterRegions = Array.Empty<Bounds>();
        [SerializeField] private Transform waterRegionAnchor;
        [SerializeField] private Vector3 waterRegionReferencePosition;
        [SerializeField] private WorldWaterFlowPresentation flow;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private string stopAfterFlag;
        [SerializeField] private ExplorationStateSaveComponent exploration;
        [SerializeField] private string stopAfterInteraction;
        [SerializeField] private string additionalStopAfterInteraction;
        [SerializeField,Range(0,1)] private float drainedVolumeMultiplier;
        [SerializeField, Range(0, 1)] private float quietVolume = .04f;
        [SerializeField, Range(0, 1)] private float flowingVolume = .12f;
        [SerializeField, Range(0, 1)] private float dialogueMultiplier = .6f;
        [SerializeField] private bool playDuringNarrative;
        [SerializeField] private bool daylightOnly;
        [SerializeField] private Vector2 repeatDelay;
        private float nextCall;
        private WorldEnvironmentController environment;
        [SerializeField] private bool distanceFade;
        public AudioSource Source => source;
        public float TargetVolume { get; private set; }
        private bool loopRequested;

        public void Configure(AudioSource output, AudioClip ambience, Transform target,
            Renderer[] surfaces, WorldWaterFlowPresentation current, GameProgressSaveComponent flags,
            string completedFlag, float quiet, float flowing, float dialogueScale)
        {
            source = output; loop = ambience; listenerTarget = target;
            loopRequested = false;
            waterSurfaces = surfaces ?? Array.Empty<Renderer>(); waterRegions = Array.Empty<Bounds>(); flow = current;
            waterRegionAnchor = null; waterRegionReferencePosition = Vector3.zero;
            progress = flags; stopAfterFlag = completedFlag;
            quietVolume = quiet; flowingVolume = flowing; dialogueMultiplier = dialogueScale;
        }

        public void ConfigureDrain(ExplorationStateSaveComponent state, string interactionId, string additionalInteractionId = null,float residualVolume = 0)
        { exploration = state; stopAfterInteraction = interactionId; additionalStopAfterInteraction = additionalInteractionId; drainedVolumeMultiplier=Mathf.Clamp01(residualVolume); }
        public void ConfigureWaterRegions(Bounds[] regions,Transform movingAnchor=null)
        {waterRegions=regions??Array.Empty<Bounds>();waterRegionAnchor=movingAnchor;waterRegionReferencePosition=movingAnchor!=null?movingAnchor.position:Vector3.zero;}
        public void ConfigureExterior(bool narrative, bool daylight = false, Vector2 calls = default, bool fadeByDistance = false)
        { playDuringNarrative = narrative; daylightOnly = daylight; repeatDelay = calls; distanceFade = fadeByDistance; nextCall = Time.unscaledTime + 6; }

        private void LateUpdate()
        {
            if (source == null) return;
            bool audible = loop != null && !AudioListener.pause && GameSaveSession.IsGameplayReady && !GameSaveSession.IsRestoring &&
                !LoadingScreen.IsLoading && !CombatController.IsCombatActive && !GameOverController.IsOpen &&
                (playDuringNarrative || !NarrativeSlideshowController.IsPlaying) && !ChapterOneEndingDirector.IsOpen &&
                (progress == null || string.IsNullOrEmpty(stopAfterFlag) || !progress.HasFlag(stopAfterFlag));
            if (daylightOnly)
            {
                if (environment == null) environment = FindFirstObjectByType<WorldEnvironmentController>();
                audible &= environment != null && environment.CurrentPhase != TimeOfDayPhase.Night && environment.CurrentPhase != TimeOfDayPhase.Sunset;
            }
            bool drained=exploration!=null&&
                ((!string.IsNullOrEmpty(stopAfterInteraction)&&exploration.IsInteractionCompleted(stopAfterInteraction))||
                 (!string.IsNullOrEmpty(additionalStopAfterInteraction)&&exploration.IsInteractionCompleted(additionalStopAfterInteraction)));
            audible&=!drained||drainedVolumeMultiplier>0;
            float proximity = 1;
            if(audible && waterRegions.Length>0)
            {
                float closest=float.PositiveInfinity;
                var offset=waterRegionAnchor!=null?waterRegionAnchor.position-waterRegionReferencePosition:Vector3.zero;
                if(listenerTarget!=null)foreach(var region in waterRegions){var moved=new Bounds(region.center+offset,region.size);var point=moved.ClosestPoint(listenerTarget.position);float distance=(point-listenerTarget.position).sqrMagnitude;if(distance<closest){closest=distance;source.transform.position=point;}}
                audible=closest<source.maxDistance*source.maxDistance;
                if (distanceFade) proximity = Mathf.SmoothStep(0, 1, 1 - Mathf.Sqrt(closest) / Mathf.Max(.1f, source.maxDistance));
            }
            else if (audible && waterSurfaces.Length > 0)
            {
                float closest = float.PositiveInfinity;
                foreach (var surface in waterSurfaces)
                {
                    if (surface == null || !surface.enabled || !surface.gameObject.activeInHierarchy || listenerTarget == null) continue;
                    Vector3 p = surface.bounds.ClosestPoint(listenerTarget.position);
                    float distance = (p - listenerTarget.position).sqrMagnitude;
                    if (distance >= closest) continue;
                    closest = distance; source.transform.position = p;
                }
                audible = closest < source.maxDistance * source.maxDistance;
            }
            float motion = flow == null ? 0 : Mathf.Clamp01(Mathf.Abs(flow.CurrentSpeed) / .035f);
            TargetVolume = audible ? proximity * Mathf.Lerp(quietVolume, flowingVolume, motion) * (drained?drainedVolumeMultiplier:1f) *
                (DialogueController.IsDialogueActive ? dialogueMultiplier : 1f) : 0;
            if (repeatDelay.y > 0)
            {
                if (audible && Time.unscaledTime >= nextCall && !source.isPlaying)
                { source.clip = loop; source.loop = false; source.Play(); nextCall = Time.unscaledTime + loop.length + UnityEngine.Random.Range(repeatDelay.x, repeatDelay.y); }
            }
            else if (audible && !loopRequested)
            {
                source.clip = loop; source.loop = true; source.volume = 0; source.Play();
                loopRequested = true;
            }
            source.volume = Mathf.MoveTowards(source.volume, TargetVolume, Time.unscaledDeltaTime * .35f);
            if (!audible && source.volume < .0001f) { source.Stop(); loopRequested = false; }
        }

        private void OnEnable() { loopRequested=false; nextCall = Time.unscaledTime + UnityEngine.Random.Range(6f,12f); AudioSettings.OnAudioConfigurationChanged+=AudioConfigurationChanged; }
        private void AudioConfigurationChanged(bool deviceWasChanged) { if(source!=null)source.Stop();loopRequested=false; }

        private void OnDisable()
        { AudioSettings.OnAudioConfigurationChanged-=AudioConfigurationChanged;loopRequested=false;TargetVolume = 0; if (source != null) { source.Stop(); source.volume = 0; } }
    }
}
