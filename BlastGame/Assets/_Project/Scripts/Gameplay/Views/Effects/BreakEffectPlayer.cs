using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Breaks an item on screen: a ring at its centre, fragments thrown out that hop, spin and fall off the screen,
    /// and (when asked) tiny stars bursting from the centre. Used when items break or visibly crack.
    /// It only knows particle sets and positions, nothing about items.
    /// </summary>
    public class BreakEffectPlayer : MonoBehaviour
    {
        // Random-burst chunks vary a little in size so they don't all look identical.
        private const float MinRandomSize = 0.75f;
        private const float MaxRandomSize = 1.2f;

        // Fragments start anywhere within this distance of the item's centre (board units, per cell the item covers).
        private const float StartSpread = 0.3f;

        // Fragments start slightly tilted (degrees).
        private const float MaxStartTilt = 20f;

        // Stars burst out evenly around the centre, each turned a little off its even direction (radians).
        private const float StarAngleJitter = 0.3f;

        // The shortest a star flies, as a share of starReach.
        private const float StarMinReachShare = 0.5f;

        [Tooltip("A ring at the centre of every break, under the fragments. It starts small and grows. " +
                 "Sizes are relative to the item's width.")]
        [SerializeField] private ExpandingSprite puff =
            new ExpandingSprite(new Color(1f, 1f, 1f, 0.9f), new Vector2(0.5f, 1.1f), 0.35f, 30f);

        [Tooltip("Random Burst sets: fragments per cell the item covers (a 2x2 item gets 4 times as many).")]
        [SerializeField] private int fragmentsPerCell = 5;

        [Header("Thrown fragments (they fall off the screen; gravity is DebrisMotion.Gravity)")]
        [Tooltip("How fast fragments fly sideways, in units per second (min, max). Each goes left or right at random.")]
        [SerializeField] private Vector2 sidewaysSpeed = new Vector2(0.5f, 2.5f);

        [Tooltip("How fast fragments are thrown upward, in units per second (min, max). Higher = a bigger hop before they fall.")]
        [SerializeField] private Vector2 launchSpeed = new Vector2(2f, 5f);

        [Tooltip("The fastest a fragment spins, in degrees per second (either way).")]
        [SerializeField] private float maxSpinSpeed = 720f;

        [Header("Stars (tiny sparkles bursting from the centre, inside the ring)")]
        [SerializeField] private Sparkle star =
            new Sparkle(Color.white, new Vector2(0.05f, 0.1f), new Vector2(0.25f, 0.4f));

        [Tooltip("Stars per cell the item covers.")]
        [SerializeField] private int starsPerCell = 4;

        [Tooltip("How far the stars fly from the item's centre, in cells. Keep it inside the ring.")]
        [SerializeField] private float starReach = 0.4f;

        /// <summary>
        /// Breaks an item of 'itemSize' cells at 'localPosition' (board space): a ring, the set's fragments on top,
        /// and tiny stars from its centre if 'withStars'. An empty set shows nothing (items that have effects of their own use one).
        /// </summary>
        /// <param name="cellWidth">Width of one board cell, so the ring and stars fit the item.</param>
        public void Play(ParticleSet particles, Vector3 localPosition, Vector2Int itemSize, float cellWidth, bool withStars)
        {
            if (particles == null || particles.IsEmpty)
                return;

            puff.Play(transform, localPosition, itemSize.x * cellWidth, BoardSortingOrders.BreakPuffs);

            if (withStars)
                BurstStars(localPosition, itemSize, cellWidth);

            if (particles.Mode == ParticleSpawnMode.EachPieceOnce)
            {
                // Distinct pieces of one object: each appears once, at its real size.
                for (int i = 0; i < particles.Sprites.Count; i++)
                    ThrowFragment(particles.Sprites[i], particles.Scale, RandomPointInside(localPosition, itemSize));

                return;
            }

            int count = fragmentsPerCell * itemSize.x * itemSize.y;

            for (int i = 0; i < count; i++)
            {
                Sprite sprite = particles.Sprites[Random.Range(0, particles.Sprites.Count)];
                float scale = particles.Scale * Random.Range(MinRandomSize, MaxRandomSize);
                ThrowFragment(sprite, scale, RandomPointInside(localPosition, itemSize));
            }
        }

        /// <summary>Tiny stars burst evenly from the item's centre, fly outward inside its ring and fade.</summary>
        private void BurstStars(Vector3 center, Vector2Int itemSize, float cellWidth)
        {
            int count = starsPerCell * itemSize.x * itemSize.y;
            float reach = starReach * itemSize.x * cellWidth;

            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count + Random.Range(-StarAngleJitter, StarAngleJitter);
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Vector3 drift = direction * (reach * Random.Range(StarMinReachShare, 1f));

                star.Play(transform, center, drift, cellWidth, BoardSortingOrders.BreakStars);
            }
        }

        /// <summary>A point inside the item's area, so fragments don't all start from its exact center.</summary>
        private static Vector3 RandomPointInside(Vector3 center, Vector2Int itemSize)
        {
            return center + new Vector3(
                Random.Range(-StartSpread, StartSpread) * itemSize.x,
                Random.Range(-StartSpread, StartSpread) * itemSize.y,
                0f);
        }

        /// <summary>A fragment thrown up and to one side; it spins and falls until it has left the screen.</summary>
        private void ThrowFragment(Sprite sprite, float scale, Vector3 start)
        {
            SpriteRenderer fragment = SpriteFactory.Create(sprite, transform, start, scale, BoardSortingOrders.BreakFragments);
            fragment.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-MaxStartTilt, MaxStartTilt));

            float direction = Random.value < 0.5f ? -1f : 1f;
            Vector2 velocity = new Vector2(
                Random.Range(sidewaysSpeed.x, sidewaysSpeed.y) * direction,
                Random.Range(launchSpeed.x, launchSpeed.y));
            float spin = Random.Range(-maxSpinSpeed, maxSpinSpeed);

            DebrisMotion.Throw(fragment, velocity, spin);
        }
    }
}