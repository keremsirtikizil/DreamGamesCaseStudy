using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// The striped middle of a rocket sprite: a cylinder wound with slanted blue and white stripes, like a barber's pole.
    /// It knows where the middle sits on the sprite, which way its axis runs and how its stripes wind (all measured on the
    /// art), and draws them turned around the axis by any amount, so a rocket can spin its middle. Turning slides the
    /// stripes along their own slant, so they stay inclined; the light and gloss stay where they are, as on a real cylinder.
    /// With no turn (or whole stripes of turn) the drawing lines up with the art.
    /// </summary>
    [System.Serializable]
    public class StripedMiddle
    {
        /// <summary>Pixels per unit of the drawn stripes: the same as the rocket art, so they are just as sharp.</summary>
        public const float PixelsPerUnit = 100f;

        // Each pixel is the average of this many samples per side, so the stripe edges are smooth.
        private const int SamplesPerSide = 2;

        private const float FullTurn = 2f * Mathf.PI;

        // The side turned away from the light is this bright; the lit side is fully bright.
        private const float Shadow = 0.7f;

        // A soft white gloss where the surface faces the light most: how strong, and how wide (radians around the cylinder).
        private const float Gloss = 0.2f;
        private const float GlossWidth = 0.3f;

        [Tooltip("Where the striped middle is on the rocket sprite, in the sprite's own units (0,0 = the sprite's centre).")]
        [SerializeField] private Rect area;

        [Tooltip("On for a horizontal rocket (axis left-right), off for a vertical one (axis up-down).")]
        [SerializeField] private bool axisIsHorizontal = true;

        [Tooltip("How many blue-and-white stripe pairs would fit all the way around the middle (only the front half shows). Measured on the art.")]
        [SerializeField] private float stripesAround = 4.2f;

        [Tooltip("How far the stripes wind from one end of the middle to the other, in stripes: their slant. The sign sets which way they lean. Measured on the art.")]
        [SerializeField] private float twist = -0.635f;

        [Tooltip("Where the stripes sit when the rocket rests, in stripes (0 to 1), so the drawn stripes line up with the art. Measured on the art.")]
        [Range(0f, 1f)]
        [SerializeField] private float phase = 0.067f;

        [Tooltip("Where across the middle the light shines brightest: -1 = bottom (or left) edge, 0 = centre, 1 = top (or right) edge.")]
        [Range(-0.95f, 0.95f)]
        [SerializeField] private float highlightAt = 0.45f;

        [SerializeField] private Color blue = new Color(0.16f, 0.29f, 0.98f, 1f);
        [SerializeField] private Color white = new Color(0.88f, 0.95f, 0.98f, 1f);
        [SerializeField] private Color outline = new Color(0.04f, 0.08f, 0.31f, 1f);

        [Tooltip("The part of each stripe pair taken by the thin dark outline along the lower edge of the blue.")]
        [Range(0f, 0.2f)]
        [SerializeField] private float outlineShare = 0.04f;

        [Tooltip("The part of each stripe pair that is blue (after the outline); the rest is white.")]
        [Range(0.1f, 0.9f)]
        [SerializeField] private float blueShare = 0.465f;

        public StripedMiddle()
        {
        }

        public StripedMiddle(Rect area, bool axisIsHorizontal, float stripesAround, float twist, float phase, float highlightAt)
        {
            this.area = area;
            this.axisIsHorizontal = axisIsHorizontal;
            this.stripesAround = stripesAround;
            this.twist = twist;
            this.phase = phase;
            this.highlightAt = highlightAt;
        }

        /// <summary>The middle's centre on the rocket sprite, in the sprite's own units.</summary>
        public Vector2 Center => area.center;

        public int PixelWidth => Mathf.Max(1, Mathf.RoundToInt(area.width * PixelsPerUnit));
        public int PixelHeight => Mathf.Max(1, Mathf.RoundToInt(area.height * PixelsPerUnit));

        /// <summary>
        /// The amount of turning nearest to 'turns' (at least one stripe's worth) after which every stripe is exactly where
        /// it started: a spin of that much stops with the stripes back where the art has them.
        /// </summary>
        public float ToWholeStripes(float turns)
        {
            float stripes = Mathf.Max(1f, Mathf.Round(turns * stripesAround));
            return stripes / stripesAround;
        }

        /// <summary>
        /// Draws the middle turned 'turns' full turns around its axis into 'pixels', which holds PixelWidth x PixelHeight
        /// pixels row by row from the bottom.
        /// </summary>
        public void Draw(Color32[] pixels, float turns)
        {
            int width = PixelWidth;
            int height = PixelHeight;
            float highlightAngle = Mathf.Asin(highlightAt);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color sum = Color.clear;

                    for (int sampleY = 0; sampleY < SamplesPerSide; sampleY++)
                    {
                        for (int sampleX = 0; sampleX < SamplesPerSide; sampleX++)
                        {
                            // 0 to 1 across the drawn area, left to right and bottom to top.
                            float u = (x + (sampleX + 0.5f) / SamplesPerSide) / width;
                            float v = (y + (sampleY + 0.5f) / SamplesPerSide) / height;

                            float along = axisIsHorizontal ? u : v;
                            float across = (axisIsHorizontal ? v : u) * 2f - 1f;
                            sum += GetColor(along, across, turns, highlightAngle);
                        }
                    }

                    pixels[y * width + x] = sum / (SamplesPerSide * SamplesPerSide);
                }
            }
        }

        /// <summary>
        /// The colour at 'along' (0 to 1 from one end of the middle to the other) and 'across' (-1 to 1 from the bottom or
        /// left edge of the cylinder to the top or right edge), with the stripes turned 'turns' full turns.
        /// </summary>
        private Color GetColor(float along, float across, float turns, float highlightAngle)
        {
            // How far around the cylinder this point is: 0 facing the viewer, ±90° at its edges. Stripes near the edges
            // look squeezed, like on a real cylinder.
            float angle = Mathf.Asin(across);

            // Which stripe this point is on, and where inside it (0 to 1). The twist leans the stripes along the middle;
            // turning the cylinder slides every stripe along that same slant.
            float stripe = stripesAround * (angle / FullTurn + turns) + twist * along + phase;
            float position = stripe - Mathf.Floor(stripe);

            // Going around: the dark outline, then the blue, then the white.
            Color color = position < outlineShare ? outline
                : position < outlineShare + blueShare ? blue
                : white;

            // Fully lit where the surface faces the light, darker toward the far side, with a soft gloss where it faces it most.
            float facing = Mathf.Max(0f, Mathf.Cos(angle - highlightAngle));
            color *= Mathf.Lerp(Shadow, 1f, facing);

            float glossDistance = (angle - highlightAngle) / GlossWidth;
            color = Color.Lerp(color, Color.white, Gloss * Mathf.Exp(-glossDistance * glossDistance));
            color.a = 1f;
            return color;
        }
    }
}