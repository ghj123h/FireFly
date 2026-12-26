using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace FireFly.Graph;

/// <summary>Represents a rooted tree or forest with heavy-light decomposition over zero-based vertices.</summary>
public class Tree {
    internal readonly int[] parent;
    internal readonly int[] depth;
    internal readonly int[] size;
    internal readonly int[] tin;
    internal readonly int[] order;
    internal readonly int[] head;

    /// <summary>Represents a half-open interval [L, R) in heavy-first DFS pre-order.</summary>
    /// <param name="L">The inclusive start index in DFS pre-order.</param>
    /// <param name="R">The exclusive end index in DFS pre-order.</param>
    public readonly record struct Segment(int L, int R);

    /// <summary>Represents an oriented half-open interval [L, R) in heavy-first DFS pre-order along a directed tree path.</summary>
    /// <param name="L">The inclusive start index in DFS pre-order.</param>
    /// <param name="R">The exclusive end index in DFS pre-order.</param>
    /// <param name="Reversed">True if the path traverses the interval from R - 1 down to L; false if from L up to R - 1.</param>
    public readonly record struct DirectedSegment(int L, int R, bool Reversed);

    /// <summary>Represents a vertex entry or exit event during a heavy-first DFS traversal.</summary>
    /// <param name="Vertex">The visited vertex.</param>
    /// <param name="Parent">The tree parent of <paramref name="Vertex"/>, or -1 if it is a component root.</param>
    /// <param name="Entering">True when entering <paramref name="Vertex"/> before its children; false when exiting after its subtree.</param>
    public readonly record struct DfsStep(int Vertex, int Parent, bool Entering);

    [InlineArray(32)]
    private struct DownBuffer {
        private int _e0;
    }

    internal Tree(int[] parent, int[] depth, int[] size, int[] tin, int[] order, int[] head) {
        this.parent = parent;
        this.depth = depth;
        this.size = size;
        this.tin = tin;
        this.order = order;
        this.head = head;
    }

    /// <summary>Builds a rooted tree or forest and its heavy-light decomposition from a parent array in O(n) time.</summary>
    /// <param name="parent">The parent of each vertex in [0, parent.Length), or -1 for each root; parent links must form an acyclic forest.</param>
    public Tree(ReadOnlySpan<int> parent) {
        int n = parent.Length;
        if (n == 0) {
            this.parent = [];
            depth = [];
            size = [];
            tin = [];
            order = [];
            head = [];
            return;
        }

        int[] par = parent.ToArray();
        int[] deg = new int[n];
        int edgeCnt = 0;
        for (int i = 0; i < n; ++i) {
            int p = par[i];
            if (p >= 0) {
                ++deg[p];
                ++edgeCnt;
            }
        }

        int[] chOff = new int[n + 1];
        for (int i = 0; i < n; ++i) chOff[i + 1] = chOff[i] + deg[i];
        int[] chData = GC.AllocateUninitializedArray<int>(edgeCnt);
        Array.Copy(chOff, 0, deg, 0, n);
        for (int i = 0; i < n; ++i) {
            int p = par[i];
            if (p >= 0) chData[deg[p]++] = i;
        }

        int[] dep = new int[n];
        int[] bfs = GC.AllocateUninitializedArray<int>(n);
        int tail = 0;
        for (int i = 0; i < n; ++i) {
            if (par[i] < 0) bfs[tail++] = i;
        }
        for (int h = 0; h < tail; ++h) {
            int u = bfs[h];
            int du = dep[u] + 1;
            for (int j = chOff[u], end = chOff[u + 1]; j < end; ++j) {
                int v = chData[j];
                dep[v] = du;
                bfs[tail++] = v;
            }
        }

        FinishHld(n, par, chOff, chData, bfs, out size, out tin, out order, out head);
        this.parent = par;
        depth = dep;
    }

