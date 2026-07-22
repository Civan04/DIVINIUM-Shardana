using System;

namespace DiviniumShardana.Dialogue
{
    public static class DialogueEventBus
    {
        public static event Action<DialogueEventData> EventRaised;

        public static void Raise(DialogueEventData dialogueEvent)
        {
            EventRaised?.Invoke(dialogueEvent);
        }
    }
}
