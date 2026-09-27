using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// The chalice box: once its door is open, the chalices still to collect stand on its two shelves.
    /// Every chalice collected pops off with a spin, and when the last one is gone the box breaks.
    /// </summary>
    public class ChaliceBoxView : ItemView
    {
        private const int ChalicesPerShelf = 5;
        private const int PoppedSortingOrder = 3000;
        private const float PopHeight = 0.9f;
        private const float PopUpDuration = 0.22f;
        private const float PopFallDuration = 0.45f;
        private const float PopFallDistance = 2.5f;
        private const float PopSideways = 0.6f;

        [SerializeField] private Sprite chaliceSprite;

        [Tooltip("Chalice size relative to its own sprite.")]
        [SerializeField] private float chaliceScale = 0.55f;

        [Tooltip("Horizontal distance between chalices on a shelf (box sprite units).")]
        [SerializeField] private float chaliceSpacing = 0.46f;

        [Tooltip("Height of the top-shelf and bottom-shelf chalices (box sprite units, 0 = box center).")]
        [SerializeField] private Vector2 shelfHeights = new Vector2(0.47f, -0.77f);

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

        /// <summary>Places the chalices on the two shelves, 5 per shelf.</summary>
        private void CreateChalices(int count)
        {
            for (int i = 0; i < count; i++)
            {
                int shelf = i / ChalicesPerShelf;
                int column = i % ChalicesPerShelf;
                float x = (column - (ChalicesPerShelf - 1) * 0.5f) * chaliceSpacing;
                float y = shelf == 0 ? shelfHeights.x : shelfHeights.y;

                GameObject chalice = new GameObject("Chalice");
                chalice.transform.SetParent(transform, false);
                chalice.transform.localPosition = new Vector3(x, y, 0f);
                chalice.transform.localScale = new Vector3(chaliceScale, chaliceScale, 1f);

                SpriteRenderer chaliceRenderer = chalice.AddComponent<SpriteRenderer>();
                chaliceRenderer.sprite = chaliceSprite;
                chaliceRenderer.sortingOrder = MainRenderer.sortingOrder + 1; // just above the box
                chaliceRenderer.maskInteraction = MainRenderer.maskInteraction;
                _chalices.Add(chaliceRenderer);
            }
        }

        /// <summary>Chalices are visible only while the door is open; any that were collected pop off.</summary>
        private void SyncChalices()
        {
            for (int i = 0; i < _chalices.Count; i++)
                _chalices[i].enabled = _box.IsDoorOpen;

            while (_chalices.Count > _box.Health)
                PopLastChalice();
        }

        private void PopAllChalices()
        {
            while (_chalices.Count > 0)
                PopLastChalice();
        }

        /// <summary>The last chalice on the shelves hops up, spins and falls away.</summary>
        private void PopLastChalice()
        {
            int last = _chalices.Count - 1;
            SpriteRenderer chalice = _chalices[last];
            _chalices.RemoveAt(last);

            // Move it out of the box (keeping its place on screen), so it survives the box being destroyed.
            Transform chaliceTransform = chalice.transform;
            chaliceTransform.SetParent(transform.parent, true);
            chalice.enabled = true;
            chalice.sortingOrder = PoppedSortingOrder;

            GameObject chaliceObject = chalice.gameObject;
            Vector3 start = chaliceTransform.localPosition;
            float totalDuration = PopUpDuration + PopFallDuration;
            float sideways = Random.Range(-PopSideways, PopSideways);
            float spin = (Random.value < 0.5f ? -1f : 1f) * Random.Range(360f, 720f);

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