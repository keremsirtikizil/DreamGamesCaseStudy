using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Draws a Board: the frame behind it and one ItemView per item.</summary>
    public class BoardView : MonoBehaviour
    {
        [SerializeField] private ItemView itemViewPrefab;
        [SerializeField] private ItemSpriteCatalog spriteCatalog;
        [SerializeField] private SpriteRenderer frame;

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

                    CreateView(item);
                }
            }
        }

        /// <summary>Centre of an item's area, relative to the board's centre.</summary>
        private Vector3 GetLocalPosition(Item item)
        {
            float x = (item.Position.x + item.Size.x * 0.5f) * cellSize.x - _board.Width * cellSize.x * 0.5f;
            float y = (item.Position.y + item.Size.y * 0.5f) * cellSize.y - _board.Height * cellSize.y * 0.5f;
            return new Vector3(x, y, 0f);
        }

        private void CreateView(Item item)
        {
            ItemView view = Instantiate(itemViewPrefab, transform);
            view.transform.localPosition = GetLocalPosition(item);

            Sprite sprite = spriteCatalog.GetSprite(item);
            float width = item.Size.x * cellSize.x;

            // Higher rows are drawn on top, so each cube's 3D bottom edge overlaps the cube below it.
            view.Show(item, sprite, width, item.Position.y);

            _views.Add(item, view);
        }

        /// <summary>Scales the whole board down (never up) so it fits inside maxSize.</summary>
        private void FitInside(Vector2 size)
        {
            float scale = Mathf.Min(1f, Mathf.Min(maxSize.x / size.x, maxSize.y / size.y));
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}