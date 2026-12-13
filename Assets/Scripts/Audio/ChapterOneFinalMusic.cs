using DiviniumShardana.Dialogue;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Audio
{
    [DisallowMultipleComponent]
    public sealed class ChapterOneFinalMusic : MonoBehaviour
    {
        public enum MusicPhase { None, ShoreDialogue, ShoreReveal, Village, Shelter, Credits }
        [SerializeField] private NarrativeMusicPlayer player;
        [SerializeField] private AudioClip shore, village, shelter, credits;
        [SerializeField] private AudioClip shoreIntro, shoreReveal;
        [SerializeField] private bool interior;
        private AudioSource active, outgoing;
        private ChapterOneTerritoryStage stage;
        private ChapterOneEndingDirector ending;
        private NarrativeSlideshowController slideshow;
        private WorldPreparationInteractable preparation;
        private float transitionStarted, outgoingGain;
        private bool transitioning, introSequence;
        private double introEndsAt;
        private const float CrossfadeSeconds = 1.15f;

        public MusicPhase Phase { get; private set; }
        public AudioClip CurrentCue => Clip(Phase);
        public bool HasAssignedCues => shore != null || village != null || shelter != null || credits != null;
        public bool IsPlaying => player != null && (player.IntroSource.isPlaying || player.LoopSource.isPlaying);
        public double DialogueLoopStartsAt => introEndsAt;
        public void Configure(NarrativeMusicPlayer music, AudioClip shoreCue, AudioClip villageCue,
            AudioClip shelterCue, AudioClip creditsCue, bool house)
        { player = music; shore = shoreCue; village = villageCue; shelter = shelterCue; credits = creditsCue; interior = house; }
        public void ConfigureShore(AudioClip introduction, AudioClip reveal)
        { shoreIntro = introduction; shoreReveal = reveal; }

        private void Update()
        {
            if (player == null) return;
            stage ??= FindFirstObjectByType<ChapterOneTerritoryStage>();
            ending ??= FindFirstObjectByType<ChapterOneEndingDirector>();
            preparation ??= interior ? FindFirstObjectByType<WorldPreparationInteractable>() : null;
            slideshow ??= FindFirstObjectByType<NarrativeSlideshowController>();
            bool title = NarrativeSlideshowController.IsPlaying && slideshow?.ActiveSlideshow?.SlideshowId == "gf01_bocche_logo";
            var wanted = SelectPhase(GameSaveSession.IsGameplayReady, LoadingScreen.BlocksScenePresentation,
                ChapterOneEndingDirector.IsOpen, ending != null && ending.IsCommitted, ending != null && ending.IsWaitingForSave,
                interior, preparation != null && preparation.IsPreparedVisually, preparation != null && preparation.IsPreparing,
                stage != null && stage.IsShore, title);
            if (Phase == MusicPhase.ShoreReveal && wanted == MusicPhase.ShoreDialogue)
                wanted = MusicPhase.ShoreReveal;
            if (wanted != Phase) Change(wanted);
            float gain = Gain(Phase, DialogueController.IsDialogueActive);
            if (introSequence)
            {
                float fade = Mathf.Clamp01((Time.unscaledTime - transitionStarted) / 1.4f);
                player.IntroSource.volume = player.LoopSource.volume = gain * fade;
                if (AudioSettings.dspTime >= introEndsAt) introSequence = false;
            }
            else if (transitioning)
            {
                float t = Mathf.SmoothStep(0, 1, (Time.unscaledTime - transitionStarted) / CrossfadeSeconds);
                if (active != null) active.volume = gain * t;
                if (outgoing != null) outgoing.volume = outgoingGain * (1 - t);
                if (t >= 1)
                { Stop(outgoing); outgoing = null; transitioning = false; }
            }
            else if (active != null)
                active.volume = Mathf.MoveTowards(active.volume, gain, Time.unscaledDeltaTime * .3f);
        }

        public static MusicPhase SelectPhase(bool ready, bool loading, bool endingOpen, bool completed, bool saveError,
            bool house, bool prepared, bool preparing, bool shoreStage, bool title)
        {
            if (!ready || loading) return MusicPhase.None;
            if (endingOpen) return completed || saveError ? MusicPhase.None : MusicPhase.Credits;
            if (house) return prepared && !preparing ? MusicPhase.Shelter : MusicPhase.None;
            return shoreStage ? title ? MusicPhase.ShoreReveal : MusicPhase.ShoreDialogue : MusicPhase.Village;
        }

        private AudioClip Clip(MusicPhase phase) => phase switch
        {
            MusicPhase.ShoreDialogue => shore, MusicPhase.ShoreReveal => shoreReveal,
            MusicPhase.Village => village, MusicPhase.Shelter => shelter, MusicPhase.Credits => credits, _ => null
        };

        private static float Gain(MusicPhase phase, bool dialogue) => phase switch
        {
            MusicPhase.ShoreDialogue => .52f, MusicPhase.ShoreReveal => .78f,
            MusicPhase.Shelter => dialogue ? .44f : .64f,
            MusicPhase.Village => dialogue ? .46f : .68f, MusicPhase.Credits => .76f, _ => 0
        };

        private void Change(MusicPhase next)
        {
            var first = player.IntroSource; var second = player.LoopSource;
            // A scheduled loop is not yet the audible source while the shore introduction plays.
            var previous = introSequence && AudioSettings.dspTime < introEndsAt ? first :
                first.volume > second.volume && first.clip != null ? first : second.clip != null ? second : null;
            bool wasSilent = previous == null;
            Phase = next; introSequence = false; introEndsAt = 0;
            transitionStarted = Time.unscaledTime;
            if (next == MusicPhase.ShoreDialogue && shoreIntro != null && wasSilent)
            {
                player.StopImmediate();
                Prepare(first, shoreIntro, false); Prepare(second, shore, true);
                double start = AudioSettings.dspTime + .12;
                introEndsAt = start + (double)shoreIntro.samples / shoreIntro.frequency;
                first.PlayScheduled(start); first.SetScheduledEndTime(introEndsAt); second.PlayScheduled(introEndsAt);
                active = second; outgoing = null; transitioning = false; introSequence = true;
                return;
            }
            outgoing = previous; outgoingGain = outgoing != null ? outgoing.volume : 0;
            var target = previous == first ? second : first;
            Stop(target); active = null;
            var clip = Clip(next);
            if (clip != null)
            {
                Prepare(target, clip, next != MusicPhase.ShoreReveal);
                active = target; target.Play();
            }
            transitioning = true;
        }

        private void Prepare(AudioSource source, AudioClip clip, bool loop)
        {
            source.Stop(); source.clip = clip; source.loop = loop; source.volume = 0;
            source.playOnAwake = false; source.spatialBlend = 0; source.ignoreListenerPause = false;
            source.priority = 64; source.outputAudioMixerGroup = player.MusicMixerGroup;
        }
        private static void Stop(AudioSource source)
        { if (source != null) { source.Stop(); source.clip = null; source.volume = 0; } }
        private void OnDisable()
        {
            Phase = MusicPhase.None; introSequence = transitioning = false; introEndsAt = 0;
            active = outgoing = null; player?.StopImmediate();
        }
    }
}
