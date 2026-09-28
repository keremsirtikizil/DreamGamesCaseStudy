using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// The chalice box: once its door is open, the chalices still to collect stand on its two shelves.
    /// Every chalice collected pops off from a random spot with a spin, and when the last one is gone the box breaks.
    /// </summary>
    public class ChaliceBoxView : ItemView
    {
        private const int ChalicesPerShelf = 5;
        private const float PopHeight = 0.9f;
        private const float PopUpDuration = 0.22f;
        private const float PopFallDuration = 0.45f;
        private const float PopFallDistance = 2.5f;
        private const float PopSideways = 0.6f;

        // A popped chalice spins one to two full turns, in a random direction (degrees).
        private const float MinPopSpin = 360f;
        private const float MaxPopSpin = 720f;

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

        private readonly List<SpriteRenderer> _chalices = new List<SpriteRenderer>();
        private ChaliceBox _box;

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
            CreateChalices(_box.Health);
            SyncChalices();
        }

        /// <summary>After every hit: the door may have opened (new sprite), and chalices may have been collected.</summary>
        public override bool OnHit(Sprite newSprite)
        {
            bool lookChanged = base.OnHit(newSprite);
            SyncChalices();
            return lookChanged;
        }

        /// <summary>The box breaks when its last chalice is collected; pop any still showing first.</summary>
        public override Tween PlayRemove()
        {
            Sequence sequence = DOTween.Sequence();
            sequence.AppendCallback(PopAllChalices);
            sequence.Append(base.PlayRemove());
            return sequence;
        }

        /// <summary>
        /// Places the chalices on the two shelves, 5 per shelf, overlapping like a display:
        /// the middle one in front, each one further out a little smaller, higher and behind its neighbour.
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

                GameObject chalice = new GameObject("Chalice");
                chalice.transform.SetParent(transform, false);
                chalice.transform.localPosition = new Vector3(x, y, 0f);
                chalice.transform.localScale = new Vector3(scale, scale, 1f);

                SpriteRenderer chaliceRenderer = chalice.AddComponent<SpriteRenderer>();
                chaliceRenderer.sprite = chaliceSprite;
                chaliceRenderer.maskInteraction = MainRenderer.maskInteraction;

                // Above the box; the middle chalice on top, the outer ones behind their neighbours.
                chaliceRenderer.sortingOrder = MainRenderer.sortingOrder + 1 + (ChalicesPerShelf / 2 - depth);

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

        private void PopAllChalices()
        {
            while (_chalices.Count > 0)
                PopRandomChalice();
        }

        /// <summary>A random chalice from the shelves hops up, spins and falls away.</summary>
        private void PopRandomChalice()
        {
            int index = Random.Range(0, _chalices.Count);
            SpriteRenderer chalice = _chalices[index];
            _chalices.RemoveAt(index);

            // Move it out of the box (keeping its place on screen), so it survives the box being destroyed.
            Transform chaliceTransform = chalice.transform;
            chaliceTransform.SetParent(transform.parent, true);
            chalice.enabled = true;
            chalice.sortingOrder = BoardSortingOrders.PoppedChalices;

            GameObject chaliceObject = chalice.gameObject;
            Vector3 start = chaliceTransform.localPosition;
            float totalDuration = PopUpDuration + PopFallDuration;
            float sideways = Random.Range(-PopSideways, PopSideways);
            float spin = (Random.value < 0.5f ? -1f : 1f) * Random.Range(MinPopSpin, MaxPopSpin);

            Sequence sequence = DOTween.Sequence().SetLink(chaliceObject);
            sequence.Append(chaliceTransform.DOLocalMoveY(start.y + PopHeight, PopUpDuration).SetEase(Ease.OutQuad));
            sequence.Append(chaliceTransform.DOLocalMoveY(start.y + PopHeight - PopFallDistance, PopFallDuration).SetEase(Ease.InQuad));
            sequence.Insert(0f, chaliceTransform.DOLocalMoveX(start.x + sideways, totalDuration).SetEase(Ease.Linear));
            sequence.Insert(0f, chaliceTransform.DOLocalRotate(new Vector3(0f, 0f, spin), totalDuration, RotateMode.FastBeyond360));
            sequence.Insert(PopUpDuration, chalice.DOFade(0f, PopFallDuration).SetEase(Ease.InQuad));
            sequence.OnComplete(() => Destroy(chaliceObject));
        }
    }
}