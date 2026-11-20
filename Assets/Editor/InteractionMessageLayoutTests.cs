using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class InteractionMessageLayoutTests
    {
        [TestCase(640, 480, true)]
        [TestCase(800, 600, true)]
        [TestCase(1280, 720, false)]
        [TestCase(1920, 1080, false)]
        [TestCase(2560, 1080, false)]
        public void NativeMessageRespectsTheEntireMapStatusStack(int width, int height, bool moves)
        {
            float scale = Mathf.Sqrt((width / 1920f) * (height / 1080f));
            var parent = new Rect(0, 0, width / scale, height / scale);
            var available = Rect.MinMaxRect(16, 16, parent.width - 16, parent.height - 16);
            var message = new Rect((parent.width - 820) / 2, parent.height - 142, 820, 72);
            var map = new Rect(parent.width - 456, parent.height - 350, 420, 322);
            Vector2 offset = InteractionPromptView.CalculateMessageOffset(message, available, map, 16);
            message.position += offset;
            Assert.That(message.Overlaps(map), Is.False);
            Assert.That(message.yMin, Is.GreaterThanOrEqualTo(available.yMin));
            Assert.That(message.xMin, Is.GreaterThanOrEqualTo(available.xMin));
            Assert.That(message.xMax, Is.LessThanOrEqualTo(available.xMax));
            if (moves) Assert.That(message.yMax, Is.EqualTo(map.yMin - 16).Within(.01f));
            else Assert.That(offset, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void NoMapPreservesTheAuthoredPosition()
        {
            Assert.That(InteractionPromptView.CalculateMessageOffset(new Rect(400, 800, 820, 72),
                new Rect(16, 16, 1888, 1048), null, 16), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void ExistingClearanceDoesNotMoveTheMessageAgain()
        {
            Assert.That(InteractionPromptView.CalculateMessageOffset(new Rect(200, 200, 200, 50),
                new Rect(0, 0, 640, 480), new Rect(440, 200, 180, 260), 16), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void RepeatedLayoutDoesNotAccumulateOffsets()
        {
            var message = new Rect(200, 400, 300, 50);
            var available = new Rect(0, 0, 640, 480);
            var map = new Rect(460, 300, 160, 160);
            message.position += InteractionPromptView.CalculateMessageOffset(message, available, map, 16);
            Assert.That(InteractionPromptView.CalculateMessageOffset(message, available, map, 16), Is.EqualTo(Vector2.zero));
        }

        [TestCase(-50, 16)]
        [TestCase(600, 424)]
        public void MessageStaysWithinTheHorizontalMargins(float start, float expected)
        {
            var message = new Rect(start, 200, 200, 50);
            message.position += InteractionPromptView.CalculateMessageOffset(message, new Rect(16, 16, 608, 448), null, 16);
            Assert.That(message.xMin, Is.EqualTo(expected));
        }
    }
}
