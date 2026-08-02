using System;
using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class PartyCommentTrigger : MonoBehaviour
    {
        [SerializeField] private string commentId;
        [SerializeField] private LocalizedWorldText speakerName =
            new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText commentText =
            new LocalizedWorldText();
        [SerializeField] private bool playOnce = true;
        [SerializeField] private string requiredPartyMemberId;
        [SerializeField] private List<string> requiredProgressFlags =
            new List<string>();
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private PartyRosterComponent party;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private InteractionPromptView promptView;
        [SerializeField, Min(0.5f)] private float duration = 4.5f;

        public string CommentId => commentId;
        public bool PlayOnce => playOnce;
        public string RequiredPartyMemberId => requiredPartyMemberId;
        public IReadOnlyList<string> RequiredProgressFlags =>
            requiredProgressFlags;
        public bool HasBeenHeard =>
            ResolveState()?.HasPartyCommentBeenHeard(commentId) == true;
        public event Action Presented;

        public void Configure(
            string configuredCommentId,
            LocalizedWorldText configuredSpeakerName,
            LocalizedWorldText configuredCommentText,
            bool configuredPlayOnce,
            string configuredRequiredPartyMemberId,
            IReadOnlyList<string> configuredRequiredProgressFlags,
            ExplorationStateSaveComponent configuredState,
            PartyRosterComponent configuredParty,
            GameProgressSaveComponent configuredProgress,
            InteractionPromptView configuredPromptView,
            float configuredDuration = 4.5f)
        {
            commentId = NormalizeId(configuredCommentId);
            speakerName = configuredSpeakerName ??
                new LocalizedWorldText();
            commentText = configuredCommentText ??
                new LocalizedWorldText();
            playOnce = configuredPlayOnce;
            requiredPartyMemberId = NormalizeId(
                configuredRequiredPartyMemberId);
            requiredProgressFlags =
                configuredRequiredProgressFlags != null
                    ? new List<string>(
                        configuredRequiredProgressFlags)
                    : new List<string>();
            state = configuredState;
            party = configuredParty;
            progress = configuredProgress;
            promptView = configuredPromptView;
            duration = Mathf.Max(0.5f, configuredDuration);
            NormalizeRequirements();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other != null &&
                other.GetComponentInParent<PlayerInputReader>() != null)
            {
                TryPresent(other.gameObject);
            }
        }

        public bool CanPresent()
        {
            if (!enabled ||
                !gameObject.activeInHierarchy ||
                !PlayerInputReader.CanReadGameplayInput ||
                string.IsNullOrWhiteSpace(commentId) ||
                ResolvePromptView() == null ||
                (playOnce &&
                 (ResolveState() == null || HasBeenHeard)))
            {
                return false;
            }
            if (!IsRequiredPartyMemberActive())
            {
                return false;
            }

            GameProgressSaveComponent resolvedProgress =
                ResolveProgress();
            for (int i = 0; i < requiredProgressFlags.Count; i++)
            {
                if (resolvedProgress == null ||
                    !resolvedProgress.HasFlag(
                        requiredProgressFlags[i]))
                {
                    return false;
                }
            }
            return true;
        }

        public bool TryPresent(GameObject interactor = null)
        {
            if (!CanPresent())
            {
                return false;
            }
            if (playOnce &&
                ResolveState()?.MarkPartyCommentHeard(commentId) != true)
            {
                return false;
            }

            ResolvePromptView().ShowMessage(
                BuildFormattedComment(),
                duration);
            Presented?.Invoke();
            return true;
        }

        public string BuildFormattedComment()
        {
            return ExplorationLocalization.Get(
                "party_comment.format",
                "{0}: {1}",
                "{0}: {1}",
                speakerName?.Resolve() ?? string.Empty,
                commentText?.Resolve() ?? string.Empty);
        }

        private bool IsRequiredPartyMemberActive()
        {
            if (string.IsNullOrEmpty(requiredPartyMemberId))
            {
                return true;
            }
            PartyRosterComponent resolvedParty = ResolveParty();
            PartyMemberSaveData member =
                resolvedParty?.FindMember(requiredPartyMemberId);
            if (member == null || !member.isAvailable)
            {
                return false;
            }
            for (int i = 0;
                 i < resolvedParty.ActiveCharacterIds.Count;
                 i++)
            {
                if (string.Equals(
                        resolvedParty.ActiveCharacterIds[i],
                        requiredPartyMemberId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private ExplorationStateSaveComponent ResolveState()
        {
            if (state == null)
            {
                state = FindFirstObjectByType<
                    ExplorationStateSaveComponent>(
                        FindObjectsInactive.Include);
            }
            return state;
        }

        private PartyRosterComponent ResolveParty()
        {
            if (party == null)
            {
                party = FindFirstObjectByType<
                    PartyRosterComponent>(
                        FindObjectsInactive.Include);
            }
            return party;
        }

        private GameProgressSaveComponent ResolveProgress()
        {
            if (progress == null)
            {
                progress = FindFirstObjectByType<
                    GameProgressSaveComponent>(
                        FindObjectsInactive.Include);
            }
            return progress;
        }

        private InteractionPromptView ResolvePromptView()
        {
            if (promptView == null)
            {
                promptView = FindFirstObjectByType<
                    InteractionPromptView>(
                        FindObjectsInactive.Include);
            }
            return promptView;
        }

        private void NormalizeRequirements()
        {
            requiredProgressFlags ??= new List<string>();
            for (int i = requiredProgressFlags.Count - 1;
                 i >= 0;
                 i--)
            {
                string normalized =
                    requiredProgressFlags[i]?.Trim();
                if (string.IsNullOrEmpty(normalized))
                {
                    requiredProgressFlags.RemoveAt(i);
                }
                else
                {
                    requiredProgressFlags[i] = normalized;
                }
            }
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            commentId = NormalizeId(commentId);
            requiredPartyMemberId = NormalizeId(
                requiredPartyMemberId);
            duration = Mathf.Max(0.5f, duration);
            speakerName ??= new LocalizedWorldText();
            commentText ??= new LocalizedWorldText();
            NormalizeRequirements();
        }
    }
}
