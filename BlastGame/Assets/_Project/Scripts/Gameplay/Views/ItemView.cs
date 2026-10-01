using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>The on-screen version of one board item. Subclasses can add item-specific visuals.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemView : MonoBehaviour
    {
        public const float MergeDuration = 0.3f;
        public const float AppearDuration = 0.2f;

        // Falling items speed up like real gravity, in cells per second squared (measured on Royal Match):
        // a 1-cell drop takes about 0.28 s, 2 cells 0.4 s, 8 cells 0.8 s. Lower = slower falls.
        private const float FallGravity = 25f;

        // When a hit changes the item's look (e.g. a vase cracks), it gives a quick little shake on its base, through these
        // tilts in turn (degrees; positive = to the left): left, right, a little left, upright again.
        private static readonly float[] HitShakeTilts = { 4f, -4f, 1.5f, 0f };

        // How long each of those tilts takes, in seconds.
        private const float HitShakeStepDuration = 0.05f;

        // A small squash when a falling item lands, relative to its size.
        private const float LandingSquashSize = 0.1f;
        private const float LandingSquashDuration = 0.2f;
        private const int LandingSquashVibrato = 4;

        // How far a squash springs back past its resting size (DOTween punch elasticity, 0 to 1).
        private const float PunchElasticity = 0.5f;

        private SpriteRenderer _spriteRenderer;
        private Vector3 _baseScale;

        // The item's own look (set when shown and when a hit changes it, e.g. a cracked vase).
        // A hint may be on screen instead for a while; it never changes this.
        private Sprite _look;

        // How much of its level goal the item counted for when the player last saw it change (see TakeGoalProgress).
        private int _shownGoalAmount;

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
            _look = sprite;
            _spriteRenderer.sprite = sprite;
            _shownGoalAmount = GetGoalAmount();

            // Scale the sprite so its width matches the cells it covers.
            float scale = width / sprite.bounds.size.x;
            _baseScale = new Vector3(scale, scale, 1f);
            transform.localScale = _baseScale;

            UpdateSortingOrder();
            gameObject.name = $"{item.GetType().Name} {item.Position}";
        }

        /// <summary>
        /// Puts a sprite on screen without any animation and without changing the item's own look
        /// (used for hints, which change every turn).
        /// </summary>
        public void SetSprite(Sprite sprite)
        {
            _spriteRenderer.sprite = sprite;
        }

        /// <summary>
        /// Called when the item was hit and survived. 'newSprite' is how it should look now. If that differs from its own
        /// look (e.g. a vase cracked), it is shown at once; a hint on an unharmed cube stays as it is. Then the view reacts
        /// to the hit (see ReactToHit). Returns true if its look changed, so the board can play the break particles.
        /// </summary>
        public bool OnHit(Sprite newSprite)
        {
            bool lookChanged = newSprite != _look;

            if (lookChanged)
            {
                _look = newSprite;
                _spriteRenderer.sprite = newSprite;
            }

            ReactToHit(lookChanged);
            return lookChanged;
        }

        /// <summary>
        /// How much the item has done toward its level goal since the player last saw it change: 1 for a vase or stone that
        /// just broke, the number of chalices a chalice box just gave up, 0 for anything else. Call it the moment that
        /// change is shown on screen; from then on it counts as seen.
        /// </summary>
        public int TakeGoalProgress()
        {
            int goalAmount = GetGoalAmount();
            int progress = _shownGoalAmount - goalAmount;
            _shownGoalAmount = goalAmount;
            return progress;
        }

        /// <summary>
        /// The item has been destroyed: it disappears at once (its break particles take its place) and its GameObject is deleted.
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

        /// <summary>
        /// Starts invisible and pops up to full size (used when a merge creates a special item); takes AppearDuration.
        /// Subclasses can add their own moment of creation (e.g. a new rocket spins its middle and shines), but the
        /// returned tween must still take AppearDuration, because the board times the rest of the turn by it.
        /// </summary>
        public virtual Tween PlayAppear()
        {
            transform.localScale = Vector3.zero;

            return transform.DOScale(_baseScale, AppearDuration).SetEase(Ease.OutBack);
        }

        /// <summary>
        /// Falls 'cells' cells to a new position under gravity: it starts at rest and speeds up evenly, so a longer drop
        /// takes longer but not proportionally. Then it squashes a little on landing.
        /// Falls are always straight down, so only its height moves; its sideways position stays free (a cracked vase
        /// may still be shaking on its base while it falls).
        /// </summary>
        public Tween PlayFall(Vector3 targetLocalPosition, int cells)
        {
            UpdateSortingOrder();

            // From rest under constant gravity: distance = gravity * time^2 / 2, so time = sqrt(2 * distance / gravity).
            // The InQuad ease is exactly that motion (it starts at rest and speeds up evenly).
            float duration = Mathf.Sqrt(2f * cells / FallGravity);
            Vector3 squash = new Vector3(_baseScale.x * LandingSquashSize, -_baseScale.y * LandingSquashSize, 0f);

            Sequence sequence = DOTween.Sequence();
            sequence.Append(transform.DOLocalMoveY(targetLocalPosition.y, duration).SetEase(Ease.InQuad));
            sequence.Append(transform.DOPunchScale(squash, LandingSquashDuration, LandingSquashVibrato, PunchElasticity));
            return sequence;
        }

        /// <summary>
        /// How the view reacts to a hit it survived, right after its new look is shown. By default, only when the look
        /// changed (in practice a vase cracking: other plain items never survive a hit with a new look) it shakes on its
        /// base (see PlayShake). Subclasses with a reaction of their own replace this.
        /// </summary>
        protected virtual void ReactToHit(bool lookChanged)
        {
            if (lookChanged)
                PlayShake();
        }

        /// <summary>How much of its level goal the item counts for right now: an obstacle's goal amount until it is destroyed.</summary>
        private int GetGoalAmount()
        {
            return Item is Obstacle obstacle && !obstacle.IsDestroyed ? obstacle.GoalAmount : 0;
        }

        /// <summary>
        /// A quick little shake on its base, like something standing on the board that got knocked: it tips left, right,
        /// a little left again, and stands upright, turning around the middle of its bottom edge. Only its rotation and
        /// sideways position move, so it can be falling at the same time.
        /// </summary>
        private void PlayShake()
        {
            // Finish any shake still going, so this one starts upright and in place.
            transform.DOComplete();

            float restX = transform.localPosition.x;

            // From its centre down to its bottom edge, where it stands.
            float baseDistance = _spriteRenderer.sprite.bounds.extents.y * _baseScale.y;

            // Targeted at the transform, so OnDestroy's DOKill stops it and DOComplete above can finish it.
            Sequence shake = DOTween.Sequence().SetTarget(transform);
            float tilt = 0f;

            for (int i = 0; i < HitShakeTilts.Length; i++)
            {
                shake.Append(DOVirtual.Float(tilt, HitShakeTilts[i], HitShakeStepDuration,
                        angle => TiltOnBase(angle, restX, baseDistance))
                    .SetEase(Ease.InOutSine));
                tilt = HitShakeTilts[i];
            }
        }

        /// <summary>
        /// Tilts it by 'angle' degrees (positive = to the left) around the middle of its bottom edge instead of its centre.
        /// For its bottom to stay put, its centre moves sideways with the tilt. (It also dips by a hair, too little to see
        /// at these angles, so its height is left to any fall.)
        /// </summary>
        private void TiltOnBase(float angle, float restX, float baseDistance)
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);

            Vector3 position = transform.localPosition;
            position.x = restX - baseDistance * Mathf.Sin(angle * Mathf.Deg2Rad);
            transform.localPosition = position;
        }

        /// <summary>Higher rows are drawn on top, so each cube's 3D bottom edge overlaps the cube below it.</summary>
        private void UpdateSortingOrder()
        {
            _spriteRenderer.sortingOrder = Item.Position.y;
        }
    }
}