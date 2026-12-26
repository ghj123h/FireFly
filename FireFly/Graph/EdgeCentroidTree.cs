using System;
using System.Runtime.CompilerServices;

namespace FireFly.Graph;

/// <summary>Represents a binary edge-centroid decomposition tree over an undirected tree or forest.</summary>
public class EdgeCentroidTree {
    private readonly int vertexCount;
    private readonly int[] parent;
    private readonly int[] left;
    private readonly int[] right;
    private readonly int[] splitU;
    private readonly int[] splitV;
    private readonly int[] splitEdgeId;
    private readonly int[] splitLevel;
    private readonly int[] compSize;
    private readonly int[] order;
    internal readonly int[] edgeLevel;

    internal EdgeCentroidTree(
        int vertexCount, int[] parent, int[] left, int[] right,
        int[] splitU, int[] splitV, int[] splitEdgeId,
        int[] splitLevel, int[] compSize, int[] order, int[] edgeLevel) {
        this.vertexCount = vertexCount;
        this.parent = parent;
        this.left = left;
        this.right = right;
        this.splitU = splitU;
        this.splitV = splitV;
        this.splitEdgeId = splitEdgeId;
        this.splitLevel = splitLevel;
        this.compSize = compSize;
        this.order = order;
        this.edgeLevel = edgeLevel;
    }

    internal static EdgeCentroidTree Build<TWeight>(GraphCore<TWeight> core) {
        int m = core.head.Length;
        int eCnt = core.edges.Count >> 1;
        if (m == 0) {
            return new(0, [], [], [], [], [], [], [], [], [], []);
        }

        int[] eLvl = GC.AllocateUninitializedArray<int>(eCnt);
        Array.Fill(eLvl, int.MaxValue);
        int[] par = GC.AllocateUninitializedArray<int>(m + eCnt);
        Array.Fill(par, -2);
        int[] lc = GC.AllocateUninitializedArray<int>(eCnt);
        int[] rc = GC.AllocateUninitializedArray<int>(eCnt);
        int[] su = GC.AllocateUninitializedArray<int>(eCnt);
        int[] sv = GC.AllocateUninitializedArray<int>(eCnt);
        int[] seid = GC.AllocateUninitializedArray<int>(eCnt);
        int[] slvl = GC.AllocateUninitializedArray<int>(eCnt);
        int[] csz = GC.AllocateUninitializedArray<int>(eCnt);
        int[] ord = GC.AllocateUninitializedArray<int>(eCnt);

        int[] bfs = GC.AllocateUninitializedArray<int>(m);
        int[] fa = GC.AllocateUninitializedArray<int>(m);
        int[] faEdge = GC.AllocateUninitializedArray<int>(m);
        int[] sub = GC.AllocateUninitializedArray<int>(m);
        int[] stkStart = GC.AllocateUninitializedArray<int>(m);
        int[] stkPar = GC.AllocateUninitializedArray<int>(m);
        int[] stkLvl = GC.AllocateUninitializedArray<int>(m);
        bool[] stkRight = GC.AllocateUninitializedArray<bool>(m);

        int splitCnt = 0;
        for (int root = 0; root < m; ++root) {
            if (par[root] != -2) continue;
            int top = 0;
            stkStart[top] = root;
            stkPar[top] = -1;
            stkLvl[top] = 0;
            stkRight[top] = false;
            ++top;

            while (top > 0) {
                --top;
                int start = stkStart[top], pNode = stkPar[top], curLvl = stkLvl[top];
                bool isRight = stkRight[top];

                fa[start] = -1;
                faEdge[start] = -1;
                sub[start] = 1;
                bfs[0] = start;
                int tail = 1;
                for (int h = 0; h < tail; ++h) {
                    int u = bfs[h], p = fa[u];
                    for (int e = core.head[u]; e >= 0; e = core.edges[e].Next) {
                        if (eLvl[e >> 1] < int.MaxValue) continue;
                        int v = core.edges[e].To;
                        if (v == p) continue;
                        fa[v] = u;
                        faEdge[v] = e;
                        sub[v] = 1;
                        bfs[tail++] = v;
                    }
                }

                if (tail == 1) {
                    par[start] = pNode;
                    if (pNode >= 0) {
                        if (isRight) rc[pNode - m] = start;
                        else lc[pNode - m] = start;
                    }
                    continue;
                }

                int bestV = bfs[1], bestMax = tail;
                for (int i = tail - 1; i >= 1; --i) {
                    int v = bfs[i];
                    int s = sub[v];
                    sub[fa[v]] += s;
                    int larger = tail - s > s ? tail - s : s;
                    if (larger < bestMax) {
                        bestMax = larger;
                        bestV = v;
                    }
                }

                int splitIdx = splitCnt++;
                int id = m + splitIdx;
                int cutEdge = faEdge[bestV];
                int cutId = cutEdge >> 1;
                int cutU = fa[bestV];

                eLvl[cutId] = curLvl;
                su[splitIdx] = cutU;
                sv[splitIdx] = bestV;
                seid[splitIdx] = cutId;
                slvl[splitIdx] = curLvl;
                csz[splitIdx] = tail;
                ord[splitIdx] = id;
                par[id] = pNode;
                if (pNode >= 0) {
                    if (isRight) rc[pNode - m] = id;
                    else lc[pNode - m] = id;
                }

                int nextLvl = curLvl + 1;
                stkStart[top] = bestV;
                stkPar[top] = id;
                stkLvl[top] = nextLvl;
                stkRight[top] = true;
                ++top;

                stkStart[top] = cutU;
                stkPar[top] = id;
                stkLvl[top] = nextLvl;
                stkRight[top] = false;
                ++top;
            }
        }

        return new(m, par, lc, rc, su, sv, seid, slvl, csz, ord, eLvl);
    }

