using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    public interface IInteractionCompletionHandler
    {
        void OnInteractionCompleted(GameObject interactor);
    }
}
