using System;
using System.Collections.Generic;
using UnityEngine;

namespace HGW.ChallengeUI
{
    [Serializable]
    public sealed class ExplorationGrid
    {
        [Serializable]
        public sealed class Cell
        {
            public float x, y, z;
            public int stage;
            public bool occupied;
            public int[] links;
            public Vector3 Top => new Vector3(x, y, z);
        }

        public Cell[] cells;
        public int spawn;
        public int Nearest(Vector3 point)
        {
            var best = -1;
            var distance = float.PositiveInfinity;
            for (int i = 0; i < cells.Length; i++)
            {
                var delta = (cells[i].Top - point).sqrMagnitude;
                if (delta >= distance) continue;
                distance = delta;
                best = i;
            }
            return best;
        }

        // Intersect the real top planes, preferring the nearer of overlapping faces.
        public int Pick(Ray ray)
        {
            if (ray.direction.y >= 0) return -1;
            int best = -1;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < cells.Length; i++)
            {
                var cell = cells[i];
                var distance = (cell.y - ray.origin.y) / ray.direction.y;
                if (distance < 0 || distance >= nearest) continue;
                var p = ray.GetPoint(distance);
                float dx = Mathf.Abs(p.x - cell.x), dz = Mathf.Abs(p.z - cell.z);
                if (dx > .491f || dx * .5f + dz * .8660254f > .491f) continue;
                nearest = distance;
                best = i;
            }
            return best;
        }

        public bool Adjacent(int a, int b) => Array.IndexOf(cells[a].links, b) >= 0;

        public List<int> Route(int start, int goal, Predicate<int> avoid = null, int maxStage = int.MaxValue)
        {
            var result = new List<int>();
            if (cells[start].stage > maxStage || cells[goal].stage > maxStage) return result;
            var prev = new int[cells.Length];
            Array.Fill(prev, -1);
            var open = new Queue<int>();
            prev[start] = start;
            open.Enqueue(start);
            while (open.Count > 0 && prev[goal] < 0)
            {
                var index = open.Dequeue();
                foreach (int next in cells[index].links)
                {
                    if (prev[next] >= 0 || cells[next].stage > maxStage) continue;
                    if (avoid != null && next != goal && (cells[next].occupied || avoid(next))) continue;
                    prev[next] = index;
                    open.Enqueue(next);
                }
            }
            // Scenery can be crossed as a last resort. A sealed bridge cannot.
            if (prev[goal] < 0) return avoid == null ? result : Route(start, goal, null, maxStage);
            for (int i = goal; i != start; i = prev[i]) result.Add(i);
            result.Reverse();
            return result;
        }
    }
}
