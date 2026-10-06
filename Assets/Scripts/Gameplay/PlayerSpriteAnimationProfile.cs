using System;
using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    public enum PlayerSpriteDirection { Front, Back, Right, Left, FrontRight, FrontLeft, BackRight, BackLeft }
    public enum PlayerSpritePose { None, Inspect, Pickup, Hurt, Kneel }

    [CreateAssetMenu(menuName = "DIVINIUM/Gameplay/Player Sprite Animation Profile")]
    public sealed class PlayerSpriteAnimationProfile : ScriptableObject
    {
        [Serializable]
        public sealed class DirectionFrames
        {
            public Sprite idle;
            public Sprite[] walk = Array.Empty<Sprite>();
            public Sprite[] run = Array.Empty<Sprite>();
            public Sprite inspect;
            public Sprite pickup;
            public Sprite hurt;
            public Sprite kneel;

            public Sprite GetPose(PlayerSpritePose pose) => pose switch
            {
                PlayerSpritePose.Inspect => inspect,
                PlayerSpritePose.Pickup => pickup,
                PlayerSpritePose.Hurt => hurt,
                PlayerSpritePose.Kneel => kneel,
                _ => null
            };

            public Sprite Sample(bool moving, bool running, float cycle)
            {
                Sprite[] frames = running && run != null && run.Length > 0 ? run : walk;
                if (!moving || frames == null || frames.Length == 0)
                {
                    return idle;
                }

                int index = Mathf.Min(Mathf.FloorToInt(Mathf.Repeat(cycle, 1f) * frames.Length), frames.Length - 1);
                return frames[index] != null ? frames[index] : idle;
            }
        }

        [SerializeField] private DirectionFrames front = new DirectionFrames();
        [SerializeField] private DirectionFrames back = new DirectionFrames();
        [SerializeField] private DirectionFrames right = new DirectionFrames();
        [SerializeField] private DirectionFrames left = new DirectionFrames();
        [SerializeField] private DirectionFrames frontRight = new DirectionFrames();
        [SerializeField] private DirectionFrames frontLeft = new DirectionFrames();
        [SerializeField] private DirectionFrames backRight = new DirectionFrames();
        [SerializeField] private DirectionFrames backLeft = new DirectionFrames();
        [SerializeField, Min(0.05f)] private float walkCycleDuration = 0.72f;
        [SerializeField, Min(0.05f)] private float runCycleDuration = 0.43f;

        public float CycleDuration(bool running) => Mathf.Max(0.05f, running ? runCycleDuration : walkCycleDuration);

        private DirectionFrames GetFrames(PlayerSpriteDirection direction)
        {
            return direction switch
            {
                PlayerSpriteDirection.Back => back,
                PlayerSpriteDirection.Right => right,
                PlayerSpriteDirection.Left => left,
                PlayerSpriteDirection.FrontRight => frontRight,
                PlayerSpriteDirection.FrontLeft => frontLeft,
                PlayerSpriteDirection.BackRight => backRight,
                PlayerSpriteDirection.BackLeft => backLeft,
                _ => front
            };
        }

        public Sprite SamplePose(PlayerSpriteDirection direction, PlayerSpritePose pose)
        {
            Sprite sprite = GetFrames(direction)?.GetPose(pose);
            if (sprite != null)
            {
                return sprite;
            }
            // Action artwork currently has four views; diagonals use the matching front/back view.
            DirectionFrames fallback = direction == PlayerSpriteDirection.BackRight ||
                direction == PlayerSpriteDirection.BackLeft ? back : front;
            return fallback?.GetPose(pose);
        }

        public Sprite Sample(PlayerSpriteDirection direction, bool moving, bool running, float cycle)
        {
            DirectionFrames frames = GetFrames(direction);
            Sprite sprite = frames?.Sample(moving, running, cycle);
            if (sprite != null)
            {
                return sprite;
            }

            // Four-direction profiles remain usable until diagonal artwork is assigned.
            DirectionFrames fallback = direction == PlayerSpriteDirection.BackRight ||
                direction == PlayerSpriteDirection.BackLeft ? back : front;
            return fallback?.Sample(moving, running, cycle);
        }
    }
}
