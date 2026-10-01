using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// A one-shot sprite effect that appears at a point, grows, turns a little and fades away:
    /// a flash, a shockwave ring, a puff. Sizes are relative to a reference width given when it's played
    /// (e.g. the blast area or the broken item), so the same settings fit big and small uses.
    /// An effect without a sprite is simply skipped.
    /// </summary>
    [System.Serializable]
    public class ExpandingSprite
    {
        [SerializeField] private Sprite sprite;
        [SerializeField] private Color color = Color.white;

        [Tooltip("Optional. Empty = normal see-through blending. An additive material makes the effect glow: " +
                 "it adds light to what's behind it instead of covering it.")]
        [SerializeField] private Material material;

        [Tooltip("Width when it appears (x) and when it has faded (y), relative to the reference width.")]
        [SerializeField] private Vector2 size = new Vector2(0.5f, 1f);

        [Tooltip("Seconds from appearing to fully faded.")]
        [SerializeField] private float duration = 0.3f;

        [Tooltip("How far it turns while growing, in degrees (0 = no turn).")]
        [SerializeField] private float turn;

        public ExpandingSprite()
        {
        }

        public ExpandingSprite(Color color, Vector2 size, float duration, float turn)
        {
            this.color = color;
            this.size = size;
            this.duration = duration;
            this.turn = turn;
        }

        /// <summary>Plays the effect once at 'localPosition' under 'parent'; its GameObject deletes itself when faded.</summary>
        /// <param name="referenceWidth">The width that 'size' is relative to, in the parent's units.</param>
        public void Play(Transform parent, Vector3 localPosition, float referenceWidth, int sortingOrder)
        {
            if (sprite == null)
                return;

            float spriteWidth = sprite.bounds.size.x;
            float startScale = size.x * referenceWidth / spriteWidth;
            float endScale = size.y * referenceWidth / spriteWidth;

            SpriteRenderer effect = SpriteFactory.Create(sprite, parent, localPosition, startScale, sortingOrder);
            effect.color = color;

            if (material != null)
                effect.sharedMaterial = material;

            Transform effectTransform = effect.transform;
            GameObject effectObject = effect.gameObject;
            effectTransform.localRotation = SpriteFactory.RandomRotation();

            // Grows fast at first, then slows down; stays bright for most of its life, then fades.
            effectTransform.DOScale(new Vector3(endScale, endScale, 1f), duration).SetEase(Ease.OutQuad).SetLink(effectObject);
            effectTransform.DOLocalRotate(new Vector3(0f, 0f, turn), duration, RotateMode.LocalAxisAdd).SetLink(effectObject);
            effect.DOFade(0f, duration)
                .SetEase(Ease.InQuad)
                .SetLink(effectObject)
                .OnComplete(() => Object.Destroy(effectObject));
        }
    }
}