    /// <summary>Gets the number of graph vertices, which correspond to leaf nodes [0, <see cref="VertexCount"/>).</summary>
    public int VertexCount => vertexCount;

    /// <summary>Gets the number of internal split-edge nodes, numbered [<see cref="VertexCount"/>, <see cref="NodeCount"/>).</summary>
    public int SplitCount => order.Length;

    /// <summary>Gets the total number of leaf and internal nodes in the binary decomposition tree.</summary>
    public int NodeCount => vertexCount + order.Length;

    /// <summary>Gets the root node of the first connected component, or -1 if the graph is empty.</summary>
    public int Root => vertexCount == 0 ? -1 : (order.Length > 0 ? order[0] : 0);

    /// <summary>Gets all internal split nodes in top-down DFS pre-order.</summary>
    public ReadOnlySpan<int> Order => order;

    /// <summary>Determines whether a decomposition node represents a graph vertex leaf rather than an internal split edge.</summary>
    /// <param name="node">The decomposition node in [0, <see cref="NodeCount"/>).</param>
    /// <returns>True if <paramref name="node"/> is in [0, <see cref="VertexCount"/>); false if it is an internal split node.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsLeaf(int node) => node < vertexCount;

    /// <summary>Gets the parent of a leaf or internal node in the decomposition tree, or -1 if it is a component root.</summary>
    /// <param name="node">The decomposition node in [0, <see cref="NodeCount"/>).</param>
    /// <returns>The parent split node in [<see cref="VertexCount"/>, <see cref="NodeCount"/>), or -1 if <paramref name="node"/> is a root.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Parent(int node) => parent[node];

    /// <summary>Gets the left child node of an internal split node, containing the first endpoint of <see cref="SplitEdge"/>.</summary>
    /// <param name="splitNode">The internal split node in [<see cref="VertexCount"/>, <see cref="NodeCount"/>).</param>
    /// <returns>The left child decomposition node in [0, <see cref="NodeCount"/>).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Left(int splitNode) => left[splitNode - vertexCount];

    /// <summary>Gets the right child node of an internal split node, containing the second endpoint of <see cref="SplitEdge"/>.</summary>
    /// <param name="splitNode">The internal split node in [<see cref="VertexCount"/>, <see cref="NodeCount"/>).</param>
    /// <returns>The right child decomposition node in [0, <see cref="NodeCount"/>).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Right(int splitNode) => right[splitNode - vertexCount];