    internal static void FinishHld(
        int n, int[] par, int[] chOff, int[] chData, int[] bfs,
        out int[] sz, out int[] ti, out int[] ord, out int[] hd) {
        sz = GC.AllocateUninitializedArray<int>(n);
        for (int i = n - 1; i >= 0; --i) {
            int u = bfs[i];
            int s = 1, bestIdx = -1, bestSz = 0;
            for (int j = chOff[u], end = chOff[u + 1]; j < end; ++j) {
                int sv = sz[chData[j]];
                s += sv;
                if (sv > bestSz) {
                    bestSz = sv;
                    bestIdx = j;
                }
            }
            sz[u] = s;
            if (bestIdx > chOff[u]) {
                int first = chOff[u];
                (chData[first], chData[bestIdx]) = (chData[bestIdx], chData[first]);
            }
        }

        ti = GC.AllocateUninitializedArray<int>(n);
        ord = GC.AllocateUninitializedArray<int>(n);
        hd = GC.AllocateUninitializedArray<int>(n);
        int[] stk = bfs;
        int timer = 0;
        for (int r = 0; r < n; ++r) {
            if (par[r] >= 0) continue;
            hd[r] = r;
            int top = 0;
            stk[top++] = r;
            while (top > 0) {
                int u = stk[--top];
                ti[u] = timer;
                ord[timer++] = u;
                int start = chOff[u], end = chOff[u + 1];
                for (int j = end - 1; j >= start; --j) {
                    int v = chData[j];
                    hd[v] = j == start ? hd[u] : v;
                    stk[top++] = v;
                }
            }
        }
    }

    /// <summary>Gets the number of vertices.</summary>
    public int Count => order.Length;

    /// <summary>Gets all vertices in heavy-first DFS pre-order so every parent precedes its children and every subtree is contiguous.</summary>
    public ReadOnlySpan<int> Order => order;

    /// <summary>Gets the parent of a vertex, or -1 if it is a root.</summary>
    /// <param name="u">The vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The parent vertex, or -1 if <paramref name="u"/> is a root.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Parent(int u) => parent[u];

    /// <summary>Gets the edge depth of a vertex from its component root.</summary>
    /// <param name="u">The vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The number of edges from the component root to <paramref name="u"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Depth(int u) => depth[u];

    /// <summary>Gets the number of vertices in the subtree of a vertex, including itself.</summary>
    /// <param name="u">The vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The subtree size of <paramref name="u"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Size(int u) => size[u];

    /// <summary>Gets the zero-based heavy-first DFS entry index of a vertex.</summary>
    /// <param name="u">The vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The inclusive start index of <paramref name="u"/>'s subtree in <see cref="Order"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Tin(int u) => tin[u];

    /// <summary>Gets the exclusive heavy-first DFS exit index of a vertex's subtree.</summary>
    /// <param name="u">The vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The exclusive end index of <paramref name="u"/>'s subtree in <see cref="Order"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Tout(int u) => tin[u] + size[u];

    /// <summary>Gets the top vertex of the heavy chain containing a vertex.</summary>
    /// <param name="u">The vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The shallowest vertex on the heavy chain of <paramref name="u"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Head(int u) => head[u];

    /// <summary>Gets the heavy child of a vertex, or -1 if the vertex is a leaf.</summary>
    /// <param name="u">The vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The heavy child of <paramref name="u"/>, or -1 if <paramref name="u"/> has no children.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int HeavyChild(int u) => size[u] > 1 ? order[tin[u] + 1] : -1;

