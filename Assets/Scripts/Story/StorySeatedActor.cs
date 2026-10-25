using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [RequireComponent(typeof(PlayerSpritePresenter))]
    public sealed class StorySeatedActor : MonoBehaviour
    {
        [SerializeField] private Vector3 worldFacing = Vector3.back;

        private void Start()
        {
            GetComponent<PlayerSpritePresenter>().PlayPose(PlayerSpritePose.Seated, float.PositiveInfinity, worldFacing);
        }
    }
}
