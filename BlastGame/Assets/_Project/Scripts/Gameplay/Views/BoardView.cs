using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Draws a Board and animates the changes of each turn.</summary>
    public class BoardView : MonoBehaviour
    {
        [SerializeField] private ItemView itemViewPrefab;
        [SerializeField] private ItemSpriteCatalog spriteCatalog;
        [SerializeField] private SpriteRenderer frame;

        [Tooltip("Hides items outside the board, e.g. new cubes before they drop in.")]
        [SerializeField] private SpriteMask mask;

        [Tooltip("Size of one cell in world units (a cube sprite is 1.42 wide).")]
        [SerializeField] private Vector2 cellSize = new Vector2(1.42f, 1.42f);

        [Tooltip("Space between the outer cells and the frame edge.")]
        [SerializeField] private float framePadding = 0.3f;

        [Tooltip("The board is scaled down to fit inside this area (world units).")]
        [SerializeField] private Vector2 maxSize = new Vector2(10.4f, 11f);

        private readonly Dictionary<Item, ItemView> _views = new Dictionary<Item, ItemView>();
        private Board _board;

        public void Build(Board board)
        {
            _board = board;

            Vector2 boardSize = new Vector2(board.Width * cellSize.x, board.Height * cellSize.y);
            Vector2 frameSize = boardSize + new Vector2(framePadding * 2f, framePadding * 2f);
            frame.size = frameSize;
            FitMaskTo(frameSize);
            FitInside(frameSize);

            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    Item item = board.GetItem(cell);

                    // Empty cell, or one of the extra cells of a 2x2 item (only draw it once, at its origin).
                    if (item == null || item.Position != cell)
                        continue;

                    CreateView(item, GetLocalPosition(item.Position, item.Size));
                }
            }
        }

        /// <summary>Converts a world position (e.g. where the player tapped) to a board cell.</summary>
        public bool TryGetCell(Vector3 worldPosition, out Vector2Int cell)
        {
            cell = default;

            if (_board == null)
                return false;

            Vector3 local = transform.InverseTransformPoint(worldPosition);
            int x = Mathf.FloorToInt(local.x / cellSize.x + _board.Width * 0.5f);
            int y = Mathf.FloorToInt(local.y / cellSize.y + _board.Height * 0.5f);
            cell = new Vector2Int(x, y);

            return _board.IsInside(cell);
        }

        /// <summary>Animates everything that happened in one turn, then calls onComplete.</summary>
        public void PlayTurn(TurnResult result, Action onComplete)
        {
            Sequence sequence = DOTween.Sequence();

            // 1. Blasted cubes and destroyed obstacles pop.
            for (int i = 0; i < result.Removed.Count; i++)
            {
                Item item = result.Removed[i];

                if (_views.TryGetValue(item, out ItemView view))
                {
                    sequence.Insert(0f, view.PlayRemove());
                    _views.Remove(item);
                }
            }

            // 2. Items that were hit but survived show their new look (e.g. cracked vase, open chalice box).
            for (int i = 0; i < result.Hit.Count; i++)
            {
                Item item = result.Hit[i];

                if (_views.TryGetValue(item, out ItemView view))
                    view.ChangeSprite(spriteCatalog.GetSprite(item));
            }

            // 3. After the pop, items fall into the gaps and new cubes drop in from above.
            for (int i = 0; i < result.Falls.Count; i++)
            {
                ItemMove move = result.Falls[i];
                ItemView view = _views[move.Item];
                sequence.Insert(ItemView.RemoveDuration, view.PlayFall(GetLocalPosition(move.To, move.Item.Size), move.Distance));
            }

            for (int i = 0; i < result.Spawns.Count; i++)
            {
                ItemMove move = result.Spawns[i];
                ItemView view = CreateView(move.Item, GetLocalPosition(move.From, move.Item.Size));
                sequence.Insert(ItemView.RemoveDuration, view.PlayFall(GetLocalPosition(move.To, move.Item.Size), move.Distance));
            }

            sequence.OnComplete(() => onComplete?.Invoke());
        }

        /// <summary>Centre of an item's area, relative to the board's centre.</summary>
        private Vector3 GetLocalPosition(Vector2Int origin, Vector2Int size)
        {
            float x = (origin.x + size.x * 0.5f) * cellSize.x - _board.Width * cellSize.x * 0.5f;
            float y = (origin.y + size.y * 0.5f) * cellSize.y - _board.Height * cellSize.y * 0.5f;
            return new Vector3(x, y, 0f);
        }

        private ItemView CreateView(Item item, Vector3 localPosition)
        {
            ItemView view = Instantiate(itemViewPrefab, transform);
            view.transform.localPosition = localPosition;
            view.Show(item, spriteCatalog.GetSprite(item), item.Size.x * cellSize.x);
            _views.Add(item, view);
            return view;
        }

        /// <summary>Stretches the mask sprite to cover exactly the frame.</summary>
        private void FitMaskTo(Vector2 size)
        {
            Vector3 spriteSize = mask.sprite.bounds.size;
            mask.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
        }

        /// <summary>Scales the whole board down (never up) so it fits inside maxSize.</summary>
        private void FitInside(Vector2 size)
        {
            float scale = Mathf.Min(1f, Mathf.Min(maxSize.x / size.x, maxSize.y / size.y));
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}