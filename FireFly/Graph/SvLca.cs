using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace FireFly.Graph;

/// <summary>Answers lowest common ancestor queries in O(1) time after O(n) Schieber-Vishkin parity preprocessing.</summary>
public class SvLca {
    private readonly int[] tin;
    private readonly int[] s;
    private readonly int[] p;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int High(int x) => 1 << BitOperations.Log2((uint)(x | 1));

    internal SvLca(int[] tin, int[] s, int[] p) {
        this.tin = tin;
        this.s = s;
        this.p = p;
    }

    internal static SvLca BuildFromGraph<TWeight>(GraphCore<TWeight> core, int root, bool forest) {
        int n = core.head.Length;
        if (n == 0) return new([], [], []);

        int[] ti = GC.AllocateUninitializedArray<int>(n);
        int[] mask = GC.AllocateUninitializedArray<int>(n);
        int[] parHead = GC.AllocateUninitializedArray<int>(n + 1);
        int[] ord = GC.AllocateUninitializedArray<int>(n);
        int[] par = GC.AllocateUninitializedArray<int>(n);
        if (forest) Array.Fill(par, -2);
        int[] cur = GC.AllocateUninitializedArray<int>(n);
        Array.Copy(core.head, 0, cur, 0, n);
        int timer = 0;

        if (!forest) {
            DfsRoot(core, root, ti, mask, parHead, ord, par, cur, ref timer);
        } else {
            for (int r = 0; r < n; ++r) {
                if (par[r] == -2) DfsRoot(core, r, ti, mask, parHead, ord, par, cur, ref timer);
            }
        }

        for (int i = 0; i < timer; ++i) {
            int v = ord[i];
            int x = mask[v];
            int f = parHead[x >> 1];
            mask[v] = (f >= 0 ? mask[f] : 0) | (x & -x);
        }

        return new(ti, mask, parHead);
    }

    private static void DfsRoot<TWeight>(
        GraphCore<TWeight> core, int root,
        int[] ti, int[] mask, int[] parHead, int[] ord, int[] par, int[] cur, ref int timer) {
        par[root] = -1;
        ti[root] = timer;
        ord[timer++] = root;
        int u = root;
        while (u >= 0) {
            int e = cur[u];
            if (e >= 0) {
                cur[u] = core.edges[e].Next;
                int v = core.edges[e].To;
                if (v == par[u]) continue;
                par[v] = u;
                ti[v] = timer;
                ord[timer++] = v;
                u = v;
            } else {
                int du = (ti[u] << 1) | 1;
                int t = (timer << 1) | 1;
                int x = t & -High(du ^ t);
                mask[u] = x;
                parHead[x >> 1] = par[u];
                u = par[u];
            }
        }
    }

    /// <summary>Gets the number of vertices.</summary>
    public int Count => tin.Length;

    /// <summary>Computes the lowest common ancestor of two vertices belonging to the same tree in O(1) time.</summary>
    /// <param name="u">The first vertex in [0, <see cref="Count"/>), in the same tree component as <paramref name="v"/>.</param>
    /// <param name="v">The second vertex in [0, <see cref="Count"/>), in the same tree component as <paramref name="u"/>.</param>
    /// <returns>The lowest common ancestor of <paramref name="u"/> and <paramref name="v"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Lca(int u, int v) {
        int du = (tin[u] << 1) | 1, dv = (tin[v] << 1) | 1;
        int z = s[u] & s[v] & -High(du ^ dv);
        int lsb = z & -z;
        int bu = High(s[u] & (lsb - 1));
        if (bu > 1) u = p[((du | bu) & -bu) >> 1];
        int bv = High(s[v] & (lsb - 1));
        if (bv > 1) v = p[((dv | bv) & -bv) >> 1];
        return tin[u] < tin[v] ? u : v;
    }
}

/// <summary>Provides graph factory extensions for building standalone <see cref="SvLca"/> instances.</summary>
public static class SvLcaExtensions {
    /// <summary>Builds a standalone O(1) lowest common ancestor structure from a connected tree graph in O(n) time and 3n integers of space.</summary>
    /// <param name="graph">The undirected tree, or a directed tree oriented away from <paramref name="root"/>.</param>
    /// <param name="root">The root vertex in [0, VertexCount), or 0 when VertexCount is 0.</param>
    /// <returns>The precomputed <see cref="SvLca"/> structure.</returns>
    public static SvLca ToFastLca<TDir, TWeight>(this Graph<TDir, TWeight> graph, int root = 0)
        where TDir : struct, IGraphDirection<TDir> =>
        SvLca.BuildFromGraph(graph._core, root, false);

    /// <summary>Builds a standalone O(1) lowest common ancestor structure from an acyclic undirected forest in O(n) time, rooting each connected component at its smallest vertex.</summary>
    /// <param name="graph">The acyclic undirected graph.</param>
    /// <returns>The precomputed <see cref="SvLca"/> structure.</returns>
    public static SvLca ToFastLcaForest<TWeight>(this Graph<Undirected, TWeight> graph) =>
        SvLca.BuildFromGraph(graph._core, 0, true);
}
