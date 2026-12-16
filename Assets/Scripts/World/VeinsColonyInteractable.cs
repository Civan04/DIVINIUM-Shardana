using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class VeinsColonyInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private VeinsColonyService service;
        public VeinsColonyService Service => service;
        public Transform InteractionTransform => transform;
        public void Configure(VeinsColonyService sharedService) => service = sharedService;
        public bool CanInteract(GameObject interactor) => isActiveAndEnabled && service != null && service.CanInteract(interactor);
        public string GetPrompt() => service != null ? service.GetPrompt() : string.Empty;
        public string Interact(GameObject interactor) => CanInteract(interactor) ? service.Interact(interactor) : string.Empty;
    }
}
