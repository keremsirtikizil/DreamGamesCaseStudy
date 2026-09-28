using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// Scatters fragment sprites from a point on the board: they hop, spin, fall and fade.
    /// Used when items break. It only knows particle sets and positions, nothing about items.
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

        /// <summary>Scatters the set's fragments from 'localPosition' (board space) over an item of 'itemSize' cells.</summary>
        public void Play(ParticleSet particles, Vector3 localPosition, Vector2Int itemSize)
        {
            if (particles == null || particles.IsEmpty)
                return;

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
            GameObject fragment = new GameObject(sprite.name);
            Transform fragmentTransform = fragment.transform;
            fragmentTransform.SetParent(transform, false);
            fragmentTransform.localPosition = start;
            fragmentTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-MaxStartTilt, MaxStartTilt));
            fragmentTransform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer spriteRenderer = fragment.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = BoardSortingOrders.BreakFragments;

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