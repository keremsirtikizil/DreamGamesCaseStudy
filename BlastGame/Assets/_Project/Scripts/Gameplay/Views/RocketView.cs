using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// A rocket on the board. When a merge creates it, it pops in while its striped middle spins around its own axis and
    /// slows to a stop exactly where the art has its stripes, a bright shine flashes over it and stars burst out around it.
    /// Nothing of this plays when it is set off, and rockets that start in the level just sit there.
    /// </summary>
    public class RocketView : ItemView
    {
        // Drawn over the rocket in this order: first the spinning stripes, then the shine.
        private const int MiddleSortingOffset = 1;
        private const int ShineSortingOffset = 2;

        // The shine brightens during this part of its time, then fades for the rest.
        private const float ShineRisePortion = 0.15f;

        private const string MiddleSpriteName = "RocketSpinningMiddle";

        private static readonly Vector2 CenterPivot = new Vector2(0.5f, 0.5f);

        [Header("Spinning middle (measured on the rocket art)")]
        [SerializeField] private StripedMiddle horizontalMiddle =
            new StripedMiddle(new Rect(-0.25f, -0.355f, 0.49f, 0.72f), true, 4.2f, -0.635f, 0.067f, 0.45f);

        [SerializeField] private StripedMiddle verticalMiddle =
            new StripedMiddle(new Rect(-0.35f, -0.23f, 0.72f, 0.35f), false, 4.4f, 0.469f, 0.525f, -0.4f);

        [Tooltip("About how many full turns the middle spins. It is rounded to whole stripes, so it stops exactly where the art's stripes are.")]
        [SerializeField] private float spinTurns = 1.5f;

        [Tooltip("How long the spin takes, in seconds. It starts fast and slows down smoothly to a stop.")]
        [SerializeField] private float spinDuration = 0.6f;

        [Tooltip("Once stopped (lined up with the art), how long the drawn stripes take to fade into the rocket's own, in seconds.")]
        [SerializeField] private float settleDuration = 0.1f;

        [Header("Shine")]
        [Tooltip("Material for the bright copy of the rocket that flashes over it. An additive one (AdditiveGlow) makes it glow.")]
        [SerializeField] private Material shineMaterial;

        [Tooltip("How bright the shine gets at its peak (0 to 1).")]
        [Range(0f, 1f)]
        [SerializeField] private float shineStrength = 0.9f;

        [Tooltip("How much bigger than the rocket the shine grows while it fades.")]
        [SerializeField] private float shineGrowth = 1.15f;

        [Tooltip("How long the shine lasts, in seconds.")]
        [SerializeField] private float shineDuration = 0.4f;

        [Header("Stars")]
        [SerializeField] private Sparkle star =
            new Sparkle(Color.white, new Vector2(0.08f, 0.16f), new Vector2(0.35f, 0.6f), 0.4f);

        [SerializeField] private int starCount = 10;

        [Tooltip("How far the stars fly out from the rocket's centre, in cells.")]
        [SerializeField] private float starReach = 0.7f;

        private float _width;

        public override bool CanShow(Item item)
        {
            return item is Rocket;
        }

        public override void Show(Item item, Sprite sprite, float width)
        {
            base.Show(item, sprite, width);
            _width = width;
        }

        /// <summary>
        /// Pops in like any new special item, taking exactly as long, so the board's timing stays the same. At the same
        /// moment its middle starts to spin, it shines and stars burst out; those play on by themselves.
        /// </summary>
        public override Tween PlayAppear()
        {
            Sequence appear = DOTween.Sequence();
            appear.Append(base.PlayAppear());
            appear.InsertCallback(0f, PlayCreationEffects);
            return appear;
        }

        private void PlayCreationEffects()
        {
            SpinMiddle();
            FlashShine();
            BurstStars();
        }

        /// <summary>The settings for this rocket's middle: the horizontal and vertical rocket art differ.</summary>
        private StripedMiddle GetMiddle()
        {
            return Item is Rocket rocket && rocket.Direction == RocketDirection.Vertical ? verticalMiddle : horizontalMiddle;
        }

        /// <summary>
        /// Lays drawn stripes over the rocket's middle (lined up with the art) and turns them around its axis, fast at first
        /// and slowing down, by a whole number of stripes, so they stop exactly where the art has them. Then they fade into
        /// the rocket's own middle.
        /// </summary>
        private void SpinMiddle()
        {
            StripedMiddle middle = GetMiddle();
            int width = middle.PixelWidth;
            int height = middle.PixelHeight;
            float endTurns = middle.ToWholeStripes(spinTurns);

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), CenterPivot, StripedMiddle.PixelsPerUnit);
            sprite.name = MiddleSpriteName;

            Color32[] pixels = new Color32[width * height];
            DrawMiddle(middle, texture, pixels, 0f);

            // A child of the rocket, so it pops, falls and is deleted together with it.
            SpriteRenderer stripes = SpriteFactory.Create(sprite, transform, middle.Center, 1f,
                MainRenderer.sortingOrder + MiddleSortingOffset);
            stripes.maskInteraction = MainRenderer.maskInteraction;
            GameObject stripesObject = stripes.gameObject;

            Sequence spin = DOTween.Sequence().SetLink(gameObject);
            spin.Append(DOVirtual.Float(0f, endTurns, spinDuration, turns => DrawMiddle(middle, texture, pixels, turns))
                .SetEase(Ease.OutCubic));
            spin.Append(stripes.DOFade(0f, settleDuration));

            // The texture and sprite are made in code, so nothing else deletes them. This runs when the spin ends,
            // and also if it is cut short because the rocket was deleted first.
            spin.OnKill(() =>
            {
                if (stripesObject != null)
                    Destroy(stripesObject);

                Destroy(sprite);
                Destroy(texture);
            });
        }

        private static void DrawMiddle(StripedMiddle middle, Texture2D texture, Color32[] pixels, float turns)
        {
            middle.Draw(pixels, turns);
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        /// <summary>A bright copy of the rocket flashes over it and swells a little while it fades.</summary>
        private void FlashShine()
        {
            SpriteRenderer shine = SpriteFactory.Create(MainRenderer.sprite, transform, Vector3.zero, 1f,
                MainRenderer.sortingOrder + ShineSortingOffset);
            shine.maskInteraction = MainRenderer.maskInteraction;
            shine.color = new Color(1f, 1f, 1f, 0f);

            if (shineMaterial != null)
                shine.sharedMaterial = shineMaterial;

            Transform shineTransform = shine.transform;
            GameObject shineObject = shine.gameObject;
            float riseDuration = shineDuration * ShineRisePortion;

            Sequence flash = DOTween.Sequence().SetLink(shineObject);
            flash.Append(shine.DOFade(shineStrength, riseDuration));
            flash.Append(shine.DOFade(0f, shineDuration - riseDuration).SetEase(Ease.InQuad));
            flash.Insert(0f, shineTransform.DOScale(shineGrowth, shineDuration).SetEase(Ease.OutQuad));
            flash.OnComplete(() => Destroy(shineObject));
        }

        /// <summary>
        /// Stars burst out all around the rocket. They belong to the board, not the rocket, so they stay where they are
        /// if the rocket falls.
        /// </summary>
        private void BurstStars()
        {
            star.PlayBurst(transform.parent, transform.localPosition, starCount, starReach * _width, _width,
                BoardSortingOrders.BreakStars);
        }
    }
}