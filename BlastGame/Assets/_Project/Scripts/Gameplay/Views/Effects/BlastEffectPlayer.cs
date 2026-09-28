using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// The look of a blast square (a TNT, or TNT + TNT). Over the blasted area: a shockwave ring, a bright starburst and
    /// a white-hot core (bottom to top). On every item the blast damages: tiny stars bursting from the item's centre.
    /// Like the other effect players, it only knows positions and sizes, nothing about the game rules.
    /// </summary>
    public class BlastEffectPlayer : MonoBehaviour
    {
        // Damage stars burst out evenly around the item's centre, each turned a little off its even direction (radians).
        private const float DamageStarAngleJitter = 0.3f;

        // The shortest a damage star flies, as a share of damageStarReach.
        private const float DamageStarMinReachShare = 0.5f;

        [Tooltip("The bright starburst at the centre. Sizes are relative to the blast area's width.")]
        [SerializeField] private ExpandingSprite flash =
            new ExpandingSprite(new Color(1f, 0.96f, 0.8f, 1f), new Vector2(0.6f, 2.2f), 0.45f, 25f);

        [Tooltip("The ring that races outward over the blast area. Sizes are relative to the blast area's width.")]
        [SerializeField] private ExpandingSprite shockwave =
            new ExpandingSprite(new Color(1f, 0.92f, 0.65f, 0.85f), new Vector2(0.2f, 1.5f), 0.35f, 0f);

        [Tooltip("A white-hot core at the very centre, gone quickly. Sizes are relative to the blast area's width.")]
        [SerializeField] private ExpandingSprite core =
            new ExpandingSprite(Color.white, new Vector2(0.4f, 1.1f), 0.3f, -30f);

        [Header("Damage stars (tiny sparkles from the centre of every item the blast damages)")]
        [SerializeField] private Sparkle damageStar =
            new Sparkle(new Color(1f, 1f, 0.9f, 1f), new Vector2(0.05f, 0.1f), new Vector2(0.25f, 0.4f));

        [Tooltip("Stars per cell the damaged item covers.")]
        [SerializeField] private int damageStarsPerCell = 4;

        [Tooltip("How far the stars fly from the item's centre, in cells. Keep it inside the item's break ring (which ends at about 0.45).")]
        [SerializeField] private float damageStarReach = 0.4f;

        /// <param name="localPosition">Centre of the blast, in board space.</param>
        /// <param name="areaWidth">Width of the blasted area in board units (5 cells for a TNT).</param>
        public void Play(Vector3 localPosition, float areaWidth)
        {
            shockwave.Play(transform, localPosition, areaWidth, BoardSortingOrders.BlastShockwave);
            flash.Play(transform, localPosition, areaWidth, BoardSortingOrders.BlastFlash);
            core.Play(transform, localPosition, areaWidth, BoardSortingOrders.BlastCore);
        }

        /// <summary>Tiny stars burst from the centre of an item the blast damaged, fly outward inside its break ring and fade.</summary>
        /// <param name="localPosition">Centre of the damaged item, in board space.</param>
        /// <param name="itemSize">How many cells the item covers.</param>
        /// <param name="cellWidth">Width of one board cell.</param>
        public void PlayDamageStars(Vector3 localPosition, Vector2Int itemSize, float cellWidth)
        {
            int count = damageStarsPerCell * itemSize.x * itemSize.y;
            float reach = damageStarReach * itemSize.x * cellWidth;

            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count + Random.Range(-DamageStarAngleJitter, DamageStarAngleJitter);
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Vector3 drift = direction * (reach * Random.Range(DamageStarMinReachShare, 1f));

                damageStar.Play(transform, localPosition, drift, cellWidth, BoardSortingOrders.BlastStars);
            }
        }
    }
}