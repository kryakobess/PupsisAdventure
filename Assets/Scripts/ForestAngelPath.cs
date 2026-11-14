using System.Collections.Generic;
using UnityEngine;

namespace PupsGame
{
    internal sealed class ForestAngelPath
    {
        private const float CellSize = 0.5f;
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down
        };

        private readonly Vector2Int minimum;
        private readonly int columns, rows;
        private readonly byte[] walkable, checkedEdges, openEdges;
        private readonly float[] costs;
        private readonly int[] parents, visited;
        private readonly SortedSet<(float priority, int index)> frontier = new();
        private readonly System.Func<Vector2, Vector2, bool> canTravel;
        private int search;

        public ForestAngelPath(Bounds bounds, System.Func<Vector2, Vector2, bool> canTravel)
        {
            this.canTravel = canTravel;
            minimum = Vector2Int.CeilToInt((Vector2)bounds.min / CellSize);
            Vector2Int size = Vector2Int.FloorToInt((Vector2)bounds.max / CellSize) - minimum + Vector2Int.one;
            columns = size.x;
            rows = size.y;
            int count = columns * rows;
            walkable = new byte[count];
            checkedEdges = new byte[count];
            openEdges = new byte[count];
            costs = new float[count];
            parents = new int[count];
            visited = new int[count];
        }

        public void ClearObstacles()
        {
            System.Array.Clear(walkable, 0, walkable.Length);
            System.Array.Clear(checkedEdges, 0, checkedEdges.Length);
        }

        public bool Find(Vector2 origin, Vector2 target, List<Vector2> route)
        {
            route.Clear();
            int start = Nearest(origin, requireConnection: true);
            int end = Nearest(target, requireConnection: false);
            if (start < 0 || end < 0)
                return false;

            search++;
            frontier.Clear();
            visited[start] = search;
            costs[start] = 0f;
            frontier.Add((Estimate(start, end), start));

            while (frontier.Count != 0)
            {
                var current = frontier.Min;
                frontier.Remove(current);
                if (current.index == end)
                {
                    for (int node = end; node != start; node = parents[node])
                        route.Add(Position(node));
                    route.Add(Position(start));
                    return true;
                }

                Vector2Int cell = Cell(current.index);
                for (int i = 0; i < Directions.Length; i++)
                {
                    int next = Index(cell + Directions[i]);
                    if (next < 0 || !IsWalkable(next))
                        continue;

                    float cost = costs[current.index] + 1f;
                    bool seen = visited[next] == search;
                    if ((seen && cost >= costs[next]) || !CanCross(current.index, next, i))
                        continue;

                    float estimate = Estimate(next, end);
                    if (seen)
                        frontier.Remove((costs[next] + estimate, next));
                    visited[next] = search;
                    costs[next] = cost;
                    parents[next] = current.index;
                    frontier.Add((cost + estimate, next));
                }
            }

            return false;
        }

        private bool IsWalkable(int index)
        {
            if (walkable[index] == 0)
            {
                Vector2 point = Position(index);
                walkable[index] = canTravel(point, point) ? (byte)1 : (byte)2;
            }

            return walkable[index] == 1;
        }

        private bool CanCross(int from, int to, int direction)
        {
            byte flag = (byte)(1 << direction);
            if ((checkedEdges[from] & flag) == 0)
            {
                checkedEdges[from] |= flag;
                if (canTravel(Position(from), Position(to)))
                    openEdges[from] |= flag;
                else
                    openEdges[from] &= (byte)~flag;
            }

            return (openEdges[from] & flag) != 0;
        }

        private int Nearest(Vector2 point, bool requireConnection)
        {
            Vector2Int center = Vector2Int.RoundToInt(point / CellSize);
            float bestDistance = float.PositiveInfinity;
            int best = -1;
            for (int y = -3; y <= 3; y++)
            for (int x = -3; x <= 3; x++)
            {
                int index = Index(center + new Vector2Int(x, y));
                if (index < 0)
                    continue;

                Vector2 candidate = Position(index);
                float distance = (candidate - point).sqrMagnitude;
                if (distance >= bestDistance || !IsWalkable(index) || (requireConnection && !canTravel(point, candidate)))
                    continue;

                best = index;
                bestDistance = distance;
            }

            return best;
        }

        private float Estimate(int index, int end)
        {
            Vector2Int delta = Cell(index) - Cell(end);
            return Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
        }

        private Vector2Int Cell(int index) => minimum + new Vector2Int(index % columns, index / columns);
        private Vector2 Position(int index) => (Vector2)Cell(index) * CellSize;

        private int Index(Vector2Int cell)
        {
            cell -= minimum;
            return cell.x >= 0 && cell.x < columns && cell.y >= 0 && cell.y < rows
                ? cell.y * columns + cell.x : -1;
        }
    }
}

