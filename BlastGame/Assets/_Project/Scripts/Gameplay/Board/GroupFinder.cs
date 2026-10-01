using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Finds groups of touching items: same-coloured cubes to blast, and adjacent special items for combos.</summary>
    public static class GroupFinder
    {
        /// <summary>All cubes of the same color connected to 'start' through direct neighbours, including 'start'.</summary>
        public static List<Cube> FindCubeGroup(Board board, Cube start)
        {
            return FindConnected(board, start, other => other.Color == start.Color);
        }

        /// <summary>All special items (rockets and TNTs) connected to 'start' through direct neighbours, including 'start'.</summary>
        public static List<SpecialItem> FindSpecialGroup(Board board, SpecialItem start)
        {
            return FindConnected<SpecialItem>(board, start, other => true);
        }

        /// <summary>Every cube group on the board. Each cube belongs to exactly one group.</summary>
        public static List<List<Cube>> FindAllCubeGroups(Board board)
        {
            List<List<Cube>> groups = new List<List<Cube>>();
            HashSet<Cube> alreadyGrouped = new HashSet<Cube>();

            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    if (!(board.GetItem(new Vector2Int(x, y)) is Cube cube) || alreadyGrouped.Contains(cube))
                        continue;

                    List<Cube> group = FindCubeGroup(board, cube);

                    for (int i = 0; i < group.Count; i++)
                        alreadyGrouped.Add(group[i]);

                    groups.Add(group);
                }
            }

            return groups;
        }

        /// <summary>
        /// Flood fill: every item of type T connected to 'start' through direct neighbours
        /// for which 'canJoin' is true.
        /// </summary>
        private static List<T> FindConnected<T>(Board board, T start, Func<T, bool> canJoin) where T : Item
        {
            List<T> group = new List<T>();
            HashSet<T> visited = new HashSet<T>();
            Queue<T> toCheck = new Queue<T>();

            visited.Add(start);
            toCheck.Enqueue(start);

            while (toCheck.Count > 0)
            {
                T current = toCheck.Dequeue();
                group.Add(current);

                for (int i = 0; i < GridDirections.Neighbours.Length; i++)
                {
                    Item neighbour = board.GetItem(current.Position + GridDirections.Neighbours[i]);

                    if (neighbour is T other && !visited.Contains(other) && canJoin(other))
                    {
                        visited.Add(other);
                        toCheck.Enqueue(other);
                    }
                }
            }

            return group;
        }
    }
}