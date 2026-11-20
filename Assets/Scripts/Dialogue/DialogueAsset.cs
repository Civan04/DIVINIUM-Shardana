using System;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Dialogue
{
    public enum DialoguePresentationMode
    {
        Standard,
        VisualNovel
    }

    public enum DialogueNodeType
    {
        Line,
        Choice,
        Event,
        End
    }

    public enum DialogueEventExecution
    {
        EveryTime,
        OncePerSave
    }

    public enum DialogueEventType
    {
        Signal,
        UnlockFlag,
        SetVariable,
        GiveItem,
        SetQuestState,
        TrackQuest,
        AddQuestObjectiveProgress,
        RecruitPartyMember,
        SetPartyMemberAvailability,
        BeginStoryDay,
        SetWeatherOverride,
        ClearWeatherOverride,
        BeginStorySequence,
        DiscoverInvestigationClue
    }

    [Serializable]
    public sealed class DialogueEventData
    {
        public string eventId;
        public DialogueEventExecution execution = DialogueEventExecution.OncePerSave;
        public DialogueEventType type;
        public string key;
        public string value;
        [Min(1)] public int amount = 1;
        public QuestSaveState questState = QuestSaveState.Active;
    }

    [Serializable]
    public sealed class DialogueChoiceData
    {
        public LocalizedDialogueText text = new LocalizedDialogueText();
        public DialogueEmotion protagonistEmotion = DialogueEmotion.Neutral;
        public string nextNodeId;
        public List<DialogueEventData> events = new List<DialogueEventData>();
    }

    [Serializable]
    public sealed class DialogueNodeData
    {
        public string nodeId;
        public DialogueNodeType type;
        public DialogueSpeakerProfile speaker;
        public LocalizedDialogueText text = new LocalizedDialogueText();
        public DialogueEmotion speakerEmotion = DialogueEmotion.Neutral;
        public DialogueEmotion protagonistEmotion = DialogueEmotion.Neutral;
        public Sprite backgroundOverride;
        public bool innerThought;
        [Min(0f)] public float autoAdvanceDelay = 2f;
        [Min(0f)] public float minimumAdvanceDelay;
        public string nextNodeId;
        public List<DialogueChoiceData> choices = new List<DialogueChoiceData>();
        public List<DialogueEventData> events = new List<DialogueEventData>();
    }

    [CreateAssetMenu(menuName = "DIVINIUM/Dialogue/Conversation", fileName = "Dialogue")]
    public sealed class DialogueAsset : ScriptableObject
    {
        [SerializeField] private string conversationId;
        [SerializeField] private DialoguePresentationMode presentationMode;
        [SerializeField] private DialogueSpeakerProfile protagonistProfile;
        [SerializeField] private Sprite visualNovelBackground;
        [SerializeField] private bool blackBackdrop;
        [SerializeField, Min(0f)] private float blackFadeDuration = .8f;
        [SerializeField] private string blackRevealNodeId;
        [SerializeField, Min(0f)] private float blackOpeningHoldDuration;
        [SerializeField] private string startNodeId = "start";
        [SerializeField] private List<DialogueNodeData> nodes = new List<DialogueNodeData>();
        [SerializeField] private List<LocalizedDialogueText> completionMessages = new List<LocalizedDialogueText>();

        public string ConversationId => conversationId;
        public DialoguePresentationMode PresentationMode => presentationMode;
        public DialogueSpeakerProfile ProtagonistProfile => protagonistProfile;
        public Sprite VisualNovelBackground => visualNovelBackground;
        public bool BlackBackdrop => blackBackdrop;
        public float BlackFadeDuration => blackFadeDuration;
        public string BlackRevealNodeId => blackRevealNodeId;
        public float BlackOpeningHoldDuration => blackOpeningHoldDuration;
        public void ConfigureBlackBackdrop(bool enabled, float duration = .8f)
        {
            blackBackdrop = enabled; blackFadeDuration = Mathf.Max(0f, duration);
            blackRevealNodeId = null; blackOpeningHoldDuration = 0f;
        }
        public void ConfigureBlackOpening(string revealNodeId, float holdDuration = 2f, float fadeDuration = 1.2f)
        {
            ConfigureBlackBackdrop(true, fadeDuration);
            blackRevealNodeId = revealNodeId;
            blackOpeningHoldDuration = Mathf.Max(0f, holdDuration);
        }
        public string StartNodeId => startNodeId;
        public IReadOnlyList<DialogueNodeData> Nodes => nodes;
        public IReadOnlyList<LocalizedDialogueText> CompletionMessages => completionMessages;

        public void ConfigureCompletionMessages(IReadOnlyList<LocalizedDialogueText> messages)
        {
            completionMessages = messages != null
                ? new List<LocalizedDialogueText>(messages) : new List<LocalizedDialogueText>();
        }

        public DialogueNodeData FindNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                return null;
            }

            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i] != null && nodes[i].nodeId == nodeId)
                {
                    return nodes[i];
                }
            }
            return null;
        }

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(conversationId))
            {
                error = "Conversation ID is empty.";
                return false;
            }
            if (FindNode(startNodeId) == null)
            {
                error = "Start node '" + startNodeId + "' does not exist.";
                return false;
            }
            if (!string.IsNullOrEmpty(blackRevealNodeId) && (!blackBackdrop ||
                FindNode(blackRevealNodeId)?.type != DialogueNodeType.Line || blackRevealNodeId == startNodeId))
            {
                error = "A black opening must reveal at a line after the start node.";
                return false;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var effectIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < nodes.Count; i++)
            {
                DialogueNodeData node = nodes[i];
                if (node == null || string.IsNullOrWhiteSpace(node.nodeId))
                {
                    error = "A dialogue node has no ID.";
                    return false;
                }
                if (!ids.Add(node.nodeId))
                {
                    error = "Duplicate dialogue node ID: " + node.nodeId;
                    return false;
                }
                if (node.type == DialogueNodeType.Choice && (node.choices == null || node.choices.Count < 1 || node.choices.Count > 3))
                {
                    error = "Choice node '" + node.nodeId + "' must contain between one and three choices.";
                    return false;
                }
                if (!ValidateEvents(
                        node.events,
                        "node '" + node.nodeId + "'",
                        effectIds,
                        out error))
                {
                    return false;
                }
            }

            for (int i = 0; i < nodes.Count; i++)
            {
                DialogueNodeData node = nodes[i];
                if (node.type != DialogueNodeType.End && node.type != DialogueNodeType.Choice && !string.IsNullOrEmpty(node.nextNodeId) && FindNode(node.nextNodeId) == null)
                {
                    error = "Node '" + node.nodeId + "' points to missing node '" + node.nextNodeId + "'.";
                    return false;
                }
                if (node.type == DialogueNodeType.Choice)
                {
                    for (int choiceIndex = 0; choiceIndex < node.choices.Count; choiceIndex++)
                    {
                        DialogueChoiceData choice = node.choices[choiceIndex];
                        if (choice == null)
                        {
                            error = "Choice " + (choiceIndex + 1) + " in node '" + node.nodeId + "' is empty.";
                            return false;
                        }
                        if (!ValidateEvents(
                                choice.events,
                                "choice " + (choiceIndex + 1) +
                                " in node '" + node.nodeId + "'",
                                effectIds,
                                out error))
                        {
                            return false;
                        }
                        string target = choice.nextNodeId;
                        if (!string.IsNullOrEmpty(target) && FindNode(target) == null)
                        {
                            error = "Choice " + (choiceIndex + 1) + " in node '" + node.nodeId + "' points to missing node '" + target + "'.";
                            return false;
                        }
                    }
                }
            }

            error = null;
            return true;
        }

        private static bool ValidateEvents(
            IReadOnlyList<DialogueEventData> events,
            string owner,
            HashSet<string> effectIds,
            out string error)
        {
            if (events == null)
            {
                error = null;
                return true;
            }

            for (int i = 0; i < events.Count; i++)
            {
                DialogueEventData dialogueEvent = events[i];
                if (dialogueEvent == null)
                {
                    error = "Dialogue event " + (i + 1) +
                        " on " + owner + " is empty.";
                    return false;
                }

                if (dialogueEvent.execution == DialogueEventExecution.OncePerSave &&
                    dialogueEvent.type != DialogueEventType.Signal && string.IsNullOrWhiteSpace(dialogueEvent.eventId))
                {
                    error = "Persistent dialogue effects require an explicit stable event ID on " + owner + ".";
                    return false;
                }
                if (dialogueEvent.execution == DialogueEventExecution.OncePerSave &&
                    !string.IsNullOrWhiteSpace(dialogueEvent.eventId) && !effectIds.Add(dialogueEvent.eventId))
                {
                    error = "Duplicate persistent dialogue event ID: " + dialogueEvent.eventId;
                    return false;
                }
                if (dialogueEvent.type == DialogueEventType.GiveItem &&
                    dialogueEvent.execution != DialogueEventExecution.OncePerSave)
                {
                    error = "Dialogue item grants must use OncePerSave on " + owner + ".";
                    return false;
                }

                bool requiresKey =
                    dialogueEvent.type != DialogueEventType.Signal &&
                    dialogueEvent.type !=
                        DialogueEventType.ClearWeatherOverride;
                if (requiresKey &&
                    string.IsNullOrWhiteSpace(dialogueEvent.key))
                {
                    error = "Dialogue event " + (i + 1) +
                        " on " + owner + " requires a key.";
                    return false;
                }
                if (dialogueEvent.type ==
                        DialogueEventType.AddQuestObjectiveProgress &&
                    string.IsNullOrWhiteSpace(dialogueEvent.value))
                {
                    error = "Quest objective event " + (i + 1) +
                        " on " + owner + " requires an objective ID.";
                    return false;
                }
                if (dialogueEvent.type ==
                        DialogueEventType.DiscoverInvestigationClue &&
                    string.IsNullOrWhiteSpace(dialogueEvent.value))
                {
                    error = "Investigation clue event " + (i + 1) +
                        " on " + owner + " requires a clue ID.";
                    return false;
                }
                if (dialogueEvent.type ==
                        DialogueEventType.SetPartyMemberAvailability &&
                    !bool.TryParse(dialogueEvent.value, out _))
                {
                    error = "Party availability event " + (i + 1) +
                        " on " + owner +
                        " requires true or false as its value.";
                    return false;
                }
                if ((dialogueEvent.type == DialogueEventType.GiveItem ||
                     dialogueEvent.type ==
                         DialogueEventType.AddQuestObjectiveProgress ||
                     dialogueEvent.type ==
                         DialogueEventType.RecruitPartyMember) &&
                    dialogueEvent.amount < 1)
                {
                    error = "Dialogue event " + (i + 1) +
                        " on " + owner +
                        " requires an amount of at least one.";
                    return false;
                }
            }

            error = null;
            return true;
        }

        public void Configure(string id, DialoguePresentationMode mode, DialogueSpeakerProfile protagonist, Sprite background, string firstNodeId, List<DialogueNodeData> dialogueNodes)
        {
            conversationId = id;
            presentationMode = mode;
            protagonistProfile = protagonist;
            visualNovelBackground = background;
            startNodeId = firstNodeId;
            nodes = dialogueNodes ?? new List<DialogueNodeData>();
        }
    }
}
