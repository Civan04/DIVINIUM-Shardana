using UnityEngine;

namespace DiviniumShardana.Dialogue
{
    public enum DialogueEmotion
    {
        Neutral,
        Happy,
        Sad,
        Angry,
        Surprised,
        Disgust
    }

    [CreateAssetMenu(menuName = "DIVINIUM/Dialogue/Speaker Profile", fileName = "SpeakerProfile")]
    public sealed class DialogueSpeakerProfile : ScriptableObject
    {
        [SerializeField] private string speakerId;
        [SerializeField] private bool protagonist;
        [SerializeField] private LocalizedDialogueText displayName = new LocalizedDialogueText();
        [Header("Optional Emotion Portraits")]
        [SerializeField] private Sprite neutral;
        [SerializeField] private Sprite happy;
        [SerializeField] private Sprite sad;
        [SerializeField] private Sprite angry;
        [SerializeField] private Sprite surprised;
        [SerializeField] private Sprite disgust;

        public string SpeakerId => speakerId;
        public bool IsProtagonist => protagonist;
        public LocalizedDialogueText DisplayName => displayName;
        public bool HasAnyPortrait => neutral != null || happy != null || sad != null || angry != null || surprised != null || disgust != null;

        public Sprite GetPortrait(DialogueEmotion emotion)
        {
            Sprite portrait = emotion switch
            {
                DialogueEmotion.Happy => happy,
                DialogueEmotion.Sad => sad,
                DialogueEmotion.Angry => angry,
                DialogueEmotion.Surprised => surprised,
                DialogueEmotion.Disgust => disgust,
                _ => neutral
            };
            return portrait != null ? portrait : neutral;
        }

        public void Configure(string id, bool isProtagonist, LocalizedDialogueText name, Sprite neutralPortrait = null)
        {
            speakerId = id;
            protagonist = isProtagonist;
            displayName = name ?? new LocalizedDialogueText();
            neutral = neutralPortrait;
        }

        public void ConfigurePortraits(Sprite neutralPortrait, Sprite happyPortrait, Sprite sadPortrait, Sprite angryPortrait, Sprite surprisedPortrait, Sprite disgustPortrait)
        {
            neutral = neutralPortrait;
            happy = happyPortrait;
            sad = sadPortrait;
            angry = angryPortrait;
            surprised = surprisedPortrait;
            disgust = disgustPortrait;
        }
    }
}
