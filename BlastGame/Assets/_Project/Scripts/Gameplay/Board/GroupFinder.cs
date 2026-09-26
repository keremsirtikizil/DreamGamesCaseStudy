using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    public static class GroupFinder
    {
        /// <summary>
        /// All cubes of the same color connected to 'start' through direct neighbours
        /// (including 'start' itself).
        /// </summary>
        public static List<Cube> FindCubeGroup(Board board, Cube start)
        {
            List<Cube> group = new List<Cube>();
            HashSet<Cube> visited = new HashSet<Cube>();
            Queue<Cube> toCheck = new Queue<Cube>();

            visited.Add(start);
            toCheck.Enqueue(start);

            while (toCheck.Count > 0)
            {
                Cube cube = toCheck.Dequeue();
                group.Add(cube);

                for (int i = 0; i < GridDirections.Neighbours.Length; i++)
                {
                    Item neighbour = board.GetItem(cube.Position + GridDirections.Neighbours[i]);

                    if (neighbour is Cube other && other.Color == start.Color && !visited.Contains(other))
                    {
                        visited.Add(other);
                        toCheck.Enqueue(other);
                    }
                }
            }

            return group;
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
    }
}