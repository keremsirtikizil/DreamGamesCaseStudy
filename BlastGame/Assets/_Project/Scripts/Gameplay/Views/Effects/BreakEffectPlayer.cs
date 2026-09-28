using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Breaks an item on screen: a ring at its centre, fragment sprites that hop, spin, fall and fade,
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

        // Fragments start slightly tilted, then spin up to this much over their life (degrees).
        private const float MaxStartTilt = 20f;
        private const float MaxSpin = 540f;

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

        [Tooltip("How far fragments fly sideways (min, max).")]
        [SerializeField] private Vector2 sidewaysDistance = new Vector2(0.3f, 1.4f);

        [Tooltip("How far fragments fall (min, max).")]
        [SerializeField] private Vector2 fallDistance = new Vector2(1.5f, 3f);

        [Tooltip("How long a fragment lives, in seconds (min, max).")]
        [SerializeField] private Vector2 lifetime = new Vector2(0.45f, 0.75f);

        [Tooltip("How high fragments hop before falling. Higher = bigger hop.")]
        [SerializeField] private float hopStrength = 3f;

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
                    SpawnFragment(particles.Sprites[i], particles.Scale, RandomPointInside(localPosition, itemSize));

                return;
            }

            int count = fragmentsPerCell * itemSize.x * itemSize.y;

            for (int i = 0; i < count; i++)
            {
                Sprite sprite = particles.Sprites[Random.Range(0, particles.Sprites.Count)];
                float scale = particles.Scale * Random.Range(MinRandomSize, MaxRandomSize);
                SpawnFragment(sprite, scale, RandomPointInside(localPosition, itemSize));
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

        private void SpawnFragment(Sprite sprite, float scale, Vector3 start)
        {
            SpriteRenderer spriteRenderer = SpriteFactory.Create(sprite, transform, start, scale, BoardSortingOrders.BreakFragments);
            GameObject fragment = spriteRenderer.gameObject;
            Transform fragmentTransform = fragment.transform;
            fragmentTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-MaxStartTilt, MaxStartTilt));

            float duration = Random.Range(lifetime.x, lifetime.y);
            float direction = Random.value < 0.5f ? -1f : 1f;
            float sideways = Random.Range(sidewaysDistance.x, sidewaysDistance.y) * direction;
            float fall = Random.Range(fallDistance.x, fallDistance.y);
            float spin = Random.Range(-MaxSpin, MaxSpin);

            // Sideways: fast at first, then slowing down.
            fragmentTransform.DOLocalMoveX(start.x + sideways, duration).SetEase(Ease.OutQuad).SetLink(fragment);

            // Vertical: InBack first moves the "wrong" way (a hop up), then accelerates down, like a thrown piece.
            fragmentTransform.DOLocalMoveY(start.y - fall, duration).SetEase(Ease.InBack, hopStrength).SetLink(fragment);

            fragmentTransform.DOLocalRotate(new Vector3(0f, 0f, spin), duration, RotateMode.FastBeyond360).SetLink(fragment);

            spriteRenderer.DOFade(0f, duration)
                .SetEase(Ease.InQuad)
                .SetLink(fragment)
                .OnComplete(() => Destroy(fragment));
        }
    }
}