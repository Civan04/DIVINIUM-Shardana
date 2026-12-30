using DiviniumShardana.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [DefaultExecutionOrder(200)]
    public sealed class CombatStageActorView : MonoBehaviour
    {
        public Image spriteImage;
        public Image feedbackImage;
        public Image selectionMarker;
        public CanvasGroup canvasGroup;
        public RectTransform visualAnchor;
        [Header("World Fighter (alternative to UI images)")]
        public PlayerSpritePresenter worldPresenter;
        public Transform worldVisual;
        public MeshRenderer worldSelection;
        private MaterialPropertyBlock flash;
        public Camera WorldCamera { get; private set; }
        public bool IsWorldFighter => worldPresenter != null;
        public string RuntimeId { get; private set; }
        public bool IsOutlined { get; private set; }
        public Color OutlineColor { get; private set; }
        private float outlineWidth;
        private Sprite outlinedSprite;
        private Material uiMaterial;
        private bool approaching;
        private Vector3 restingPosition;
        private PlayerSpriteAnimationProfile battleProfile;
        private Vector3 battleFacing;
        private bool defeated;
        private float knockoutDistance;
        public float KnockoutProgress { get; private set; }
        public bool IsKnockoutHidden => defeated && KnockoutProgress >= 1;
        public Vector3 MotionPosition => IsWorldFighter ? transform.position : visualAnchor.position;
        public Bounds FramingBounds
        {
            get
            {
                var bounds = worldPresenter.Renderer.bounds;
                if (approaching) bounds.center += restingPosition - transform.position;
                return bounds;
            }
        }
        public bool HasCoreReferences => IsWorldFighter
            ? worldPresenter.Renderer != null && worldVisual != null && worldSelection != null
            : spriteImage != null && feedbackImage != null && selectionMarker != null && canvasGroup != null && visualAnchor != null &&
                spriteImage.material.HasProperty("_CombatOutline");
        public Vector3 FeedbackPosition => IsWorldFighter
            ? worldPresenter.Renderer.bounds.center + Vector3.up * .6f
            : visualAnchor.TransformPoint(visualAnchor.rect.center);

        public void ConfigureWorld(CombatantState actor, PlayerSpriteAnimationProfile profile, Vector3 facing, Camera camera)
        {
            WorldCamera = camera;
            battleProfile = profile; battleFacing = facing;
            worldPresenter.ConfigureSceneActor(profile, transform, worldPresenter.Renderer, worldVisual, facing, true, useProfileFrontFacing: false);
            worldPresenter.Renderer.sprite = profile.Sample(PlayerSpritePresenter.ResolveDirection(facing, camera.transform.rotation), false, false, 0);
            Apply(actor, null, false);
        }

        public void SetSelected(bool selected)
        {
            if (IsWorldFighter) { worldSelection.enabled = false; worldSelection.gameObject.SetActive(false); }
            else { selectionMarker.enabled = false; selectionMarker.gameObject.SetActive(false); }
        }

        public void SetApproachOffset(Vector3 offset)
        {
            if (!approaching) { restingPosition = IsWorldFighter ? transform.position : visualAnchor.localPosition; approaching = true; }
            if (IsWorldFighter) transform.position = restingPosition + offset;
            else visualAnchor.localPosition = restingPosition + offset;
        }
        public Vector3 ToMotionVector(Vector3 worldVector) => IsWorldFighter ? worldVector : visualAnchor.parent.InverseTransformVector(worldVector);

        public void ResetApproach()
        {
            if (!approaching) return;
            if (IsWorldFighter)
            {
                transform.position = restingPosition;
                worldPresenter.ConfigureSceneActor(battleProfile, transform, worldPresenter.Renderer, worldVisual, battleFacing, true, useProfileFrontFacing: false);
            }
            else visualAnchor.localPosition = restingPosition;
            approaching = false;
        }
        private void OnDisable() { ResetApproach(); ResetKnockout(); RuntimeId = null; }

        public void SetOutline(bool active, Color color, float width)
        {
            active &= !defeated;
            var sprite = IsWorldFighter ? worldPresenter.Renderer.sprite : spriteImage.sprite;
            bool changed = IsOutlined != active || OutlineColor != color || !Mathf.Approximately(outlineWidth, width) || outlinedSprite != sprite;
            IsOutlined = active; OutlineColor = color; outlineWidth = width; outlinedSprite = sprite;
            if (!changed) return;
            if (IsWorldFighter)
            {
                flash ??= new MaterialPropertyBlock();
                worldPresenter.Renderer.GetPropertyBlock(flash);
                flash.SetColor("_CombatOutline", active ? color : Color.clear);
                flash.SetFloat("_CombatOutlineWidth", width);
                if (sprite != null)
                {
                    var uvs = sprite.uv;
                    var low = uvs[0]; var high = uvs[0];
                    foreach (var uv in uvs) { low = Vector2.Min(low, uv); high = Vector2.Max(high, uv); }
                    flash.SetVector("_CombatOutlineUv", new Vector4(low.x, low.y, high.x, high.y));
                }
                worldPresenter.Renderer.SetPropertyBlock(flash);
            }
            else
            {
                if (active && uiMaterial == null)
                {
                    uiMaterial = new Material(spriteImage.material) { name = name + " selection instance" };
                    spriteImage.material = uiMaterial;
                }
                if (uiMaterial != null)
                {
                    uiMaterial.SetColor("_CombatOutline", active ? color : Color.clear);
                    uiMaterial.SetFloat("_CombatOutlineWidth", width);
                    if (sprite != null)
                    {
                        var uvs = sprite.uv; var low = uvs[0]; var high = low;
                        foreach (var uv in uvs) { low = Vector2.Min(low, uv); high = Vector2.Max(high, uv); }
                        uiMaterial.SetVector("_CombatOutlineUv", new Vector4(low.x, low.y, high.x, high.y));
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (uiMaterial == null) return;
            if (Application.isPlaying) Destroy(uiMaterial); else DestroyImmediate(uiMaterial);
        }

        public Vector2 ScreenTop(Camera uiCamera)
        {
            if (IsWorldFighter)
            {
                var bounds = worldPresenter.Renderer.bounds;
                return WorldCamera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            }
            var rect = spriteImage.rectTransform;
            return RectTransformUtility.WorldToScreenPoint(uiCamera, rect.TransformPoint(new Vector2(rect.rect.center.x, rect.rect.yMax)));
        }

        public void Apply(CombatantState actor, Sprite sprite, bool current)
        {
            bool newActor = RuntimeId != actor.RuntimeId;
            if (newActor || defeated && !actor.IsDefeated) ResetKnockout();
            if (newActor) SetOutline(false, Color.clear, 1);
            RuntimeId = actor.RuntimeId;
            defeated = actor.IsDefeated;
            gameObject.SetActive(true);
            SetSelected(current);
            if (IsWorldFighter)
            {
                SetFrame(Color.clear, 0, 1, 0, actor.IsDefeated ? .45f : 1);
                if (newActor && defeated) SetKnockoutProgress(1);
                return;
            }
            spriteImage.sprite = sprite; spriteImage.preserveAspect = true;
            spriteImage.color = Color.white;
            feedbackImage.sprite = sprite; feedbackImage.preserveAspect = true;
            SetFrame(Color.clear, 0, 1, 0, actor.IsDefeated ? .45f : 1);
            if (newActor && defeated) SetKnockoutProgress(1);
        }

        public bool BeginKnockout()
        {
            if (!defeated || IsKnockoutHidden) return false;
            knockoutDistance = IsWorldFighter ? worldPresenter.Renderer.bounds.size.y + .05f : spriteImage.rectTransform.rect.height + 2;
            SetOutline(false, Color.clear, 1);
            SetFrame(Color.clear, 0, 1, 0, 1);
            return true;
        }

        public void SetKnockoutProgress(float progress)
        {
            if (!defeated) return;
            KnockoutProgress = Mathf.Clamp01(progress);
            if (knockoutDistance <= 0) knockoutDistance = IsWorldFighter ? worldPresenter.Renderer.bounds.size.y + .05f : spriteImage.rectTransform.rect.height + 2;
            ApplyKnockoutFrame();
        }

        private void ResetKnockout()
        {
            defeated = false; KnockoutProgress = 0; knockoutDistance = 0;
            ApplyKnockoutFrame();
        }

        private void ApplyKnockoutFrame()
        {
            if (IsWorldFighter && worldPresenter.Renderer != null)
            {
                // Only shader vertices move. Actor transforms, collision and camera bounds stay fixed.
                var renderer = worldPresenter.Renderer;
                flash ??= new MaterialPropertyBlock(); renderer.GetPropertyBlock(flash);
                flash.SetFloat("_CombatSink", knockoutDistance * KnockoutProgress);
                flash.SetFloat("_CombatGroundY", renderer.transform.position.y);
                flash.SetFloat("_CombatKnockoutClip", KnockoutProgress > 0 ? 1 : 0);
                renderer.SetPropertyBlock(flash); renderer.enabled = !IsKnockoutHidden;
            }
            else if (!IsWorldFighter && spriteImage != null)
            {
                if (KnockoutProgress > 0 && uiMaterial == null)
                {
                    uiMaterial = new Material(spriteImage.material) { name = name + " presentation instance" };
                    spriteImage.material = uiMaterial;
                }
                if (uiMaterial != null)
                {
                    uiMaterial.SetFloat("_CombatSink", knockoutDistance * KnockoutProgress);
                    uiMaterial.SetFloat("_CombatGroundY", spriteImage.rectTransform.rect.yMin);
                    uiMaterial.SetFloat("_CombatKnockoutClip", KnockoutProgress > 0 ? 1 : 0);
                }
                if (canvasGroup != null) canvasGroup.alpha = 1 - KnockoutProgress;
            }
        }

        public void SetFrame(Color color, float opacity, float scale, float rotation, float alpha)
        {
            if (defeated) alpha = 1;
            if (IsWorldFighter)
            {
                worldVisual.localScale = Vector3.one * scale;
                // Billboard yaw is owned by the presenter; impact roll is applied after it in LateUpdate.
                impactRoll = rotation;
                worldPresenter.Renderer.color = Color.Lerp(new Color(.35f, .35f, .35f), Color.white, alpha);
                flash ??= new MaterialPropertyBlock();
                worldPresenter.Renderer.GetPropertyBlock(flash);
                flash.SetColor("_CombatFlash", new Color(color.r, color.g, color.b, opacity));
                worldPresenter.Renderer.SetPropertyBlock(flash);
                return;
            }
            visualAnchor.localScale = Vector3.one * scale;
            visualAnchor.localRotation = Quaternion.Euler(0, 0, rotation);
            canvasGroup.alpha = alpha * (1 - KnockoutProgress);
            feedbackImage.color = new Color(color.r, color.g, color.b, opacity);
        }

        private float impactRoll;
        private void LateUpdate()
        {
            if (IsWorldFighter && !Mathf.Approximately(impactRoll, 0))
                worldVisual.rotation *= Quaternion.Euler(0, 0, impactRoll);
        }
    }
}
