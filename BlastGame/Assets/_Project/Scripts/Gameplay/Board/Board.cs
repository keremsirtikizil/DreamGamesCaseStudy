using System;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>
    /// The grid of cells. Each cell holds one item or is empty (null).
    /// A 2x2 item (ChaliceBox) is stored in all four of its cells.
    /// </summary>
    public class Board
    {
        private readonly Item[,] _cells;

        public int Width { get; }
        public int Height { get; }

        public Board(int width, int height)
        {
            Width = width;
            Height = height;
            _cells = new Item[width, height];
        }

        public bool IsInside(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;
        }

        /// <summary>The item in a cell, or null if the cell is empty or outside the board.</summary>
        public Item GetItem(Vector2Int cell)
        {
            if (!IsInside(cell))
                return null;

            return _cells[cell.x, cell.y];
        }

        public bool IsEmpty(Vector2Int cell)
        {
            return IsInside(cell) && _cells[cell.x, cell.y] == null;
        }

        /// <summary>Puts an item with its bottom-left cell at 'origin', filling every cell it covers.</summary>
        public void Place(Item item, Vector2Int origin)
        {
            if (!CanPlace(item.Size, origin))
                throw new InvalidOperationException($"Cannot place {item.GetType().Name} at {origin}: cells are outside the board or taken");

            item.SetPosition(origin);
            FillCells(origin, item.Size, item);
        }

        /// <summary>Empties every cell the item covers.</summary>
        public void Remove(Item item)
        {
            if (GetItem(item.Position) != item)
                throw new InvalidOperationException($"{item.GetType().Name} is not on the board at {item.Position}");

            FillCells(item.Position, item.Size, null);
        }

        /// <summary>Moves an item to a new cell (used for falling).</summary>
        public void Move(Item item, Vector2Int newOrigin)
        {
            Remove(item);
            Place(item, newOrigin);
        }

        private bool CanPlace(Vector2Int size, Vector2Int origin)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    Vector2Int cell = new Vector2Int(origin.x + x, origin.y + y);

                    if (!IsEmpty(cell))
                        return false;
                }
            }
            return true;
        }

        private void FillCells(Vector2Int origin, Vector2Int size, Item value)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    _cells[origin.x + x, origin.y + y] = value;
                }
            }
        }
    }
}