using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Settings for a burst of UI sparkles: they fly outward from a point in a ring, spinning and fading out.
    /// Distances and sizes are multiplied by a size unit given when it's played, so the same kind of settings work
    /// in pixels (unit 1) or relative to something on screen (e.g. a check mark's width).
    /// A burst without a sprite is simply skipped.
    /// </summary>
    [System.Serializable]
    public class UISparkleBurst
    {
        // Each sparkle is turned a little off its even place around the ring (radians).
        private const float AngleJitter = 0.2f;

        // The shortest flight, as a share of 'distance'.
        private const float MinDistanceShare = 0.6f;

        // The most a sparkle spins over its life (degrees, either way).
        private const float MaxSpin = 360f;

        [SerializeField] private Sprite sprite;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private int count = 8;

        [Tooltip("How far the sparkles fly out, in size units.")]
        [SerializeField] private float distance = 1f;

        [Tooltip("Sparkle size in size units (min, max).")]
        [SerializeField] private Vector2 size = new Vector2(0.1f, 0.2f);

        [Tooltip("How long a sparkle lives, in seconds (min, max).")]
        [SerializeField] private Vector2 lifetime = new Vector2(0.4f, 0.7f);

        public UISparkleBurst()
        {
        }

        public UISparkleBurst(Color color, int count, float distance, Vector2 size, Vector2 lifetime)
        {
            this.color = color;
            this.count = count;
            this.distance = distance;
            this.size = size;
            this.lifetime = lifetime;
        }

        /// <summary>
        /// Bursts the sparkles from 'center' (a position relative to the centre of 'parent').
        /// 'sizeUnit' multiplies the distance and sizes above.
        /// </summary>
        public void Play(RectTransform parent, Vector2 center, float sizeUnit)
        {
            if (sprite == null)
                return;

            for (int i = 0; i < count; i++)
            {
                GameObject sparkle = new GameObject("Sparkle", typeof(RectTransform), typeof(Image));
                RectTransform sparkleTransform = (RectTransform)sparkle.transform;
                sparkleTransform.SetParent(parent, false);
                sparkleTransform.anchoredPosition = center;

                Image image = sparkle.GetComponent<Image>();
                image.sprite = sprite;
                image.color = color;
                image.raycastTarget = false;

                float sparkleSize = Random.Range(size.x, size.y) * sizeUnit;
                sparkleTransform.sizeDelta = new Vector2(sparkleSize, sparkleSize);

                // Spread evenly around a ring, with a little randomness so it looks natural.
                float angle = i * Mathf.PI * 2f / count + Random.Range(-AngleJitter, AngleJitter);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 target = center + direction * (distance * sizeUnit * Random.Range(MinDistanceShare, 1f));
                float duration = Random.Range(lifetime.x, lifetime.y);

                sparkleTransform.DOAnchorPos(target, duration).SetEase(Ease.OutCubic).SetLink(sparkle);
                sparkleTransform.DORotate(new Vector3(0f, 0f, Random.Range(-MaxSpin, MaxSpin)), duration, RotateMode.FastBeyond360)
                    .SetLink(sparkle);
                image.DOFade(0f, duration)
                    .SetEase(Ease.InQuad)
                    .SetLink(sparkle)
                    .OnComplete(() => Object.Destroy(sparkle));
            }
        }
    }
}