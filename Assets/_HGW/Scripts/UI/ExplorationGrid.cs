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
        // Search buffers belong to this map. Each returned path remains independent.
        [NonSerialized] int[] previous;
        [NonSerialized] Queue<int> pending;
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
            // Reject misses along X before projecting the second axis.
            var origin = ray.origin;
            var direction = ray.direction;
            for (int i = 0; i < cells.Length; i++)
            {
                var cell = cells[i];
                var distance = (cell.y - origin.y) / direction.y;
                if (distance < 0 || distance >= nearest) continue;
                float dx = Mathf.Abs(origin.x + direction.x * distance - cell.x);
                if (dx > .491f) continue;
                float dz = Mathf.Abs(origin.z + direction.z * distance - cell.z);
                if (dx * .5f + dz * .8660254f > .491f) continue;
                nearest = distance;
                best = i;
            }
            return best;
        }

        public bool Adjacent(int a, int b) => Array.IndexOf(cells[a].links, b) >= 0;

        public List<int> Route(int start, int goal, Predicate<int> avoid = null, int maxStage = int.MaxValue)
        {
            var result = new List<int>();
            if (start == goal || cells[start].stage > maxStage || cells[goal].stage > maxStage) return result;
            if (previous == null || previous.Length != cells.Length) previous = new int[cells.Length];
            pending ??= new Queue<int>();
            // Scenery can be crossed as a last resort. A sealed bridge cannot.
            if (!Search(start, goal, avoid, maxStage) &&
                (avoid == null || !Search(start, goal, null, maxStage))) return result;
            for (int i = goal; i != start; i = previous[i]) result.Add(i);
            result.Reverse();
            return result;
        }

        bool Search(int start, int goal, Predicate<int> avoid, int maxStage)
        {
            Array.Fill(previous, -1);
            pending.Clear();
            previous[start] = start;
            pending.Enqueue(start);
            while (pending.Count > 0)
            {
                var index = pending.Dequeue();
                foreach (int next in cells[index].links)
                {
                    if (previous[next] >= 0 || cells[next].stage > maxStage) continue;
                    if (avoid != null && next != goal && (cells[next].occupied || avoid(next))) continue;
                    previous[next] = index;
                    if (next == goal) return true;
                    pending.Enqueue(next);
                }
            }
            return false;
        }
    }
}
