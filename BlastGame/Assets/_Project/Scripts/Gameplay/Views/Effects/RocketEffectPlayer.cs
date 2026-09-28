using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Flies rocket halves across the board, leaving a glowing trail, flame puffs and twinkling stars behind them.
    /// Like BreakEffectPlayer, it only knows sprites and positions, nothing about the game rules.
    /// </summary>
    public class RocketEffectPlayer : MonoBehaviour
    {
        /// <summary>
        /// How big a flying rocket half is drawn, in cells (its sprites are square).
        /// The explosion timing uses it too, to know where the rocket's nose is.
        /// </summary>
        public const float HalfSizeInCells = 1f;

        // Flames and stars come out of the back end of the rocket half.
        private const float TailOffset = HalfSizeInCells * 0.5f;

        // The trail texture: brightest along its middle, fading toward the top and bottom edges and toward its back end.
        // Higher sharpness = a thinner bright part.
        private const int GlowTextureSize = 32;
        private const float GlowSharpness = 4f;
        private const string GlowSpriteName = "RocketTrailGlow";

        // Only this back part of the trail fades out; the rest, up to the rocket, stays at full brightness (1 = fade all along).
        private const float TrailFadePortion = 0.6f;

        // A star spends this part of its life popping up to full size.
        private const float StarGrowPortion = 0.3f;

        // A flame puff grows to this multiple of its size while it fades.
        private const float FlameGrowth = 1.8f;

        private static readonly Vector2 CenterPivot = new Vector2(0.5f, 0.5f);

        [Header("Trail (widths are in cells)")]
        [SerializeField] private Color trailShadowColor = new Color(0f, 0f, 0f, 0.45f);
        [SerializeField] private float trailShadowWidth = 1.1f;
        [SerializeField] private Color trailGlowColor = new Color(1f, 0.92f, 0.15f, 1f);
        [SerializeField] private float trailGlowWidth = 0.7f;
        [SerializeField] private Color trailCoreColor = new Color(1f, 1f, 0.85f, 1f);
        [SerializeField] private float trailCoreWidth = 0.3f;

        [Tooltip("How long each part of the trail stays after the rocket has passed (seconds). The oldest part disappears first, " +
                 "so this also sets the trail's length.")]
        [SerializeField] private float trailLifetime = 0.25f;

        [Tooltip("How many times per cell the rocket leaves a flame puff and stars behind.")]
        [SerializeField] private int emitsPerCell = 2;

        [Header("Flame (puffs left behind the rocket)")]
        [SerializeField] private Sprite flameSprite;
        [SerializeField] private Color flameInnerColor = new Color(1f, 0.97f, 0.55f, 1f);
        [SerializeField] private Color flameOuterColor = new Color(1f, 0.72f, 0.1f, 1f);

        [Tooltip("Flame puff size, in cells.")]
        [SerializeField] private float flameSize = 0.55f;

        [Tooltip("How long a flame puff lives, in seconds.")]
        [SerializeField] private float flameLifetime = 0.2f;

        [Header("Stars")]
        [SerializeField] private Sprite starSprite;
        [SerializeField] private Color starColor = new Color(1f, 1f, 0.85f, 1f);
        [SerializeField] private int starsPerEmit = 2;

        [Tooltip("Star size in cells (min, max).")]
        [SerializeField] private Vector2 starSize = new Vector2(0.1f, 0.2f);

        [Tooltip("How far from the trail's middle line a star can appear, in cells.")]
        [SerializeField] private float starSpread = 0.3f;

        [Tooltip("How long a star lives, in seconds (min, max).")]
        [SerializeField] private Vector2 starLifetime = new Vector2(0.3f, 0.55f);

        private Texture2D _glowTexture;
        private Sprite _glowSprite;

        private void Awake()
        {
            _glowTexture = CreateGlowTexture();

            // Pixels-per-unit = texture size, so the sprite is exactly 1x1 unit and easy to stretch.
            _glowSprite = Sprite.Create(_glowTexture, new Rect(0f, 0f, GlowTextureSize, GlowTextureSize), CenterPivot, GlowTextureSize);
            _glowSprite.name = GlowSpriteName;
        }

        private void OnDestroy()
        {
            // Made in code, so the scene doesn't clean them up for us.
            Destroy(_glowSprite);
            Destroy(_glowTexture);
        }

        /// <summary>Flies one rocket half in a straight line from 'from' to 'to' (board space), leaving its trail behind.</summary>
        /// <param name="cellWidth">Width of one board cell; all sizes of this effect are given in cells.</param>
        public void Launch(Sprite halfSprite, Vector3 from, Vector3 to, float duration, float cellWidth)
        {
            Vector3 path = to - from;
            float distance = path.magnitude;
            Vector3 forward = path / distance;

            float halfScale = HalfSizeInCells * cellWidth / halfSprite.bounds.size.x;
            SpriteRenderer half = CreateMaskedSprite(halfSprite, transform, from, halfScale, BoardSortingOrders.RocketHalves, Color.white);
            GameObject halfObject = half.gameObject;

            // The rocket half flies at a steady speed, leaving flames and stars behind it at even steps,
            // and is removed once it has left the board.
            Sequence flight = DOTween.Sequence().SetLink(halfObject);
            flight.Insert(0f, half.transform.DOLocalMove(to, duration).SetEase(Ease.Linear));

            int emitCount = Mathf.CeilToInt(distance / cellWidth * emitsPerCell);

            for (int i = 0; i < emitCount; i++)
            {
                float progress = (float)i / emitCount;
                Vector3 tail = from + forward * (distance * progress - cellWidth * TailOffset);
                flight.InsertCallback(duration * progress, () => EmitFlameAndStars(tail, forward, cellWidth));
            }

            flight.OnComplete(() => Destroy(halfObject));

            PlayTrail(from, forward, distance, duration, cellWidth);
        }

        /// <summary>
        /// The trail's front follows the rocket, and its back follows the same path 'trailLifetime' seconds later:
        /// the part left first disappears first, and the trail is gone shortly after the rocket.
        /// </summary>
        private void PlayTrail(Vector3 start, Vector3 forward, float distance, float flightDuration, float cellWidth)
        {
            Transform trail = CreateTrail(start, forward, cellWidth);
            GameObject trailObject = trail.gameObject;
            float trailDuration = flightDuration + trailLifetime;

            DOVirtual.Float(0f, trailDuration, trailDuration, elapsed =>
                {
                    float front = distance * Mathf.Clamp01(elapsed / flightDuration);
                    float back = distance * Mathf.Clamp01((elapsed - trailLifetime) / flightDuration);
                    StretchTrail(trail, start, forward, back, front);
                })
                .SetEase(Ease.Linear)
                .SetLink(trailObject)
                .OnComplete(() => Destroy(trailObject));
        }

        /// <summary>
        /// Three glow strips on one parent: a dark shadow, the yellow glow and a bright core.
        /// The parent is turned to face the flight direction; scaling it along X makes all three longer at once.
        /// </summary>
        private Transform CreateTrail(Vector3 start, Vector3 forward, float cellWidth)
        {
            GameObject trail = new GameObject("RocketTrail");
            Transform trailTransform = trail.transform;
            trailTransform.SetParent(transform, false);
            trailTransform.localPosition = start;
            trailTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg);
            trailTransform.localScale = new Vector3(0f, 1f, 1f);

            AddTrailStrip(trailTransform, trailShadowColor, trailShadowWidth * cellWidth, BoardSortingOrders.RocketTrailShadow);
            AddTrailStrip(trailTransform, trailGlowColor, trailGlowWidth * cellWidth, BoardSortingOrders.RocketTrailGlow);
            AddTrailStrip(trailTransform, trailCoreColor, trailCoreWidth * cellWidth, BoardSortingOrders.RocketTrailCore);
            return trailTransform;
        }

        /// <summary>One glow strip: 1 unit long (its parent stretches it) and 'width' tall.</summary>
        private void AddTrailStrip(Transform trail, Color color, float width, int sortingOrder)
        {
            SpriteRenderer strip = CreateMaskedSprite(_glowSprite, trail, Vector3.zero, 1f, sortingOrder, color);
            strip.transform.localScale = new Vector3(1f, width, 1f);
        }

        /// <summary>Lays the trail along the flight path, from 'back' to 'front' (distances from the launch point).</summary>
        private static void StretchTrail(Transform trail, Vector3 start, Vector3 forward, float back, float front)
        {
            trail.localPosition = start + forward * ((back + front) * 0.5f);
            trail.localScale = new Vector3(front - back, 1f, 1f);
        }

        private void EmitFlameAndStars(Vector3 tail, Vector3 forward, float cellWidth)
        {
            Vector3 side = new Vector3(-forward.y, forward.x, 0f);

            SpawnFlame(tail, cellWidth);

            for (int i = 0; i < starsPerEmit; i++)
            {
                // Scattered a little to the sides of the trail and a little further behind.
                Vector3 offset = side * (Random.Range(-starSpread, starSpread) * cellWidth)
                                 - forward * (Random.Range(0f, TailOffset) * cellWidth);
                SpawnStar(tail + offset, cellWidth);
            }
        }

        /// <summary>A flame puff that swells and fades where the rocket just was.</summary>
        private void SpawnFlame(Vector3 position, float cellWidth)
        {
            float scale = flameSize * cellWidth / flameSprite.bounds.size.x;
            Color color = Color.Lerp(flameInnerColor, flameOuterColor, Random.value);

            SpriteRenderer flame = CreateMaskedSprite(flameSprite, transform, position, scale, BoardSortingOrders.RocketFlames, color);
            flame.transform.localRotation = SpriteFactory.RandomRotation();

            GameObject flameObject = flame.gameObject;
            flame.transform.DOScale(scale * FlameGrowth, flameLifetime).SetEase(Ease.OutQuad).SetLink(flameObject);
            flame.DOFade(0f, flameLifetime)
                .SetEase(Ease.InQuad)
                .SetLink(flameObject)
                .OnComplete(() => Destroy(flameObject));
        }

        /// <summary>A star that pops up with a little bounce, twinkles, then fades.</summary>
        private void SpawnStar(Vector3 position, float cellWidth)
        {
            float size = Random.Range(starSize.x, starSize.y) * cellWidth / starSprite.bounds.size.x;
            float lifetime = Random.Range(starLifetime.x, starLifetime.y);

            SpriteRenderer star = CreateMaskedSprite(starSprite, transform, position, 0f, BoardSortingOrders.RocketStars, starColor);
            star.transform.localRotation = SpriteFactory.RandomRotation();

            GameObject starObject = star.gameObject;
            star.transform.DOScale(size, lifetime * StarGrowPortion).SetEase(Ease.OutBack).SetLink(starObject);
            star.DOFade(0f, lifetime)
                .SetEase(Ease.InQuad)
                .SetLink(starObject)
                .OnComplete(() => Destroy(starObject));
        }

        /// <summary>A sprite that is only visible inside the board mask, like everything a rocket leaves behind.</summary>
        private static SpriteRenderer CreateMaskedSprite(Sprite sprite, Transform parent, Vector3 localPosition, float scale, int sortingOrder, Color color)
        {
            SpriteRenderer spriteRenderer = SpriteFactory.Create(sprite, parent, localPosition, scale, sortingOrder);
            spriteRenderer.color = color;
            spriteRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            return spriteRenderer;
        }

        /// <summary>
        /// A white square texture for the trail: brightest along its middle row, fading smoothly toward the top and bottom
        /// edges, and over its back part toward its left side, which is the trail's back end (the right side is under the rocket).
        /// </summary>
        private static Texture2D CreateGlowTexture()
        {
            Texture2D texture = new Texture2D(GlowTextureSize, GlowTextureSize, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < GlowTextureSize; y++)
            {
                // -1 at the bottom edge, 0 in the middle, 1 at the top edge.
                float offset = (y + 0.5f) / GlowTextureSize * 2f - 1f;
                float across = Mathf.Exp(-offset * offset * GlowSharpness);

                for (int x = 0; x < GlowTextureSize; x++)
                {
                    // 0 at the back end, rising softly to full brightness by the end of the fading part.
                    float along = Mathf.SmoothStep(0f, 1f, (x + 0.5f) / GlowTextureSize / TrailFadePortion);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, across * along));
                }
            }

            texture.Apply();
            return texture;
        }
    }
}