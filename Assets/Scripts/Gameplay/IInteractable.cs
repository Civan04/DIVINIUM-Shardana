using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    public interface IInteractable
    {
        Transform InteractionTransform { get; }
        bool CanInteract(GameObject interactor);
        string GetPrompt();
        string Interact(GameObject interactor);
    }

    public interface IInteractionPriority
    {
        int InteractionPriority { get; }
    }
}
