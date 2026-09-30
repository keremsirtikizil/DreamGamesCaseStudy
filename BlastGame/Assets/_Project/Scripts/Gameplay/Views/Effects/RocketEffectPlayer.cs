using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Flies rocket halves across the board and on off the screen, leaving a glowing trail that ends softly,
    /// a waving rocket flame whose end breaks up loose and unordered like real fire, tiny stars drifting out behind the
    /// flame, and twinkling stars along the trail.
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
        // Higher sharpness = a thinner bright part. Big enough for the trail's narrowing end to stay smooth.
        private const int GlowTextureSize = 64;
        private const float GlowSharpness = 3f;
        private const string GlowSpriteName = "RocketTrailGlow";

        // Only this back part of the trail fades out; the rest, up to the rocket, stays at full brightness (1 = fade all along).
        private const float TrailFadePortion = 0.5f;

        // Over its fading part the trail also narrows a little, to this share of its width at the very back,
        // so it ends softly instead of at full width, without becoming a needle.
        private const float TrailTipWidth = 0.6f;

        // A flame puff keeps getting longer as it trails back, up to this multiple of its size.
        private const float FlameGrowth = 1.8f;

        // A flame puff is this much longer than it is wide, stretched along the flight.
        private const float FlameStretch = 1.3f;

        // A flame puff's thickness, as a multiple of its size: it shoots out of the nozzle thin, is thickest a little before
        // halfway through its life, and narrows only slightly after that as it breaks up and fades,
        // so the flame's end stays a loose, wide flicker instead of a point.
        private const float FlameNozzleWidth = 0.4f;
        private const float FlameMiddleWidth = 1.5f;
        private const float FlameEndWidth = 1.2f;
        private const float FlameThickestAt = 0.4f;

        // A flame puff turns from its nozzle colour to its main colour over this first part of its life.
        private const float FlameColorTurnPortion = 0.35f;

        // Over its life a flame puff trails this far back behind the rocket, in cells.
        private const float FlameDrift = 0.35f;

        // A swaying flame puff leans up to this many degrees with the shared wave.
        private const float FlameLean = 15f;

        // While its length pulses, its width pulses this share as much, the other way (longer = thinner).
        private const float WidthFlickerShare = 0.5f;

        // Toward its end every flame puff also flickers on its own, this many times as fast as the shared wave
        // (a random speed in between), so the flame's end waves unordered like real fire.
        private const float MinWildSpeed = 1.5f;
        private const float MaxWildSpeed = 2.5f;

        // How much that wild flicker makes a puff lean (degrees) and pulse (share of its size) by its end.
        private const float WildLean = 25f;
        private const float WildPulse = 0.3f;

        // Flame stars drift out behind the flame, up to this many degrees to either side.
        private const float FlameStarSpreadAngle = 60f;

        // The shortest flame star drift, as a share of 'flameStarSpread'.
        private const float MinFlameStarSpreadShare = 0.5f;

        private static readonly Vector2 CenterPivot = new Vector2(0.5f, 0.5f);

        [Header("Trail (widths are in cells)")]
        [SerializeField] private Color trailShadowColor = new Color(0f, 0f, 0f, 0.45f);
        [SerializeField] private float trailShadowWidth = 1.1f;
        [SerializeField] private Color trailGlowColor = new Color(1f, 0.95f, 0.15f, 1f);
        [SerializeField] private float trailGlowWidth = 0.7f;
        [SerializeField] private Color trailCoreColor = new Color(1f, 1f, 0.85f, 1f);
        [SerializeField] private float trailCoreWidth = 0.36f;

        [Tooltip("How long each part of the trail stays after the rocket has passed (seconds). The oldest part disappears first, " +
                 "so this also sets the trail's length.")]
        [SerializeField] private float trailLifetime = 0.25f;

        [Tooltip("How many times per cell the rocket leaves a flame puff and stars behind.")]
        [SerializeField] private int emitsPerCell = 2;

        [Header("Flame (puffs left behind the rocket)")]
        [SerializeField] private Sprite flameSprite;

        [Tooltip("The flame's colour right at the nozzle: a touch of red.")]
        [SerializeField] private Color flameNozzleColor = new Color(1f, 0.55f, 0.15f, 1f);

        [Tooltip("The yellow the flame quickly turns into after leaving the nozzle.")]
        [SerializeField] private Color flameColor = new Color(1f, 0.95f, 0.4f, 1f);

        [Tooltip("Flame puff size, in cells. At its thickest a puff is 1.5 times this wide.")]
        [SerializeField] private float flameSize = 0.55f;

        [Tooltip("How long a flame puff lives, in seconds. Longer = a longer flame with a longer, wilder end.")]
        [SerializeField] private float flameLifetime = 0.2f;

        [Tooltip("How far the flame sways from side to side, in cells. Its tip sways the most, like a real flame.")]
        [SerializeField] private float flameSway = 0.12f;

        [Tooltip("How much the flame's length and width pulse as it waves (0 = steady, 0.5 = a lot).")]
        [SerializeField] private float flameFlicker = 0.2f;

        [Tooltip("How many times a second the flame sways from side to side. Lower = a slower, calmer wave.")]
        [SerializeField] private float flameFlickerSpeed = 5f;

        [Tooltip("How loose and unordered the flame's end gets, in cells: toward its end every part flickers, leans and " +
                 "scatters on its own, like the tip of a real fire. 0 = the whole flame waves as one, all the way.")]
        [SerializeField] private float flameWildness = 0.2f;

        [Header("Flame stars (tiny stars drifting out behind the flame)")]
        [SerializeField] private Sparkle flameStar =
            new Sparkle(Color.white, new Vector2(0.05f, 0.1f), new Vector2(0.25f, 0.35f), 0.3f);

        [SerializeField] private int flameStarsPerPuff = 2;

        [Tooltip("How far the flame stars drift out behind the flame over their life, in cells. Smaller = a slower spread.")]
        [SerializeField] private float flameStarSpread = 0.2f;

        [Header("Stars (along the trail)")]
        [SerializeField] private Sparkle star =
            new Sparkle(new Color(1f, 1f, 0.85f, 1f), new Vector2(0.1f, 0.2f), new Vector2(0.3f, 0.55f));

        [SerializeField] private int starsPerEmit = 2;

        [Tooltip("How far from the trail's middle line a star can appear, in cells.")]
        [SerializeField] private float starSpread = 0.3f;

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

        /// <summary>
        /// Flies one rocket half from 'from' (board space) along 'direction' at one cell per 'secondsPerCell',
        /// leaving its trail behind, until it has completely left the screen.
        /// </summary>
        /// <param name="direction">The direction of flight in board space, one unit long.</param>
        /// <param name="cellWidth">Width of one board cell; the speed and all sizes of this effect are given in cells.</param>
        public void Launch(Sprite halfSprite, Vector3 from, Vector3 direction, float secondsPerCell, float cellWidth)
        {
            float halfScale = HalfSizeInCells * cellWidth / halfSprite.bounds.size.x;
            SpriteRenderer half = CreateEffectSprite(halfSprite, transform, from, halfScale, BoardSortingOrders.RocketHalves, Color.white);
            GameObject halfObject = half.gameObject;

            // It flies on past the board until even its far end is beyond the edge of the screen.
            Rect screen = ScreenBounds.GetLocalRect(transform, half.bounds.extents.magnitude);
            float distance = GetDistanceToLeave(from, direction, screen);

            // Only possible if it started off-screen already: there is nothing to show.
            if (distance <= 0f)
            {
                Destroy(halfObject);
                return;
            }

            float duration = distance / cellWidth * secondsPerCell;
            Vector3 to = from + direction * distance;

            // The rocket half flies at a steady speed, leaving flames and stars behind it at even steps,
            // and is removed once it has left the screen.
            Sequence flight = DOTween.Sequence().SetLink(halfObject);
            flight.Insert(0f, half.transform.DOLocalMove(to, duration).SetEase(Ease.Linear));

            // All flame puffs of this half follow one shared sway rhythm (starting at a random point),
            // so together they wave as one flame near the nozzle instead of each jittering on its own.
            float flameRhythmStart = Random.Range(0f, 2f * Mathf.PI);
            int emitCount = Mathf.CeilToInt(distance / cellWidth * emitsPerCell);

            for (int i = 0; i < emitCount; i++)
            {
                float progress = (float)i / emitCount;
                float emitTime = duration * progress;
                Vector3 tail = from + direction * (distance * progress - cellWidth * TailOffset);
                float flameRhythm = GetFlameRhythm(flameRhythmStart, emitTime);
                flight.InsertCallback(emitTime, () => EmitFlameAndStars(tail, direction, cellWidth, flameRhythm));
            }

            flight.OnComplete(() => Destroy(halfObject));

            PlayTrail(from, direction, distance, duration, cellWidth);
        }

        /// <summary>How far to travel from 'from' along 'direction' to cross the edge of 'area' and be outside it.</summary>
        private static float GetDistanceToLeave(Vector3 from, Vector3 direction, Rect area)
        {
            float distance = float.MaxValue;

            if (direction.x > 0f)
                distance = Mathf.Min(distance, (area.xMax - from.x) / direction.x);
            else if (direction.x < 0f)
                distance = Mathf.Min(distance, (area.xMin - from.x) / direction.x);

            if (direction.y > 0f)
                distance = Mathf.Min(distance, (area.yMax - from.y) / direction.y);
            else if (direction.y < 0f)
                distance = Mathf.Min(distance, (area.yMin - from.y) / direction.y);

            return distance < float.MaxValue ? distance : 0f;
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
            SpriteRenderer strip = CreateEffectSprite(_glowSprite, trail, Vector3.zero, 1f, sortingOrder, color);
            strip.transform.localScale = new Vector3(1f, width, 1f);
        }

        /// <summary>Lays the trail along the flight path, from 'back' to 'front' (distances from the launch point).</summary>
        private static void StretchTrail(Transform trail, Vector3 start, Vector3 forward, float back, float front)
        {
            trail.localPosition = start + forward * ((back + front) * 0.5f);
            trail.localScale = new Vector3(front - back, 1f, 1f);
        }

        /// <summary>At the rocket's tail: a flame puff with tiny stars drifting out behind it, and a few stars along the trail.</summary>
        /// <param name="flameRhythm">Where the rocket's shared flame rhythm is at this moment (see GetFlameRhythm).</param>
        private void EmitFlameAndStars(Vector3 tail, Vector3 forward, float cellWidth, float flameRhythm)
        {
            Vector3 side = new Vector3(-forward.y, forward.x, 0f);

            SpawnFlame(tail, forward, side, cellWidth, flameRhythm);
            SprayFlameStars(tail, forward, cellWidth);

            for (int i = 0; i < starsPerEmit; i++)
            {
                // Scattered a little to the sides of the trail and a little further behind.
                Vector3 offset = side * (Random.Range(-starSpread, starSpread) * cellWidth)
                                 - forward * (Random.Range(0f, TailOffset) * cellWidth);
                star.Play(transform, tail + offset, Vector3.zero, cellWidth, BoardSortingOrders.RocketStars);
            }
        }

        /// <summary>
        /// A flame puff that moves like part of a real rocket flame. It shoots out of the nozzle thin and with a touch of red,
        /// quickly turns yellow, swells to its thickest a little before halfway through its life, then breaks up and fades,
        /// all while it trails back behind the rocket and gets longer. The rocket moves on meanwhile, so along the flame this
        /// reads as: a thin reddish jet at the nozzle, thick and yellow in the middle, a loose flickering end.
        /// Near the nozzle it waves with the rocket's shared rhythm, so the flame's body waves as one; toward its end its own
        /// faster, random flicker takes over (it leans, pulses and drifts to one side on its own), so the end waves unordered
        /// like real fire. It is mirrored at random both ways so the texture doesn't repeat. Skipped if no flame sprite is set.
        /// </summary>
        /// <param name="rhythmAtBirth">Where the rocket's shared flame rhythm is when this puff is born.</param>
        private void SpawnFlame(Vector3 position, Vector3 forward, Vector3 side, float cellWidth, float rhythmAtBirth)
        {
            if (flameSprite == null)
                return;

            float scale = flameSize * cellWidth / flameSprite.bounds.size.x;

            // Starts at scale 0; its first update gives it its shape.
            SpriteRenderer flame = CreateEffectSprite(flameSprite, transform, position, 0f, BoardSortingOrders.RocketFlames, flameNozzleColor);
            Transform flameTransform = flame.transform;
            GameObject flameObject = flame.gameObject;

            float flightAngle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            float mirrorAlong = Random.value < 0.5f ? -1f : 1f;
            float mirrorAcross = Random.value < 0.5f ? -1f : 1f;

            // Its own wild flicker: faster than the shared wave, from a random point in its rhythm,
            // plus the side it drifts off to as it breaks up.
            float wildRhythmStart = Random.Range(0f, 2f * Mathf.PI);
            float wildSpeed = flameFlickerSpeed * Random.Range(MinWildSpeed, MaxWildSpeed);
            float scatter = Random.Range(-1f, 1f);

            DOVirtual.Float(0f, 1f, flameLifetime, progress =>
                {
                    float age = progress * flameLifetime;

                    // The shared wave; a quarter beat later the length pulses, so it stretches out as it swings through the middle.
                    float rhythm = GetFlameRhythm(rhythmAtBirth, age);
                    float sway = Mathf.Sin(rhythm);
                    float pulse = Mathf.Cos(rhythm);

                    // Its own wild flicker: nothing at the nozzle, taking over toward its end.
                    float wildShare = progress * progress;
                    float wildRhythm = wildRhythmStart + age * wildSpeed * 2f * Mathf.PI;
                    float wildSway = (Mathf.Sin(wildRhythm) + scatter) * wildShare;
                    float wildPulse = Mathf.Cos(wildRhythm) * wildShare;

                    // It keeps getting longer as it trails back (fast at first, then slower).
                    float length = scale * FlameStretch * Mathf.Lerp(1f, FlameGrowth, 1f - (1f - progress) * (1f - progress));
                    float thickness = scale * GetFlameThickness(progress);
                    float flicker = flameFlicker * pulse + WildPulse * wildPulse;

                    flameTransform.localPosition = position
                                                   - forward * (FlameDrift * cellWidth * progress)
                                                   + side * ((sway * flameSway * progress + wildSway * flameWildness) * cellWidth);
                    flameTransform.localRotation = Quaternion.Euler(0f, 0f, flightAngle + sway * FlameLean + wildSway * WildLean);
                    flameTransform.localScale = new Vector3(
                        mirrorAlong * length * (1f + flicker),
                        mirrorAcross * thickness * (1f - flicker * WidthFlickerShare),
                        1f);

                    // A touch of red at the nozzle turning quickly to yellow; it fades out slowly at first, faster at the end.
                    Color color = Color.Lerp(flameNozzleColor, flameColor, progress / FlameColorTurnPortion);
                    color.a *= 1f - progress * progress;
                    flame.color = color;
                })
                .SetEase(Ease.Linear)
                .SetLink(flameObject)
                .OnComplete(() => Destroy(flameObject));
        }

        /// <summary>
        /// A flame puff's thickness (a multiple of its size) at 'progress' through its life: thin out of the nozzle,
        /// swelling smoothly to its thickest, then narrowing only slightly while it breaks up, so the end is never a point.
        /// </summary>
        private static float GetFlameThickness(float progress)
        {
            if (progress < FlameThickestAt)
                return Mathf.Lerp(FlameNozzleWidth, FlameMiddleWidth, Mathf.SmoothStep(0f, 1f, progress / FlameThickestAt));

            return Mathf.Lerp(FlameMiddleWidth, FlameEndWidth, (progress - FlameThickestAt) / (1f - FlameThickestAt));
        }

        /// <summary>The flame's shared sway rhythm 'seconds' after 'start' (in radians; one full sway is 2π).</summary>
        private float GetFlameRhythm(float start, float seconds)
        {
            return start + seconds * flameFlickerSpeed * 2f * Mathf.PI;
        }

        /// <summary>
        /// Tiny white stars drift slowly out behind the flame, backward and to the sides, stay bright for a moment,
        /// then vanish quickly.
        /// </summary>
        private void SprayFlameStars(Vector3 position, Vector3 forward, float cellWidth)
        {
            for (int i = 0; i < flameStarsPerPuff; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, 0f, Random.Range(-FlameStarSpreadAngle, FlameStarSpreadAngle)) * -forward;
                Vector3 drift = direction * (Random.Range(MinFlameStarSpreadShare, 1f) * flameStarSpread * cellWidth);
                flameStar.Play(transform, position, drift, cellWidth, BoardSortingOrders.RocketStars);
            }
        }

        /// <summary>A tinted sprite for the rocket effect. Not clipped by the board mask, so it stays visible off the board.</summary>
        private static SpriteRenderer CreateEffectSprite(Sprite sprite, Transform parent, Vector3 localPosition, float scale, int sortingOrder, Color color)
        {
            SpriteRenderer spriteRenderer = SpriteFactory.Create(sprite, parent, localPosition, scale, sortingOrder);
            spriteRenderer.color = color;
            return spriteRenderer;
        }

        /// <summary>
        /// A white square texture for the trail: brightest along its middle row and fading smoothly toward the top and bottom
        /// edges. Over its back part (its left side, the trail's back end; the right side is under the rocket) it fades out
        /// and narrows a little at the same time, so the trail ends softly.
        /// </summary>
        private static Texture2D CreateGlowTexture()
        {
            Texture2D texture = new Texture2D(GlowTextureSize, GlowTextureSize, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            for (int x = 0; x < GlowTextureSize; x++)
            {
                // 0 at the back end, rising softly to 1 by the end of the fading part.
                float along = Mathf.SmoothStep(0f, 1f, (x + 0.5f) / GlowTextureSize / TrailFadePortion);

                // A little narrower toward the back end.
                float width = Mathf.Lerp(TrailTipWidth, 1f, along);

                // It narrows faster than it fades, so the end stays visible for a moment.
                float fade = Mathf.Sqrt(along);

                for (int y = 0; y < GlowTextureSize; y++)
                {
                    // -1 at the bottom edge, 0 in the middle, 1 at the top edge, measured against the width here.
                    float offset = ((y + 0.5f) / GlowTextureSize * 2f - 1f) / width;
                    float across = Mathf.Exp(-offset * offset * GlowSharpness);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, across * fade));
                }
            }

            texture.Apply();
            return texture;
        }
    }
}