    /// <summary>Determines whether one vertex is an ancestor of another.</summary>
    /// <param name="ancestor">The candidate ancestor vertex in [0, <see cref="Count"/>).</param>
    /// <param name="u">The candidate descendant vertex in [0, <see cref="Count"/>).</param>
    /// <returns>True if <paramref name="ancestor"/> lies on the path from <paramref name="u"/> to its component root; otherwise false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAncestor(int ancestor, int u) {
        int t = tin[ancestor], tu = tin[u];
        return t <= tu && tu < t + size[ancestor];
    }

    /// <summary>Gets the half-open DFS pre-order interval covering the subtree of a vertex.</summary>
    /// <param name="u">The vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The half-open range [<see cref="Tin"/>(u), <see cref="Tout"/>(u)).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Segment Subtree(int u) {
        int l = tin[u];
        return new(l, l + size[u]);
    }

    /// <summary>Returns the deeper endpoint of a tree edge connecting two adjacent vertices.</summary>
    /// <param name="u">One endpoint of the tree edge in [0, <see cref="Count"/>).</param>
    /// <param name="v">The other endpoint of the tree edge in [0, <see cref="Count"/>).</param>
    /// <returns>The child endpoint whose parent is the other endpoint.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int EdgeVertex(int u, int v) => parent[u] == v ? u : v;

    /// <summary>Computes the lowest common ancestor of two vertices in O(log n) time.</summary>
    /// <param name="u">The first vertex in [0, <see cref="Count"/>).</param>
    /// <param name="v">The second vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The lowest common ancestor of <paramref name="u"/> and <paramref name="v"/>, or -1 if they belong to different trees.</returns>
    public int Lca(int u, int v) {
        while (head[u] != head[v]) {
            if (tin[u] < tin[v]) (u, v) = (v, u);
            u = parent[head[u]];
            if (u < 0) return -1;
        }
        return tin[u] < tin[v] ? u : v;
    }

    /// <summary>Computes the unweighted edge distance between two vertices in O(log n) time.</summary>
    /// <param name="u">The first vertex in [0, <see cref="Count"/>).</param>
    /// <param name="v">The second vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The number of edges on the unique path between <paramref name="u"/> and <paramref name="v"/>, or -1 if they belong to different trees.</returns>
    public int Dist(int u, int v) {
        int l = Lca(u, v);
        return l < 0 ? -1 : depth[u] + depth[v] - (depth[l] << 1);
    }

    /// <summary>Computes the k-th ancestor of a vertex in O(log n) time.</summary>
    /// <param name="u">The starting vertex in [0, <see cref="Count"/>).</param>
    /// <param name="k">The nonnegative number of ancestor steps.</param>
    /// <returns>The <paramref name="k"/>-th ancestor of <paramref name="u"/>, or -1 if <paramref name="k"/> exceeds <see cref="Depth"/>(u).</returns>
    public int Jump(int u, int k) {
        int d = depth[u];
        if (k > d) return -1;
        int target = d - k;
        while (depth[head[u]] > target) u = parent[head[u]];
        return order[tin[u] - (depth[u] - target)];
    }

    /// <summary>Computes the k-th vertex along the simple path from one vertex to another in O(log n) time.</summary>
    /// <param name="u">The starting vertex in [0, <see cref="Count"/>).</param>
    /// <param name="v">The target vertex in [0, <see cref="Count"/>).</param>
    /// <param name="k">The nonnegative step index along the path from <paramref name="u"/> to <paramref name="v"/>.</param>
    /// <returns>The <paramref name="k"/>-th vertex on the path from <paramref name="u"/> to <paramref name="v"/>, or -1 if they are disconnected or <paramref name="k"/> exceeds the path length.</returns>
    public int Jump(int u, int v, int k) {
        int l = Lca(u, v);
        if (l < 0) return -1;
        int du = depth[u] - depth[l];
        if (k <= du) return Jump(u, k);
        int rem = du + depth[v] - depth[l] - k;
        return rem < 0 ? -1 : Jump(v, rem);
    }

    /// <summary>Gets an allocation-free view decomposing the path between two vertices in the same tree into O(log n) unordered DFS-order intervals.</summary>
    /// <param name="u">One endpoint in [0, <see cref="Count"/>), belonging to the same tree as <paramref name="v"/>.</param>
    /// <param name="v">The other endpoint in [0, <see cref="Count"/>), belonging to the same tree as <paramref name="u"/>.</param>
    /// <param name="edgeOnly">True to exclude the lowest common ancestor for edge-mapped values; false to include all vertices on the path.</param>
    /// <returns>An allocation-free enumerable over the disjoint DFS-order segments covering the path.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PathCollection GetPath(int u, int v, bool edgeOnly = false) => new(this, u, v, edgeOnly);

    /// <summary>Gets an allocation-free view decomposing the directed path from one vertex to another in the same tree into O(log n) ordered DFS-order intervals.</summary>
    /// <param name="u">The starting vertex in [0, <see cref="Count"/>), belonging to the same tree as <paramref name="v"/>.</param>
    /// <param name="v">The ending vertex in [0, <see cref="Count"/>), belonging to the same tree as <paramref name="u"/>.</param>
    /// <param name="edgeOnly">True to exclude the lowest common ancestor for edge-mapped values; false to include all vertices on the path.</param>
    /// <returns>An allocation-free enumerable yielding oriented DFS-order segments in exact traversal order from <paramref name="u"/> to <paramref name="v"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public DirectedPathCollection GetDirectedPath(int u, int v, bool edgeOnly = false) => new(this, u, v, edgeOnly);

    /// <summary>Gets an allocation-free, stack-safe view enumerating heavy-first DFS entry and exit events across the entire tree or forest in O(n) total time.</summary>
    /// <returns>An allocation-free enumerable yielding 2n entry and exit steps in exact recursive DFS order.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public DfsCollection GetDfs() => new(this, 0, order.Length, -1);

    /// <summary>Gets an allocation-free, stack-safe view enumerating heavy-first DFS entry and exit events over the subtree of a vertex in O(Size(root)) total time.</summary>
    /// <param name="root">The subtree root in [0, <see cref="Count"/>).</param>
    /// <returns>An allocation-free enumerable yielding entry and exit steps for <paramref name="root"/>'s subtree, with <paramref name="root"/>'s own <see cref="Parent"/> reported on its steps.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public DfsCollection GetDfs(int root) {
        int l = tin[root];
        return new(this, l, l + size[root], parent[root]);
    }

    /// <summary>Provides an allocation-free view over heavy-first DFS entry and exit events. Instances must be obtained from <see cref="GetDfs()"/> or <see cref="GetDfs(int)"/>.</summary>
    public readonly struct DfsCollection {
        private readonly Tree _tree;
        private readonly int _start;
        private readonly int _end;
        private readonly int _stopParent;

        internal DfsCollection(Tree tree, int start, int end, int stopParent) {
            _tree = tree;
            _start = start;
            _end = end;
            _stopParent = stopParent;
        }

        /// <summary>Creates an enumerator over the DFS entry and exit events.</summary>
        /// <returns>An enumerator positioned before the first DFS event.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Enumerator GetEnumerator() => new(_tree, _start, _end, _stopParent);

        /// <summary>Enumerates DFS entry and exit events in O(1) worst-case time per step without recursion or heap allocation. Instances must be obtained from <see cref="DfsCollection.GetEnumerator"/>.</summary>
        public struct Enumerator {
            private readonly Tree _tree;
            private int _i;
            private readonly int _end;
            private readonly int _stopParent;
            private int _exitCur;
            private DfsStep _cur;

            internal Enumerator(Tree tree, int start, int end, int stopParent) {
                _tree = tree;
                _i = start;
                _end = end;
                _stopParent = stopParent;
                _exitCur = stopParent;
                _cur = default;
            }

            /// <summary>Advances to the next DFS entry or exit event in O(1) worst-case time.</summary>
            /// <returns>True if another DFS event is available; otherwise false.</returns>
            public bool MoveNext() {
                int[] par = _tree.parent;
                if (_exitCur != _stopParent) {
                    int u = _exitCur;
                    if (_tree.tin[u] + _tree.size[u] == _i) {
                        _exitCur = par[u];
                        _cur = new(u, par[u], false);
                        return true;
                    }
                }
                if (_i >= _end) return false;
                int next = _tree.order[_i++];
                _exitCur = next;
                _cur = new(next, par[next], true);
                return true;
            }

            /// <summary>Gets the current DFS event after <see cref="MoveNext"/> returned true.</summary>
            public readonly DfsStep Current => _cur;
        }
    }

    /// <summary>Provides an allocation-free view over the unordered heavy-light segments of a tree path. Instances must be obtained from <see cref="GetPath"/>.</summary>
    public readonly struct PathCollection {
        private readonly Tree _tree;
        private readonly int _u;
        private readonly int _v;
        private readonly bool _edgeOnly;

        internal PathCollection(Tree tree, int u, int v, bool edgeOnly) {
            _tree = tree;
            _u = u;
            _v = v;
            _edgeOnly = edgeOnly;
        }

        /// <summary>Creates an enumerator over the path segments.</summary>
        /// <returns>An enumerator positioned before the first segment.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Enumerator GetEnumerator() => new(_tree, _u, _v, _edgeOnly);

        /// <summary>Enumerates unordered DFS-order intervals along a tree path. Instances must be obtained from <see cref="PathCollection.GetEnumerator"/>.</summary>
        public struct Enumerator {
            private readonly Tree _tree;
            private int _u;
            private int _v;
            private readonly bool _edgeOnly;
            private bool _done;
            private Segment _cur;

            internal Enumerator(Tree tree, int u, int v, bool edgeOnly) {
                _tree = tree;
                _u = u;
                _v = v;
                _edgeOnly = edgeOnly;
                _done = false;
                _cur = default;
            }

            /// <summary>Advances to the next heavy-chain segment in O(1) time.</summary>
            /// <returns>True if another non-empty segment is available; otherwise false.</returns>
            public bool MoveNext() {
                if (_done) return false;
                int[] hd = _tree.head, ti = _tree.tin, par = _tree.parent;
                if (hd[_u] != hd[_v]) {
                    if (ti[_u] < ti[_v]) (_u, _v) = (_v, _u);
                    int h = hd[_u];
                    _cur = new(ti[h], ti[_u] + 1);
                    _u = par[h];
                    return true;
                }
                _done = true;
                if (ti[_u] > ti[_v]) (_u, _v) = (_v, _u);
                int l = ti[_u] + (_edgeOnly ? 1 : 0);
                int r = ti[_v] + 1;
                if (l >= r) return false;
                _cur = new(l, r);
                return true;
            }

            /// <summary>Gets the current half-open DFS-order segment after <see cref="MoveNext"/> returned true.</summary>
            public readonly Segment Current => _cur;
        }
    }

    /// <summary>Provides an allocation-free view over the oriented heavy-light segments of a directed tree path. Instances must be obtained from <see cref="GetDirectedPath"/>.</summary>
    public readonly struct DirectedPathCollection {
        private readonly Tree _tree;
        private readonly int _u;
        private readonly int _v;
        private readonly bool _edgeOnly;

        internal DirectedPathCollection(Tree tree, int u, int v, bool edgeOnly) {
            _tree = tree;
            _u = u;
            _v = v;
            _edgeOnly = edgeOnly;
        }

        /// <summary>Creates an enumerator over the oriented path segments.</summary>
        /// <returns>An enumerator positioned before the first oriented segment.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Enumerator GetEnumerator() => new(_tree, _u, _v, _edgeOnly);

        /// <summary>Enumerates oriented DFS-order intervals in exact order from source to destination. Instances must be obtained from <see cref="DirectedPathCollection.GetEnumerator"/>.</summary>
        public struct Enumerator {
            private readonly Tree _tree;
            private int _u;
            private int _v;
            private readonly bool _edgeOnly;
            private byte _phase;
            private byte _downCnt;
            private DownBuffer _down;
            private DirectedSegment _cur;

            internal Enumerator(Tree tree, int u, int v, bool edgeOnly) {
                _tree = tree;
                _u = u;
                _v = v;
                _edgeOnly = edgeOnly;
                _phase = 0;
                _downCnt = 0;
                _down = default;
                _cur = default;
            }

            /// <summary>Advances to the next oriented heavy-chain segment in amortized O(1) time.</summary>
            /// <returns>True if another non-empty oriented segment is available; otherwise false.</returns>
            public bool MoveNext() {
                int[] hd = _tree.head, ti = _tree.tin, par = _tree.parent;
                if (_phase == 0) {
                    while (hd[_u] != hd[_v]) {
                        if (ti[_u] > ti[_v]) {
                            int h = hd[_u];
                            _cur = new(ti[h], ti[_u] + 1, true);
                            _u = par[h];
                            return true;
                        }
                        _down[_downCnt++] = _v;
                        _v = par[hd[_v]];
                    }
                    _phase = 1;
                }
                if (_phase == 1) {
                    _phase = 2;
                    if (ti[_u] > ti[_v]) {
                        int l = ti[_v] + (_edgeOnly ? 1 : 0);
                        int r = ti[_u] + 1;
                        if (l < r) {
                            _cur = new(l, r, true);
                            return true;
                        }
                    } else {
                        int l = ti[_u] + (_edgeOnly ? 1 : 0);
                        int r = ti[_v] + 1;
                        if (l < r) {
                            _cur = new(l, r, false);
                            return true;
                        }
                    }
                }
                if (_downCnt == 0) return false;
                int x = _down[--_downCnt];
                _cur = new(ti[hd[x]], ti[x] + 1, false);
                return true;
            }

            /// <summary>Gets the current oriented DFS-order segment after <see cref="MoveNext"/> returned true.</summary>
            public readonly DirectedSegment Current => _cur;
        }
    }
}

