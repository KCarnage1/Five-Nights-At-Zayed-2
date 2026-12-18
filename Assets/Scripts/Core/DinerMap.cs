using System;
using System.Collections.Generic;

namespace Fnaz.Core
{
    /// <summary>Waypoint graph of the diner plus Dijkstra routing. Coordinates are metres on the floor plan.</summary>
    public sealed class DinerMap
    {
        public const int StageA = 0, StageB = 1, StageC = 2, DiningW = 3, DiningC = 4, DiningE = 5,
            Kitchen = 6, Storage = 7, Entry = 8, Office = 9, Generator = 10;
        public static readonly string[] Names = { "Stage A", "Stage B", "Stage C", "Dining West", "Dining Centre",
            "Dining East", "Kitchen", "Storage", "Office Door", "Office", "Generator Room" };

        public readonly V2[] Pos = {
            new V2(-9, 14), new V2(0, 14), new V2(9, 14),
            new V2(-8, 7), new V2(0, 7), new V2(8, 7),
            new V2(-19, 7), new V2(19, 7), new V2(0, 1.5f), new V2(0, -5), new V2(19, -6)
        };

        // undirected edges
        static readonly int[][] E = {
            new[]{StageA,DiningW}, new[]{StageB,DiningC}, new[]{StageC,DiningE},
            new[]{DiningW,DiningC}, new[]{DiningC,DiningE}, new[]{DiningW,Kitchen}, new[]{DiningE,Storage},
            new[]{DiningW,Entry}, new[]{DiningC,Entry}, new[]{DiningE,Entry}, new[]{Entry,Office},
            new[]{Storage,Generator}
        };

        public readonly List<int>[] Adj;
        /// <summary>Hiding places (lockers): node index for each spot.</summary>
        public readonly int[] HideNode = { Kitchen, Storage, DiningW };
        public readonly V2[] HidePos = { new V2(-21, 8.5f), new V2(21, 8.5f), new V2(-12, 3) };

        public int Count { get { return Pos.Length; } }

        public DinerMap()
        {
            Adj = new List<int>[Pos.Length];
            for (int i = 0; i < Adj.Length; i++) Adj[i] = new List<int>();
            foreach (int[] e in E) { Adj[e[0]].Add(e[1]); Adj[e[1]].Add(e[0]); }
        }

        public float Dist(int a, int b) { return V2.Distance(Pos[a], Pos[b]); }

        public int Nearest(V2 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < Pos.Length; i++)
            {
                float d = V2.Distance(p, Pos[i]);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        /// <summary>Shortest node path (inclusive of both ends). Empty if unreachable.</summary>
        public List<int> Path(int from, int to)
        {
            var path = new List<int>();
            int n = Pos.Length;
            var dist = new float[n]; var prev = new int[n]; var done = new bool[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            dist[from] = 0;
            for (int it = 0; it < n; it++)
            {
                int u = -1;
                for (int i = 0; i < n; i++) if (!done[i] && (u < 0 || dist[i] < dist[u])) u = i;
                if (u < 0 || dist[u] == float.MaxValue) break;
                done[u] = true;
                foreach (int v in Adj[u])
                {
                    float nd = dist[u] + Dist(u, v);
                    if (nd < dist[v]) { dist[v] = nd; prev[v] = u; }
                }
            }
            if (dist[to] == float.MaxValue) return path;
            for (int c = to; c >= 0; c = prev[c]) path.Insert(0, c);
            return path;
        }

        /// <summary>The node reachable "behind" the player: far-ish and opposite the facing direction.</summary>
        public int NodeBehind(V2 player, V2 facing, float minDist, float maxDist)
        {
            int best = -1; float bs = -2f;
            for (int i = 0; i < Pos.Length; i++)
            {
                if (i == Office || i == Generator) continue;
                V2 d = Pos[i] - player; float l = d.Length;
                if (l < minDist || l > maxDist) continue;
                float s = -V2.Dot(d.Normalized, facing);
                if (s > bs) { bs = s; best = i; }
            }
            return best >= 0 ? best : Entry;
        }
    }
}