    /// <summary>Gets the two endpoints of the edge cut at an internal split node, ordered as (left endpoint, right endpoint).</summary>
    /// <param name="splitNode">The internal split node in [<see cref="VertexCount"/>, <see cref="NodeCount"/>).</param>
    /// <returns>A pair (U, V) where U belongs to <see cref="Left"/> and V belongs to <see cref="Right"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (int U, int V) SplitEdge(int splitNode) {
        int s = splitNode - vertexCount;
        return (splitU[s], splitV[s]);
    }

    /// <summary>Gets the zero-based undirected edge index cut at an internal split node.</summary>
    /// <param name="splitNode">The internal split node in [<see cref="VertexCount"/>, <see cref="NodeCount"/>).</param>
    /// <returns>The undirected edge index in the graph from which this decomposition was built.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int SplitEdgeId(int splitNode) => splitEdgeId[splitNode - vertexCount];

    /// <summary>Gets the recursion depth of an internal split node.</summary>
    /// <param name="splitNode">The internal split node in [<see cref="VertexCount"/>, <see cref="NodeCount"/>).</param>
    /// <returns>The zero-based split depth, which is O(log n) when built on a binarized tree.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Level(int splitNode) => splitLevel[splitNode - vertexCount];

    /// <summary>Gets the total number of vertices in the component split by an internal node.</summary>
    /// <param name="splitNode">The internal split node in [<see cref="VertexCount"/>, <see cref="NodeCount"/>).</param>
    /// <returns>The number of vertices in <paramref name="splitNode"/>'s component before cutting its split edge.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ComponentSize(int splitNode) => compSize[splitNode - vertexCount];

    /// <summary>Gets the weight of the edge cut at an internal split node in O(1) time.</summary>
    /// <param name="graph">The undirected graph over which this decomposition was built.</param>
    /// <param name="splitNode">The internal split node in [<see cref="VertexCount"/>, <see cref="NodeCount"/>).</param>
    /// <returns>The weight of the split edge.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TWeight SplitWeight<TWeight>(Graph<Undirected, TWeight> graph, int splitNode) =>
        graph._core.edges[splitEdgeId[splitNode - vertexCount] << 1].Weight;

    /// <summary>Gets an allocation-free view of outgoing edges from a vertex that remain uncut strictly below the given split level.</summary>
    /// <param name="graph">The undirected graph over which this decomposition was built.</param>
    /// <param name="from">The vertex in [0, <see cref="VertexCount"/>).</param>
    /// <param name="level">The split level of the current internal node; edges cut at or above this level are skipped.</param>
    /// <returns>An allocation-free enumerable over active outgoing edges inside the current half-component.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ActiveEdgeCollection<TWeight> GetActiveEdges<TWeight>(
        Graph<Undirected, TWeight> graph, int from, int level) =>
        new(graph._core, edgeLevel, from, level);

    /// <summary>Provides an allocation-free view over the active outgoing edges of a vertex at a given edge-divide level. Instances must be obtained from <see cref="GetActiveEdges{TWeight}"/>.</summary>
    public readonly struct ActiveEdgeCollection<TWeight> {
        private readonly GraphCore<TWeight> _core;
        private readonly int[] _edgeLevel;
        private readonly int _u;
        private readonly int _lvl;

        internal ActiveEdgeCollection(GraphCore<TWeight> core, int[] edgeLevel, int u, int lvl) {
            _core = core;
            _edgeLevel = edgeLevel;
            _u = u;
            _lvl = lvl;
        }

        /// <summary>Creates an enumerator over active outgoing edges.</summary>
        /// <returns>An enumerator positioned before the first active edge.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Enumerator GetEnumerator() => new(_core, _edgeLevel, _u, _lvl);

        /// <summary>Enumerates outgoing edges whose split level is strictly greater than the current split level. Instances must be obtained from <see cref="ActiveEdgeCollection{TWeight}.GetEnumerator"/>.</summary>
        public struct Enumerator {
            private readonly GraphCore<TWeight> _core;
            private readonly int[] _edgeLevel;
            private readonly int _u;
            private readonly int _lvl;
            private int _index;

            internal Enumerator(GraphCore<TWeight> core, int[] edgeLevel, int u, int lvl) {
                _core = core;
                _edgeLevel = edgeLevel;
                _u = u;
                _lvl = lvl;
                _index = -2;
            }

            /// <summary>Advances to the next active outgoing edge.</summary>
            /// <returns>True if another active edge is available; otherwise false.</returns>
            public bool MoveNext() {
                int idx = _index == -2 ? _core.head[_u] : _core.edges[_index].Next;
                while (idx >= 0 && _edgeLevel[idx >> 1] <= _lvl) {
                    idx = _core.edges[idx].Next;
                }
                _index = idx;
                return idx >= 0;
            }

            /// <summary>Gets a value copy of the current active edge after <see cref="MoveNext"/> returned true.</summary>
            public readonly Graph<Undirected, TWeight>.Edge<TWeight> Current =>
                new(_core.edges[_index].To, _core.edges[_index].Weight);
        }
    }
}

