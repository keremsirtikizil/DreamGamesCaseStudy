using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Settings for a twinkling star: it pops up with a little bounce, can drift a bit, and fades away,
    /// either all through its life or only at the very end. Stars can also be played as a burst around a point.
    /// Rockets leave them along their trail and behind their flame; breaks and new rockets burst them from their centre.
    /// A sparkle without a sprite is simply skipped.
    /// </summary>
    [System.Serializable]
    public class Sparkle
    {
        // A star spends this part of its life popping up to full size.
        private const float GrowPortion = 0.3f;

        // A fade portion of 1: the star fades out all through its life.
        private const float FadeWholeLife = 1f;

        // A burst sends its stars out evenly around its centre, each turned a little off its even direction (radians),
        // and each flies at least this share of the burst's reach.
        private const float BurstAngleJitter = 0.3f;
        private const float BurstMinReachShare = 0.5f;

        [SerializeField] private Sprite sprite;
        [SerializeField] private Color color = Color.white;

        [Tooltip("Star size in cells (min, max).")]
        [SerializeField] private Vector2 size = new Vector2(0.1f, 0.2f);

        [Tooltip("How long a star lives, in seconds (min, max).")]
        [SerializeField] private Vector2 lifetime = new Vector2(0.3f, 0.5f);

        [Tooltip("The last part of its life in which it fades out. 1 = it fades all through its life; " +
                 "0.3 = it stays bright, then vanishes quickly at the end.")]
        [Range(0.05f, 1f)]
        [SerializeField] private float fadePortion = FadeWholeLife;

        public Sparkle()
        {
        }

        public Sparkle(Color color, Vector2 size, Vector2 lifetime)
            : this(color, size, lifetime, FadeWholeLife)
        {
        }

        public Sparkle(Color color, Vector2 size, Vector2 lifetime, float fadePortion)
        {
            this.color = color;
            this.size = size;
            this.lifetime = lifetime;
            this.fadePortion = fadePortion;
        }

        /// <summary>Pops one star up at 'localPosition' under 'parent'; it moves by 'drift' (parent units) while it lives.</summary>
        /// <param name="cellWidth">Width of one board cell; the star's size is given in cells.</param>
        public void Play(Transform parent, Vector3 localPosition, Vector3 drift, float cellWidth, int sortingOrder)
        {
            if (sprite == null)
                return;

            float scale = Random.Range(size.x, size.y) * cellWidth / sprite.bounds.size.x;
            float duration = Random.Range(lifetime.x, lifetime.y);

            SpriteRenderer star = SpriteFactory.Create(sprite, parent, localPosition, 0f, sortingOrder);
            star.color = color;

            Transform starTransform = star.transform;
            GameObject starObject = star.gameObject;
            starTransform.localRotation = SpriteFactory.RandomRotation();

            starTransform.DOScale(scale, duration * GrowPortion).SetEase(Ease.OutBack).SetLink(starObject);

            if (drift != Vector3.zero)
                starTransform.DOLocalMove(localPosition + drift, duration).SetEase(Ease.OutQuad).SetLink(starObject);

            // Fully bright until the last 'fadePortion' of its life, then it fades out.
            float fadeDuration = duration * fadePortion;

            star.DOFade(0f, fadeDuration)
                .SetDelay(duration - fadeDuration)
                .SetEase(Ease.InQuad)
                .SetLink(starObject)
                .OnComplete(() => Object.Destroy(starObject));
        }

        /// <summary>
        /// Bursts 'count' stars evenly all around 'center' under 'parent': each flies out up to 'reach' (parent units)
        /// while it twinkles and fades.
        /// </summary>
        /// <param name="cellWidth">Width of one board cell; the stars' size is given in cells.</param>
        public void PlayBurst(Transform parent, Vector3 center, int count, float reach, float cellWidth, int sortingOrder)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count + Random.Range(-BurstAngleJitter, BurstAngleJitter);
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Vector3 drift = direction * (reach * Random.Range(BurstMinReachShare, 1f));

                Play(parent, center, drift, cellWidth, sortingOrder);
            }
        }
    }
}