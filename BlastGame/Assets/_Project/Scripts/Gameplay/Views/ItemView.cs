using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>The on-screen version of one board item. Subclasses can add item-specific visuals.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemView : MonoBehaviour
    {
        public const float MergeDuration = 0.22f;
        public const float AppearDuration = 0.2f;

        // Falling items speed up like real gravity, in cells per second squared (measured on Royal Match):
        // a 1-cell drop takes about 0.28 s, 2 cells 0.4 s, 8 cells 0.8 s. Lower = slower falls.
        private const float FallGravity = 25f;

        // A small bump when a hit changes the item's look (e.g. a vase cracks), relative to its size.
        private const float HitBumpSize = 0.15f;
        private const float HitBumpDuration = 0.25f;
        private const int HitBumpVibrato = 6;

        // A small squash when a falling item lands, relative to its size.
        private const float LandingSquashSize = 0.1f;
        private const float LandingSquashDuration = 0.2f;
        private const int LandingSquashVibrato = 4;

        // How far a bump or squash springs back past the normal size (DOTween punch elasticity, 0 to 1).
        private const float PunchElasticity = 0.5f;

        private SpriteRenderer _spriteRenderer;
        private Vector3 _baseScale;

        public Item Item { get; private set; }

        /// <summary>The item's own sprite renderer, for subclasses that draw extra sprites relative to it.</summary>
        protected SpriteRenderer MainRenderer => _spriteRenderer;

        protected virtual void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        protected virtual void OnDestroy()
        {
            // Stop any animation still running on this item so it never touches a deleted object.
            transform.DOKill();
        }

        /// <summary>
        /// Whether this view is meant for the given item. The plain view can show anything;
        /// specialised views override this so the board can pick the right prefab.
        /// </summary>
        public virtual bool CanShow(Item item)
        {
            return true;
        }

        /// <param name="width">How wide the item should be, in world units.</param>
        public virtual void Show(Item item, Sprite sprite, float width)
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

        /// <summary>
        /// Called when the item was hit and survived. 'newSprite' is how it should look now.
        /// Returns true if its look changed (e.g. a vase cracked), shown with a small bump.
        /// </summary>
        public virtual bool OnHit(Sprite newSprite)
        {
            if (newSprite == _spriteRenderer.sprite)
                return false;

            _spriteRenderer.sprite = newSprite;
            transform.DOComplete();
            transform.DOPunchScale(_baseScale * HitBumpSize, HitBumpDuration, HitBumpVibrato, PunchElasticity);
            return true;
        }

        /// <summary>
        /// The item was destroyed: it disappears at once (its break particles take its place) and its GameObject is deleted.
        /// Subclasses can add a last moment of their own (e.g. the chalice box pops its remaining chalices).
        /// </summary>
        public virtual void Remove()
        {
            // Unity carries out Destroy before the frame is drawn, so the item is never shown again.
            Destroy(gameObject);
        }

        /// <summary>Slides into the cell where items gather (a merge or a combo), then deletes its GameObject.</summary>
        public Tween PlayMergeInto(Vector3 targetLocalPosition)
        {
            transform.DOComplete();
            _spriteRenderer.sortingOrder = BoardSortingOrders.MergingItems;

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

        /// <summary>
        /// Falls 'cells' cells to a new position under gravity: it starts at rest and speeds up evenly, so a longer drop
        /// takes longer but not proportionally. Then it squashes a little on landing.
        /// </summary>
        public Tween PlayFall(Vector3 targetLocalPosition, int cells)
        {
            UpdateSortingOrder();

            // From rest under constant gravity: distance = gravity * time^2 / 2, so time = sqrt(2 * distance / gravity).
            // The InQuad ease is exactly that motion (it starts at rest and speeds up evenly).
            float duration = Mathf.Sqrt(2f * cells / FallGravity);
            Vector3 squash = new Vector3(_baseScale.x * LandingSquashSize, -_baseScale.y * LandingSquashSize, 0f);

            Sequence sequence = DOTween.Sequence();
            sequence.Append(transform.DOLocalMove(targetLocalPosition, duration).SetEase(Ease.InQuad));
            sequence.Append(transform.DOPunchScale(squash, LandingSquashDuration, LandingSquashVibrato, PunchElasticity));
            return sequence;
        }

        /// <summary>Higher rows are drawn on top, so each cube's 3D bottom edge overlaps the cube below it.</summary>
        private void UpdateSortingOrder()
        {
            _spriteRenderer.sortingOrder = Item.Position.y;
        }
    }
}