/// <summary>Provides tree binarization and <see cref="EdgeCentroidTree"/> factory extensions.</summary>
public static class EdgeCentroidTreeExtensions {
    internal static Graph<Undirected, TOut> BinarizeCore<TIn, TOut>(
        GraphCore<TIn> core, int root, TOut virtualWeight, Func<TIn, TOut> mapWeight) {
        int n = core.head.Length;
        if (n <= 1) return new(n, 0);

        int[] par = GC.AllocateUninitializedArray<int>(n);
        Array.Fill(par, -2);
        TOut[] parW = GC.AllocateUninitializedArray<TOut>(n);
        int[] bfs = GC.AllocateUninitializedArray<int>(n);
        int[] deg = new int[n];
        int tail = 0, edgeCnt = 0;

        for (int s = -1; s < n; ++s) {
            int r = s < 0 ? root : s;
            if (par[r] != -2) continue;
            par[r] = -1;
            int start = tail;
            bfs[tail++] = r;
            for (int h = start; h < tail; ++h) {
                int u = bfs[h], p = par[u];
                for (int e = core.head[u]; e >= 0; e = core.edges[e].Next) {
                    int v = core.edges[e].To;
                    if (v == p) continue;
                    par[v] = u;
                    parW[v] = mapWeight(core.edges[e].Weight);
                    ++deg[u];
                    ++edgeCnt;
                    bfs[tail++] = v;
                }
            }
        }

        int virtTotal = 0;
        int maxDeg = 0;
        for (int i = 0; i < n; ++i) {
            int d = deg[i];
            if (d > 2) virtTotal += d - 2;
            if (d > maxDeg) maxDeg = d;
        }

        int[] chOff = new int[n + 1];
        for (int i = 0; i < n; ++i) chOff[i + 1] = chOff[i] + deg[i];
        int[] chData = GC.AllocateUninitializedArray<int>(edgeCnt);
        Array.Copy(chOff, 0, deg, 0, n);
        for (int i = 0; i < tail; ++i) {
            int v = bfs[i];
            int p = par[v];
            if (p >= 0) chData[deg[p]++] = v;
        }

        int totalVerts = n + virtTotal;
        Graph<Undirected, TOut> bin = new(totalVerts, edgeCnt + virtTotal);
        int qCap = maxDeg > 2 ? (maxDeg << 1) : 4;
        int[] qNode = GC.AllocateUninitializedArray<int>(qCap);
        TOut[] qW = GC.AllocateUninitializedArray<TOut>(qCap);
        int nextVirt = n;

        for (int u = 0; u < n; ++u) {
            int start = chOff[u], end = chOff[u + 1], k = end - start;
            if (k == 0) continue;
            if (k == 1) {
                int c0 = chData[start];
                bin.AddEdge(u, c0, parW[c0]);
                continue;
            }
            if (k == 2) {
                int c0 = chData[start], c1 = chData[start + 1];
                bin.AddEdge(u, c0, parW[c0]);
                bin.AddEdge(u, c1, parW[c1]);
                continue;
            }

            int qh = 0, qt = 0;
            for (int j = start; j < end; ++j) {
                int c = chData[j];
                qNode[qt] = c;
                qW[qt] = parW[c];
                ++qt;
            }
            while (qt - qh > 2) {
                int a = qNode[qh];
                TOut wa = qW[qh++];
                int b = qNode[qh];
                TOut wb = qW[qh++];
                int x = nextVirt++;
                bin.AddEdge(x, a, wa);
                bin.AddEdge(x, b, wb);
                qNode[qt] = x;
                qW[qt] = virtualWeight;
                ++qt;
            }
            bin.AddEdge(u, qNode[qh], qW[qh]);
            bin.AddEdge(u, qNode[qh + 1], qW[qh + 1]);
        }

        return bin;
    }

    /// <summary>Transforms a weighted undirected tree or forest into a degree-at-most-3 tree in O(n) time, preserving vertices [0, n) and all pairwise distances among them.</summary>
    /// <param name="graph">The weighted undirected tree or forest.</param>
    /// <param name="virtualWeight">The identity weight assigned to added virtual edges.</param>
    /// <param name="root">The root of the primary component in [0, VertexCount), or 0 when VertexCount is 0.</param>
    /// <returns>A binarized undirected graph with fewer than 2n vertices and maximum degree at most 3.</returns>
    public static Graph<Undirected, TWeight> Binarize<TWeight>(
        this Graph<Undirected, TWeight> graph, TWeight virtualWeight, int root = 0) =>
        BinarizeCore(graph._core, root, virtualWeight, static w => w);

    /// <summary>Transforms an unweighted undirected tree or forest into a 0-1 weighted degree-at-most-3 tree in O(n) time, assigning weight 1 to original edges and 0 to virtual edges.</summary>
    /// <param name="graph">The unweighted undirected tree or forest.</param>
    /// <param name="root">The root of the primary component in [0, VertexCount), or 0 when VertexCount is 0.</param>
    /// <returns>A binarized undirected graph with fewer than 2n vertices, maximum degree at most 3, and exact pairwise unweighted distances among [0, n).</returns>
    public static Graph<Undirected, int> Binarize(this Graph<Undirected, NoWeight> graph, int root = 0) =>
        BinarizeCore(graph._core, root, 0, static _ => 1);

    /// <summary>Builds a binary edge-centroid decomposition tree over an acyclic undirected graph in O(n log n) time when vertex degrees are bounded.</summary>
    /// <param name="graph">The undirected tree or forest, typically obtained via <c>Binarize</c> so maximum degree is at most 3.</param>
    /// <returns>The <see cref="EdgeCentroidTree"/> decomposition.</returns>
    public static EdgeCentroidTree ToEdgeCentroidTree<TWeight>(this Graph<Undirected, TWeight> graph) =>
        EdgeCentroidTree.Build(graph._core);
}
