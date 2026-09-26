using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>The on-screen version of one board item.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemView : MonoBehaviour
    {
        public const float RemoveDuration = 0.15f;
        public const float MergeDuration = 0.22f;   
        public const float AppearDuration = 0.2f;   

        private const float MinFallDuration = 0.12f;
        private const float FallDurationPerCell = 0.06f;
        private const int MergingSortingOrder = 1000; // merging cubes are drawn above everything else

        private SpriteRenderer _spriteRenderer;
        private Vector3 _baseScale;

        public Item Item { get; private set; }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnDestroy()
        {
            transform.DOKill();
        }

        /// <param name="width">How wide the item should be, in world units.</param>
        public void Show(Item item, Sprite sprite, float width)
        {
            Item = item;
            _spriteRenderer.sprite = sprite;

            // Scale the sprite so its width matches the cells it covers.
            float scale = width / sprite.bounds.size.x;
            _baseScale = new Vector3(scale, scale, 1f);
            transform.localScale = _baseScale;

            UpdateSortingOrder();
            gameObject.name = $"{item.GetType().Name} {item.Position}";
        }

       
        /// <summary>Swaps the sprite without any animation (used for hints, which change every turn).</summary>
        public void SetSprite(Sprite sprite)
        {
            _spriteRenderer.sprite = sprite;
        }

        /// <summary>Shows a new sprite (e.g. a cracked vase) with a small bump. Does nothing if the sprite is the same.</summary>
        public void ChangeSprite(Sprite sprite)
        {
            if (sprite == _spriteRenderer.sprite)
                return;

            _spriteRenderer.sprite = sprite;
            transform.DOComplete();
            transform.DOPunchScale(_baseScale * 0.15f, 0.25f, 6, 0.5f);
        }

        /// <summary>Shrinks the item away, then deletes its GameObject.</summary>
        public Tween PlayRemove()
        {
            transform.DOComplete();

            return transform.DOScale(Vector3.zero, RemoveDuration)
                .SetEase(Ease.InBack)
                .OnComplete(() => Destroy(gameObject));
        }

        
        /// <summary>Slides into the cell where a special item is being created, then deletes its GameObject.</summary>
        public Tween PlayMergeInto(Vector3 targetLocalPosition)
        {
            transform.DOComplete();
            _spriteRenderer.sortingOrder = MergingSortingOrder;

            return transform.DOLocalMove(targetLocalPosition, MergeDuration)
                .SetEase(Ease.InBack)
                .OnComplete(() => Destroy(gameObject));
        }

        
        /// <summary>Starts invisible and pops up to full size (used when a special item is created).</summary>
        public Tween PlayAppear()
        {
            transform.localScale = Vector3.zero;

            return transform.DOScale(_baseScale, AppearDuration).SetEase(Ease.OutBack);
        }

        /// <summary>Falls to a new position, speeding up like gravity, then squashes a little on landing.</summary>
        public Tween PlayFall(Vector3 targetLocalPosition, int cells)
        {
            UpdateSortingOrder();

            float duration = MinFallDuration + FallDurationPerCell * cells;
            Vector3 squash = new Vector3(_baseScale.x * 0.1f, -_baseScale.y * 0.1f, 0f);

            Sequence sequence = DOTween.Sequence();
            sequence.Append(transform.DOLocalMove(targetLocalPosition, duration).SetEase(Ease.InQuad));
            sequence.Append(transform.DOPunchScale(squash, 0.2f, 4, 0.5f));
            return sequence;
        }

        /// <summary>Higher rows are drawn on top, so each cube's 3D bottom edge overlaps the cube below it.</summary>
        private void UpdateSortingOrder()
        {
            _spriteRenderer.sortingOrder = Item.Position.y;
        }
    }
}