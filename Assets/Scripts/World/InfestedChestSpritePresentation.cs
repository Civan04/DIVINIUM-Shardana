using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DefaultExecutionOrder(250), DisallowMultipleComponent]
    public sealed class InfestedChestSpritePresentation : MonoBehaviour
    {
        [SerializeField] private PlayerSpritePresenter presenter;
        [SerializeField] private WorldChestPresentation chest;
        [SerializeField] private CombatEncounterEntrance entrance;
        [SerializeField] private PlayerSpriteAnimationProfile closedProfile, openProfile;
        [SerializeField] private MeshRenderer[] chestRenderers = System.Array.Empty<MeshRenderer>();

        public void Configure(PlayerSpritePresenter visual, WorldChestPresentation owner, CombatEncounterEntrance prelude,
            PlayerSpriteAnimationProfile closed, PlayerSpriteAnimationProfile opened, MeshRenderer[] disguise = null)
        { presenter = visual; chest = owner; entrance = prelude; closedProfile = closed; openProfile = opened; chestRenderers = disguise ?? System.Array.Empty<MeshRenderer>(); Apply(); }

        public bool IsRevealed => chest != null && chest.IsOpen || entrance != null && entrance.IsPlaying && entrance.Progress >= .35f;

        private void OnEnable() => Apply();
        private void LateUpdate() => Apply();
        private void Apply()
        {
            if (presenter == null) return;
            if (CombatController.IsCombatActive && entrance?.IsPlaying != true) return;
            bool creature = chest?.IsOpen != true && IsRevealed;
            if (chestRenderers.Length > 0)
            {
                presenter.Renderer.enabled = creature;
                foreach (var mesh in chestRenderers) if (mesh != null) mesh.enabled = !creature;
            }
            var profile = IsRevealed ? openProfile : closedProfile;
            if (presenter.AnimationProfile == profile || profile == null) return;
            presenter.ConfigureSceneActor(profile, transform, presenter.Renderer, presenter.Renderer.transform, Vector3.back, true);
        }
    }
}