/// <summary>Provides factory and weighted-tree extensions for <see cref="Tree"/>.</summary>
public static class TreeExtensions {
    internal static Tree BuildFromGraph<TWeight>(GraphCore<TWeight> core, int root, bool forest) {
        int n = core.head.Length;
        if (n == 0) return new([], [], [], [], [], []);

        int[] par = GC.AllocateUninitializedArray<int>(n);
        Array.Fill(par, -2);
        int[] dep = new int[n];
        int[] bfs = GC.AllocateUninitializedArray<int>(n);
        int[] deg = new int[n];
        int tail = 0, edgeCnt = 0;

        if (!forest) {
            par[root] = -1;
            bfs[tail++] = root;
            for (int h = 0; h < tail; ++h) {
                int u = bfs[h], p = par[u], du = dep[u] + 1;
                for (int e = core.head[u]; e >= 0; e = core.edges[e].Next) {
                    int v = core.edges[e].To;
                    if (v == p) continue;
                    par[v] = u;
                    dep[v] = du;
                    ++deg[u];
                    ++edgeCnt;
                    bfs[tail++] = v;
                }
            }
        } else {
            for (int r = 0; r < n; ++r) {
                if (par[r] != -2) continue;
                par[r] = -1;
                int start = tail;
                bfs[tail++] = r;
                for (int h = start; h < tail; ++h) {
                    int u = bfs[h], p = par[u], du = dep[u] + 1;
                    for (int e = core.head[u]; e >= 0; e = core.edges[e].Next) {
                        int v = core.edges[e].To;
                        if (v == p) continue;
                        par[v] = u;
                        dep[v] = du;
                        ++deg[u];
                        ++edgeCnt;
                        bfs[tail++] = v;
                    }
                }
            }
        }

        int[] chOff = new int[n + 1];
        for (int i = 0; i < n; ++i) chOff[i + 1] = chOff[i] + deg[i];
        int[] chData = GC.AllocateUninitializedArray<int>(edgeCnt);
        Array.Copy(chOff, 0, deg, 0, n);
        for (int i = 0; i < tail; ++i) {
            int u = bfs[i];
            int p = par[u];
            if (p >= 0) chData[deg[p]++] = u;
        }

        Tree.FinishHld(n, par, chOff, chData, bfs, out int[] sz, out int[] ti, out int[] ord, out int[] hd);
        return new(par, dep, sz, ti, ord, hd);
    }

