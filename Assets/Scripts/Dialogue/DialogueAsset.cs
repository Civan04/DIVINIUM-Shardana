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
        SetQuestState
    }

    [Serializable]
    public sealed class DialogueEventData
    {
        public string eventId;
        public DialogueEventExecution execution = DialogueEventExecution.OncePerSave;
        public DialogueEventType type;
        public string key;
        public string value;
        public int amount = 1;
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
        [Min(0f)] public float autoAdvanceDelay = 2f;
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
        [SerializeField] private string startNodeId = "start";
        [SerializeField] private List<DialogueNodeData> nodes = new List<DialogueNodeData>();

        public string ConversationId => conversationId;
        public DialoguePresentationMode PresentationMode => presentationMode;
        public DialogueSpeakerProfile ProtagonistProfile => protagonistProfile;
        public Sprite VisualNovelBackground => visualNovelBackground;
        public string StartNodeId => startNodeId;
        public IReadOnlyList<DialogueNodeData> Nodes => nodes;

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

            var ids = new HashSet<string>(StringComparer.Ordinal);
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
