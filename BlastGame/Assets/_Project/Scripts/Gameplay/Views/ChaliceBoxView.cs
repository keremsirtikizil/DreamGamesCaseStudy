using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// The chalice box: once its door is open, the chalices still to collect stand on its two shelves.
    /// Every hit makes the box wobble, and every chalice on it wobble in its own way on top of that.
    /// Every chalice collected pops off from a random spot, from right where its wobble has taken it, hops, spins and falls
    /// off the screen, and when the last one is gone the box breaks.
    /// </summary>
    public class ChaliceBoxView : ItemView
    {
        private const int ChalicesPerShelf = 5;

        // A popped chalice hops this high above its shelf before gravity pulls it down and off the screen.
        private const float PopHeight = 0.9f;

        // Popped chalices drift sideways up to this fast, in units per second (either way).
        private const float PopSidewaysSpeed = 1f;

        // A popped chalice spins one to two turns a second, in a random direction (degrees per second).
        private const float MinPopSpinSpeed = 360f;
        private const float MaxPopSpinSpeed = 720f;

        [SerializeField] private Sprite chaliceSprite;

        [Tooltip("Size of the front (middle) chalice relative to its own sprite.")]
        [SerializeField] private float chaliceScale = 0.95f;

        [Tooltip("Horizontal distance between chalices on a shelf (box sprite units). Smaller than a chalice's width, so they overlap.")]
        [SerializeField] private float chaliceSpacing = 0.42f;

        [Tooltip("Where the front chalices stand on the top and bottom shelves (box sprite units, 0 = box center).")]
        [SerializeField] private Vector2 shelfHeights = new Vector2(0.49f, -0.71f);

        [Tooltip("How much smaller each chalice is per step away from the middle (it stands further back).")]
        [SerializeField] private float depthShrink = 0.04f;

        [Tooltip("How much higher each chalice sits per step away from the middle (further back on the shelf).")]
        [SerializeField] private float depthRise = 0.03f;

        [Tooltip("How the whole box wobbles when it is hit.")]
        [SerializeField] private WobbleSettings boxWobble = new WobbleSettings(6f, 0.04f, 6f, 0.3f);

        [Tooltip("How each chalice wobbles on its shelf when the box is hit, on top of the box's own wobble.")]
        [SerializeField] private WobbleSettings chaliceWobble = new WobbleSettings(8f, 0.05f, 7f, 0.3f);

        private readonly List<SpriteRenderer> _chalices = new List<SpriteRenderer>();
        private ChaliceBox _box;

        // The box's own wobble; every chalice carries its own.
        private Wobble _wobble;

        public override bool CanShow(Item item)
        {
            return item is ChaliceBox;
        }

        public override void Show(Item item, Sprite sprite, float width)
        {
            if (!(item is ChaliceBox box))
                throw new System.ArgumentException($"{nameof(ChaliceBoxView)} can only show a {nameof(ChaliceBox)}, not a {item.GetType().Name}.");

            _box = box;
            base.Show(item, sprite, width);
            _wobble = Wobble.AddTo(gameObject, boxWobble, width);
            CreateChalices(_box.Health);
            SyncChalices();
        }

        /// <summary>The box breaks when its last chalice is collected: any chalices still showing pop off, then the box is gone.</summary>
        public override void Remove()
        {
            PopAllChalices();
            base.Remove();
        }

        /// <summary>
        /// After every hit, whether or not the door just opened: chalices that were collected pop off from wherever their
        /// wobble has taken them, then the box and every chalice still on it wobble. This replaces the plain item's
        /// look-change wobble, which would fight the box's own.
        /// </summary>
        protected override void ReactToHit(bool lookChanged)
        {
            SyncChalices();
            KickWobbles();
        }

        /// <summary>
        /// Places the chalices on the two shelves, 5 per shelf, overlapping like a display:
        /// the middle one in front, each one further out a little smaller, higher and behind its neighbour.
        /// Each one gets its own wobble.
        /// </summary>
        private void CreateChalices(int count)
        {
            float middleColumn = (ChalicesPerShelf - 1) * 0.5f;
            float fullHeight = chaliceSprite.bounds.size.y * chaliceScale;

            for (int i = 0; i < count; i++)
            {
                int shelf = i / ChalicesPerShelf;
                int column = i % ChalicesPerShelf;

                // 0 for the middle chalice, 1 next to it, 2 at the ends.
                int depth = Mathf.RoundToInt(Mathf.Abs(column - middleColumn));

                float scale = chaliceScale * (1f - depth * depthShrink);
                float height = chaliceSprite.bounds.size.y * scale;
                float shelfY = shelf == 0 ? shelfHeights.x : shelfHeights.y;

                // Smaller chalices are moved down by half the size difference so their feet stay on the shelf,
                // then up a little because they stand further back.
                float x = (column - middleColumn) * chaliceSpacing;
                float y = shelfY - (fullHeight - height) * 0.5f + depth * depthRise;

                // Above the box; the middle chalice on top, the outer ones behind their neighbours.
                int sortingOrder = MainRenderer.sortingOrder + 1 + (ChalicesPerShelf / 2 - depth);

                SpriteRenderer chaliceRenderer = SpriteFactory.Create(chaliceSprite, transform, new Vector3(x, y, 0f), scale, sortingOrder);
                chaliceRenderer.maskInteraction = MainRenderer.maskInteraction;
                Wobble.AddTo(chaliceRenderer.gameObject, chaliceWobble, chaliceSprite.bounds.size.x * scale);
                _chalices.Add(chaliceRenderer);
            }
        }

        /// <summary>Chalices are visible only while the door is open; any that were collected pop off.</summary>
        private void SyncChalices()
        {
            for (int i = 0; i < _chalices.Count; i++)
                _chalices[i].enabled = _box.IsDoorOpen;

            while (_chalices.Count > _box.Health)
                PopRandomChalice();
        }

        /// <summary>The box and every chalice still on it wobble, each picking its own way to tilt and swing.</summary>
        private void KickWobbles()
        {
            _wobble.Kick();

            for (int i = 0; i < _chalices.Count; i++)
                _chalices[i].GetComponent<Wobble>().Kick();
        }

        private void PopAllChalices()
        {
            while (_chalices.Count > 0)
                PopRandomChalice();
        }

        /// <summary>A random chalice from the shelves hops up, spins and falls off the screen, starting from wherever its wobble has taken it.</summary>
        private void PopRandomChalice()
        {
            int index = Random.Range(0, _chalices.Count);
            SpriteRenderer chalice = _chalices[index];
            _chalices.RemoveAt(index);

            // Its wobble stops right where it is, so the throw below starts from its current spot and tilt.
            chalice.GetComponent<Wobble>().Stop();

            // Move it out of the box (keeping its place and tilt on screen, box wobble included), so it survives the box
            // being destroyed, and free it from the board mask, so it can fall past the frame and off the screen.
            chalice.transform.SetParent(transform.parent, true);
            chalice.enabled = true;
            chalice.maskInteraction = SpriteMaskInteraction.None;
            chalice.sortingOrder = BoardSortingOrders.PoppedChalices;

            // Thrown up just fast enough to hop PopHeight, drifting a little sideways and spinning.
            float upwardSpeed = Mathf.Sqrt(2f * DebrisMotion.Gravity * PopHeight);
            Vector2 velocity = new Vector2(Random.Range(-PopSidewaysSpeed, PopSidewaysSpeed), upwardSpeed);
            float spin = (Random.value < 0.5f ? -1f : 1f) * Random.Range(MinPopSpinSpeed, MaxPopSpinSpeed);

            DebrisMotion.Throw(chalice, velocity, spin);
        }
    }
}