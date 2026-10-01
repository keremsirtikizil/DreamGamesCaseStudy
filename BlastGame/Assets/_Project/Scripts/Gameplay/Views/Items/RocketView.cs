using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// A rocket on the board. When a merge creates it, its striped middle spins around its own axis and slows to a stop
    /// exactly where the art has its stripes, along with the shine and stars of every new special item.
    /// </summary>
    public class RocketView : SpecialItemView
    {
        // The spinning stripes are drawn just above the rocket (and below the shine).
        private const int MiddleSortingOffset = 1;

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

        public override bool CanShow(Item item)
        {
            return item is Rocket;
        }

        /// <summary>A new rocket also spins its striped middle to a stop.</summary>
        protected override void PlayCreationEffects()
        {
            base.PlayCreationEffects();
            SpinMiddle();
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
    }
}