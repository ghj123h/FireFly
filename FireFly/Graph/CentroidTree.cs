using System;
using System.Runtime.CompilerServices;

namespace FireFly.Graph;

/// <summary>Represents an exact centroid decomposition tree over an undirected tree or forest.</summary>
public class CentroidTree {
    private readonly int[] parent;
    private readonly int[] level;
    private readonly int[] order;
    private readonly int[] compSize;

    internal CentroidTree(int[] parent, int[] level, int[] order, int[] compSize) {
        this.parent = parent;
        this.level = level;
        this.order = order;
        this.compSize = compSize;
    }

    internal static CentroidTree Build<TWeight>(GraphCore<TWeight> core) {
        int n = core.head.Length;
        if (n == 0) return new([], [], [], []);

        int[] cPar = GC.AllocateUninitializedArray<int>(n);
        int[] lvl = GC.AllocateUninitializedArray<int>(n);
        Array.Fill(lvl, -1);
        int[] ord = GC.AllocateUninitializedArray<int>(n);
        int[] cSz = GC.AllocateUninitializedArray<int>(n);

        int[] bfs = GC.AllocateUninitializedArray<int>(n);
        int[] fa = GC.AllocateUninitializedArray<int>(n);
        int[] sub = GC.AllocateUninitializedArray<int>(n);
        int[] maxCh = GC.AllocateUninitializedArray<int>(n);
        int[] stkV = GC.AllocateUninitializedArray<int>(n);
        int[] stkPar = GC.AllocateUninitializedArray<int>(n);
        int[] stkLvl = GC.AllocateUninitializedArray<int>(n);

        int ordCnt = 0;
        for (int root = 0; root < n; ++root) {
            if (lvl[root] >= 0) continue;
            int top = 0;
            stkV[top] = root;
            stkPar[top] = -1;
            stkLvl[top] = 0;
            ++top;

            while (top > 0) {
                --top;
                int start = stkV[top], pCent = stkPar[top], curLvl = stkLvl[top];

                fa[start] = -1;
                sub[start] = 1;
                maxCh[start] = 0;
                bfs[0] = start;
                int tail = 1;
                for (int h = 0; h < tail; ++h) {
                    int u = bfs[h], p = fa[u];
                    for (int e = core.head[u]; e >= 0; e = core.edges[e].Next) {
                        int v = core.edges[e].To;
                        if (v == p || lvl[v] >= 0) continue;
                        fa[v] = u;
                        sub[v] = 1;
                        maxCh[v] = 0;
                        bfs[tail++] = v;
                    }
                }

                int half = tail >> 1;
                int c = start;
                for (int i = tail - 1; i >= 0; --i) {
                    int u = bfs[i];
                    int su = sub[u];
                    int worst = tail - su;
                    if (maxCh[u] > worst) worst = maxCh[u];
                    if (worst <= half) {
                        c = u;
                        break;
                    }
                    int p = fa[u];
                    sub[p] += su;
                    if (su > maxCh[p]) maxCh[p] = su;
                }

                cPar[c] = pCent;
                lvl[c] = curLvl;
                cSz[c] = tail;
                ord[ordCnt++] = c;

                int nextLvl = curLvl + 1;
                for (int e = core.head[c]; e >= 0; e = core.edges[e].Next) {
                    int v = core.edges[e].To;
                    if (lvl[v] >= 0) continue;
                    stkV[top] = v;
                    stkPar[top] = c;
                    stkLvl[top] = nextLvl;
                    ++top;
                }
            }
        }

        return new(cPar, lvl, ord, cSz);
    }

    /// <summary>Gets the number of vertices.</summary>
    public int Count => order.Length;

    /// <summary>Gets the root centroid of the first connected component, or -1 if the graph is empty.</summary>
    public int Root => order.Length > 0 ? order[0] : -1;

    /// <summary>Gets all centroids in top-down DFS pre-order of the centroid tree.</summary>
    public ReadOnlySpan<int> Order => order;

    /// <summary>Gets the parent of a vertex in the centroid tree, or -1 if it is a component's root centroid.</summary>
    /// <param name="u">The vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The parent centroid of <paramref name="u"/>, or -1 if <paramref name="u"/> is a root centroid.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Parent(int u) => parent[u];

    /// <summary>Gets the recursion depth of a vertex in the centroid tree, which is at most floor(log2(n)).</summary>
    /// <param name="u">The vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The zero-based centroid depth; vertices with level strictly greater than <c>Level(c)</c> reachable from <c>c</c> form <c>c</c>'s component.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Level(int u) => level[u];

    /// <summary>Gets the size of the connected component for which a vertex was chosen as centroid.</summary>
    /// <param name="u">The centroid vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The number of vertices in <paramref name="u"/>'s divide-and-conquer component.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ComponentSize(int u) => compSize[u];
}

/// <summary>Provides factory extensions for building <see cref="CentroidTree"/>.</summary>
public static class CentroidTreeExtensions {
    /// <summary>Builds an exact centroid decomposition tree over an acyclic undirected graph in O(n log n) time.</summary>
    /// <param name="graph">The undirected tree or forest.</param>
    /// <returns>The exact <see cref="CentroidTree"/> decomposition.</returns>
    public static CentroidTree ToCentroidTree<TWeight>(this Graph<Undirected, TWeight> graph) =>
        CentroidTree.Build(graph._core);
}
