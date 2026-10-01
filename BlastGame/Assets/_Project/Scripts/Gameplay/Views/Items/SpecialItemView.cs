using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// A special item on the board (a rocket or a TNT). When a merge creates one, it pops in while a bright shine flashes
    /// over it, and once it stands fully in view, with the merged cubes gone, stars burst out around it. Each kind adds its
    /// own move on top (see PlayCreationEffects). Nothing of this plays when it is set off, and special items that start
    /// in the level just sit there.
    /// </summary>
    public abstract class SpecialItemView : ItemView
    {
        // The shine is drawn this many layers above the item, over anything a subclass draws on it just above (at +1).
        private const int ShineSortingOffset = 2;

        // The shine brightens during this part of its time, then fades for the rest.
        private const float ShineRisePortion = 0.15f;

        [Header("Shine (when created)")]
        [Tooltip("Material for the bright copy of the item that flashes over it. An additive one (AdditiveGlow) makes it glow.")]
        [SerializeField] private Material shineMaterial;

        [Tooltip("How bright the shine gets at its peak (0 to 1).")]
        [Range(0f, 1f)]
        [SerializeField] private float shineStrength = 0.9f;

        [Tooltip("How much bigger than the item the shine grows while it fades.")]
        [SerializeField] private float shineGrowth = 1.15f;

        [Tooltip("How long the shine lasts, in seconds.")]
        [SerializeField] private float shineDuration = 0.4f;

        [Header("Stars (when created)")]
        [SerializeField] private Sparkle star =
            new Sparkle(Color.white, new Vector2(0.08f, 0.16f), new Vector2(0.35f, 0.6f), 0.4f);

        [SerializeField] private int starCount = 10;

        [Tooltip("How far the stars fly out from the item's centre, in cells.")]
        [SerializeField] private float starReach = 0.7f;

        [Tooltip("Extra wait, in seconds, after the item has fully popped in (and the merged cubes are gone) before the stars burst. 0 = right then.")]
        [Min(0f)]
        [SerializeField] private float starDelay;

        /// <summary>The item's width on the board (one cell); the creation effects are sized by it.</summary>
        protected float Width { get; private set; }

        public override void Show(Item item, Sprite sprite, float width)
        {
            base.Show(item, sprite, width);
            Width = width;
        }

        /// <summary>
        /// Pops in like any new item, taking exactly as long, so the board's timing stays the same. The creation effects
        /// start with the pop (see PlayCreationEffects); the stars wait until the pop is over, which is the moment the
        /// merged cubes have arrived and gone. Sealed, so no kind of special item can change how long the pop takes.
        /// </summary>
        public sealed override Tween PlayAppear()
        {
            Sequence appear = DOTween.Sequence();
            appear.Append(base.PlayAppear());
            appear.InsertCallback(0f, PlayCreationEffects);
            appear.AppendCallback(StartStars);
            return appear;
        }

        /// <summary>
        /// Plays the moment a merge creates the item, while it pops in: the shine. Each kind of special item adds its own
        /// move (a rocket spins its middle, a TNT twirls in) and calls this too.
        /// </summary>
        protected virtual void PlayCreationEffects()
        {
            FlashShine();
        }

        /// <summary>
        /// A bright copy of the item flashes over it and swells a little while it fades. It is a child of the item,
        /// so it turns, falls and is deleted together with it.
        /// </summary>
        private void FlashShine()
        {
            SpriteRenderer shine = SpriteFactory.Create(MainRenderer.sprite, transform, Vector3.zero, 1f,
                MainRenderer.sortingOrder + ShineSortingOffset);
            shine.maskInteraction = MainRenderer.maskInteraction;
            shine.color = new Color(1f, 1f, 1f, 0f);

            if (shineMaterial != null)
                shine.sharedMaterial = shineMaterial;

            Transform shineTransform = shine.transform;
            GameObject shineObject = shine.gameObject;
            float riseDuration = shineDuration * ShineRisePortion;

            Sequence flash = DOTween.Sequence().SetLink(shineObject);
            flash.Append(shine.DOFade(shineStrength, riseDuration));
            flash.Append(shine.DOFade(0f, shineDuration - riseDuration).SetEase(Ease.InQuad));
            flash.Insert(0f, shineTransform.DOScale(shineGrowth, shineDuration).SetEase(Ease.OutQuad));
            flash.OnComplete(() => Destroy(shineObject));
        }

        /// <summary>
        /// Runs once the item has fully popped in: the stars burst right away, or after 'starDelay'. The wait plays on by
        /// itself (linked to the item), so it never makes the turn longer.
        /// </summary>
        private void StartStars()
        {
            if (starDelay <= 0f)
            {
                BurstStars();
                return;
            }

            DOVirtual.DelayedCall(starDelay, BurstStars).SetLink(gameObject);
        }

        /// <summary>
        /// Stars burst out all around the item, wherever it is at that moment. They belong to the board, not the item,
        /// so they stay where they are if the item falls or turns.
        /// </summary>
        private void BurstStars()
        {
            star.PlayBurst(transform.parent, transform.localPosition, starCount, starReach * Width, Width,
                BoardSortingOrders.BreakStars);
        }
    }
}