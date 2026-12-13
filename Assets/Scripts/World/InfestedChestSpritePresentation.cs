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

        public void Configure(PlayerSpritePresenter visual, WorldChestPresentation owner, CombatEncounterEntrance prelude,
            PlayerSpriteAnimationProfile closed, PlayerSpriteAnimationProfile opened)
        { presenter = visual; chest = owner; entrance = prelude; closedProfile = closed; openProfile = opened; }

        public bool IsRevealed => chest != null && chest.IsOpen || entrance != null && entrance.IsPlaying && entrance.Progress >= .35f;

        private void LateUpdate()
        {
            if (presenter == null) return;
            var profile = IsRevealed ? openProfile : closedProfile;
            if (presenter.AnimationProfile == profile || profile == null) return;
            presenter.ConfigureSceneActor(profile, transform, presenter.Renderer, presenter.Renderer.transform, Vector3.back, true);
        }
    }
}
