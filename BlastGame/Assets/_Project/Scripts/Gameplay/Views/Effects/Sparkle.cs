using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Settings for a twinkling star: it pops up with a little bounce, can drift a bit, and fades away.
    /// Rockets leave them along their trail; blasts burst tiny ones from the items they damage.
    /// Stars are clipped by the board mask. A sparkle without a sprite is simply skipped.
    /// </summary>
    [System.Serializable]
    public class Sparkle
    {
        // A star spends this part of its life popping up to full size.
        private const float GrowPortion = 0.3f;

        [SerializeField] private Sprite sprite;
        [SerializeField] private Color color = Color.white;

        [Tooltip("Star size in cells (min, max).")]
        [SerializeField] private Vector2 size = new Vector2(0.1f, 0.2f);

        [Tooltip("How long a star lives, in seconds (min, max).")]
        [SerializeField] private Vector2 lifetime = new Vector2(0.3f, 0.5f);

        public Sparkle()
        {
        }

        public Sparkle(Color color, Vector2 size, Vector2 lifetime)
        {
            this.color = color;
            this.size = size;
            this.lifetime = lifetime;
        }

        /// <summary>Pops one star up at 'localPosition' under 'parent'; it moves by 'drift' (parent units) while it fades.</summary>
        /// <param name="cellWidth">Width of one board cell; the star's size is given in cells.</param>
        public void Play(Transform parent, Vector3 localPosition, Vector3 drift, float cellWidth, int sortingOrder)
        {
            if (sprite == null)
                return;

            float scale = Random.Range(size.x, size.y) * cellWidth / sprite.bounds.size.x;
            float duration = Random.Range(lifetime.x, lifetime.y);

            SpriteRenderer star = SpriteFactory.Create(sprite, parent, localPosition, 0f, sortingOrder);
            star.color = color;
            star.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

            Transform starTransform = star.transform;
            GameObject starObject = star.gameObject;
            starTransform.localRotation = SpriteFactory.RandomRotation();

            starTransform.DOScale(scale, duration * GrowPortion).SetEase(Ease.OutBack).SetLink(starObject);

            if (drift != Vector3.zero)
                starTransform.DOLocalMove(localPosition + drift, duration).SetEase(Ease.OutQuad).SetLink(starObject);

            star.DOFade(0f, duration)
                .SetEase(Ease.InQuad)
                .SetLink(starObject)
                .OnComplete(() => Object.Destroy(starObject));
        }
    }
}