    /// <summary>Builds a rooted tree and heavy-light decomposition from a connected tree graph in O(n) time.</summary>
    /// <param name="graph">The undirected tree, or a directed tree oriented away from <paramref name="root"/>.</param>
    /// <param name="root">The root vertex in [0, VertexCount), or 0 when VertexCount is 0.</param>
    /// <returns>The rooted <see cref="Tree"/> decomposition.</returns>
    public static Tree ToTree<TDir, TWeight>(this Graph<TDir, TWeight> graph, int root = 0)
        where TDir : struct, IGraphDirection<TDir> =>
        BuildFromGraph(graph._core, root, false);

    /// <summary>Builds a rooted forest and heavy-light decomposition from an acyclic undirected graph in O(n) time, rooting each connected component at its smallest vertex.</summary>
    /// <param name="graph">The acyclic undirected graph.</param>
    /// <returns>The rooted <see cref="Tree"/> decomposition of the forest.</returns>
    public static Tree ToForest<TWeight>(this Graph<Undirected, TWeight> graph) =>
        BuildFromGraph(graph._core, 0, true);

    /// <summary>Computes the weighted distance from each vertex's component root in O(n) time.</summary>
    /// <param name="tree">The rooted tree decomposition built over <paramref name="graph"/>.</param>
    /// <param name="graph">The weighted tree or forest graph whose edges include parent-to-child directions.</param>
    /// <returns>An array of length <see cref="Tree.Count"/> containing the root-to-vertex weighted sum for each vertex.</returns>
    public static TWeight[] ComputeDepths<TDir, TWeight>(this Tree tree, Graph<TDir, TWeight> graph)
        where TDir : struct, IGraphDirection<TDir>
        where TWeight : IAdditionOperators<TWeight, TWeight, TWeight>, IAdditiveIdentity<TWeight, TWeight> {
        int n = tree.Count;
        TWeight[] dist = new TWeight[n];
        if (n == 0) return dist;
        Array.Fill(dist, TWeight.AdditiveIdentity);
        var core = graph._core;
        int[] ord = tree.order, par = tree.parent;
        for (int i = 0; i < n; ++i) {
            int u = ord[i];
            TWeight du = dist[u];
            for (int e = core.head[u]; e >= 0; e = core.edges[e].Next) {
                int v = core.edges[e].To;
                if (par[v] == u) dist[v] = du + core.edges[e].Weight;
            }
        }
        return dist;
    }

    /// <summary>Maps each tree edge's weight onto its deeper endpoint in O(n) time, leaving the default weight value at roots.</summary>
    /// <param name="tree">The rooted tree decomposition built over <paramref name="graph"/>.</param>
    /// <param name="graph">The weighted tree or forest graph whose edges include parent-to-child directions.</param>
    /// <returns>An array of length <see cref="Tree.Count"/> where each non-root entry stores the weight of the edge to its parent.</returns>
    public static TWeight[] MapEdgeWeights<TDir, TWeight>(this Tree tree, Graph<TDir, TWeight> graph)
        where TDir : struct, IGraphDirection<TDir> {
        int n = tree.Count;
        TWeight[] res = new TWeight[n];
        var core = graph._core;
        int[] par = tree.parent;
        for (int u = 0; u < n; ++u) {
            for (int e = core.head[u]; e >= 0; e = core.edges[e].Next) {
                int v = core.edges[e].To;
                if (par[v] == u) res[v] = core.edges[e].Weight;
            }
        }
        return res;
    }
}
