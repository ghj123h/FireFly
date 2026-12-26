using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace FireFly.DS;

/// <summary>Represents a functional graph over zero-based vertices where each vertex has exactly one outgoing edge.</summary>
public class FunctionalGraph {
    private readonly int[] next;
    private readonly int[] cycleId;
    private readonly int[] cyclePos;
    private readonly int[] root;
    private readonly int[] depth;
    private readonly int[] cycleVerts;
    private readonly int[] cycleOff;
    private readonly int[] compSize;
    private readonly int[] childOff;
    private readonly int[] childData;
    private readonly int[] treeOrder;
    private readonly int treeCount;
    private readonly int[] subSize;
    private readonly int[] tin;
    private readonly int[] euler;
    private readonly int[] head;

    /// <summary>Builds a functional graph and decomposes it into cycles and hanging trees in O(n) time and O(n) space.</summary>
    /// <param name="next">The outgoing target for each vertex; every entry must be in [0, next.Length).</param>
    public FunctionalGraph(ReadOnlySpan<int> next) {
        int n = next.Length;
        if (n == 0) {
            this.next = [];
            cycleId = [];
            cyclePos = [];
            root = [];
            depth = [];
            cycleVerts = [];
            cycleOff = [0];
            compSize = [];
            childOff = [0];
            childData = [];
            treeOrder = [];
            treeCount = 0;
            subSize = [];
            tin = [];
            euler = [];
            head = [];
            return;
        }

        int[] nxt = next.ToArray();
        int[] deg = new int[n];
        for (int i = 0; i < n; ++i) ++deg[nxt[i]];

        int[] ord = new int[n];
        int tc = 0;
        for (int i = 0; i < n; ++i) {
            if (deg[i] == 0) ord[tc++] = i;
        }
        for (int i = 0; i < tc; ++i) {
            int p = nxt[ord[i]];
            if (--deg[p] == 0) ord[tc++] = p;
        }

        int[] cid = new int[n];
        int[] cpos = new int[n];
        int[] rt = new int[n];
        int[] dep = new int[n];
        int[] cVerts = new int[n - tc];
        List<int> cOffList = [0];
        int cv = 0;
        for (int i = 0; i < n; ++i) {
            if (deg[i] == 0) continue;
            int id = cOffList.Count - 1;
            int pos = 0;
            int u = i;
            while (deg[u] != 0) {
                deg[u] = 0;
                cid[u] = id;
                cpos[u] = pos++;
                rt[u] = u;
                cVerts[cv++] = u;
                u = nxt[u];
            }
            cOffList.Add(cv);
        }
        int[] cOff = cOffList.ToArray();

        for (int i = tc - 1; i >= 0; --i) {
            int u = ord[i];
            int p = nxt[u];
            rt[u] = rt[p];
            cid[u] = cid[p];
            dep[u] = dep[p] + 1;
        }

        int[] sub = new int[n];
        Array.Fill(sub, 1);
        int[] heavy = new int[n];
        Array.Fill(heavy, -1);
        for (int i = 0; i < tc; ++i) {
            int u = ord[i];
            int p = nxt[u];
            ++deg[p];
            sub[p] += sub[u];
            if (heavy[p] == -1 || sub[u] > sub[heavy[p]]) heavy[p] = u;
        }

        int cycleCnt = cOff.Length - 1;
        int[] cSize = new int[cycleCnt];
        for (int id = 0; id < cycleCnt; ++id) {
            int s = 0;
            for (int i = cOff[id], e = cOff[id + 1]; i < e; ++i) s += sub[cVerts[i]];
            cSize[id] = s;
        }

        int[] chOff = new int[n + 1];
        for (int i = 0; i < n; ++i) chOff[i + 1] = chOff[i] + deg[i];
        int[] chData = new int[tc];
        for (int i = 0; i < n; ++i) {
            int off = chOff[i];
            if (heavy[i] != -1) {
                chData[off] = heavy[i];
                deg[i] = off + 1;
            } else {
                deg[i] = off;
            }
        }
        for (int i = 0; i < tc; ++i) {
            int u = ord[i];
            int p = nxt[u];
            if (u != heavy[p]) chData[deg[p]++] = u;
        }

        int[] ti = new int[n];
        int[] eu = new int[n];
        int[] hd = new int[n];
        int[] stk = heavy;
        int timer = 0;
        for (int i = 0; i < cVerts.Length; ++i) {
            int r = cVerts[i];
            hd[r] = r;
            int top = 0;
            stk[top++] = r;
            while (top > 0) {
                int u = stk[--top];
                ti[u] = timer;
                eu[timer++] = u;
                int s = chOff[u], e = chOff[u + 1];
                for (int j = e - 1; j >= s; --j) {
                    int v = chData[j];
                    hd[v] = j == s ? hd[u] : v;
                    stk[top++] = v;
                }
            }
        }

        this.next = nxt;
        cycleId = cid;
        cyclePos = cpos;
        root = rt;
        depth = dep;
        cycleVerts = cVerts;
        cycleOff = cOff;
        compSize = cSize;
        childOff = chOff;
        childData = chData;
        treeOrder = ord;
        treeCount = tc;
        subSize = sub;
        tin = ti;
        euler = eu;
        head = hd;
    }

    /// <summary>Gets the number of vertices (and edges) in the graph.</summary>
    public int Count => next.Length;

    /// <summary>Gets the number of cycles, which equals the number of weakly connected components.</summary>
    public int CycleCount => compSize.Length;

    /// <summary>Gets the single outgoing target of a vertex.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>).</param>
    /// <returns>The outgoing neighbor of <paramref name="u"/>.</returns>
    public int this[int u] {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => next[u];
    }

    /// <summary>Gets all non-cycle vertices in bottom-up topological order so every tree vertex appears before its parent.</summary>
    public ReadOnlySpan<int> TreeOrder => treeOrder.AsSpan(0, treeCount);

    /// <summary>Gets all vertices in forest DFS pre-order so each tree subtree forms a contiguous slice [<see cref="Tin"/>(u), <see cref="Tout"/>(u)).</summary>
    public ReadOnlySpan<int> EulerOrder => euler;

    /// <summary>Determines whether a vertex lies on a directed cycle.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>).</param>
    /// <returns>True if <paramref name="u"/> lies on a cycle; otherwise false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOnCycle(int u) => depth[u] == 0;

    /// <summary>Gets the cycle and weakly connected component index of a vertex.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>).</param>
    /// <returns>The zero-based cycle index in [0, <see cref="CycleCount"/>).</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CycleId(int u) => cycleId[u];

    /// <summary>Gets the zero-based position of a cycle vertex within its cycle.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>); it must lie on a cycle.</param>
    /// <returns>The zero-based index of <paramref name="u"/> in the span returned by <see cref="GetCycle"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CyclePos(int u) => cyclePos[u];

    /// <summary>Gets the length of the cycle in a vertex's connected component.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>).</param>
    /// <returns>The number of vertices on the cycle reachable from <paramref name="u"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CycleLength(int u) {
        int id = cycleId[u];
        return cycleOff[id + 1] - cycleOff[id];
    }

    /// <summary>Gets the predecessor of a cycle vertex along its directed cycle.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>); it must lie on a cycle.</param>
    /// <returns>The unique cycle vertex whose outgoing edge points to <paramref name="u"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int CyclePrev(int u) {
        int id = cycleId[u];
        int s = cycleOff[id];
        int p = cyclePos[u] - 1;
        if (p < 0) p = cycleOff[id + 1] - s - 1;
        return cycleVerts[s + p];
    }

    /// <summary>Gets the total number of vertices in a weakly connected component.</summary>
    /// <param name="cycleId">The cycle index in [0, <see cref="CycleCount"/>).</param>
    /// <returns>The number of vertices in component <paramref name="cycleId"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ComponentSize(int cycleId) => compSize[cycleId];

    /// <summary>Gets the vertices of a cycle in directed traversal order.</summary>
    /// <param name="cycleId">The cycle index in [0, <see cref="CycleCount"/>).</param>
    /// <returns>A read-only span containing the cycle vertices in order along outgoing edges.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<int> GetCycle(int cycleId) {
        int s = cycleOff[cycleId];
        return cycleVerts.AsSpan(s, cycleOff[cycleId + 1] - s);
    }

    /// <summary>Gets the first cycle vertex reached from a vertex.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>).</param>
    /// <returns>The root of the hanging tree containing <paramref name="u"/>, or <paramref name="u"/> itself if it lies on a cycle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Root(int u) => root[u];

    /// <summary>Gets the distance from a vertex to its cycle root.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>).</param>
    /// <returns>The number of steps from <paramref name="u"/> to <see cref="Root"/>, which is zero iff <paramref name="u"/> lies on a cycle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Depth(int u) => depth[u];

    /// <summary>Gets the number of vertices in a vertex's subtree within its hanging tree, including the vertex itself.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>).</param>
    /// <returns>The subtree size of <paramref name="u"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int SubtreeSize(int u) => subSize[u];

    /// <summary>Gets the non-cycle vertices whose outgoing edge points to a vertex.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>).</param>
    /// <returns>A read-only span of tree children of <paramref name="u"/>, excluding any cycle predecessor or self-loop.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<int> GetTreeChildren(int u) {
        int s = childOff[u];
        return childData.AsSpan(s, childOff[u + 1] - s);
    }

    /// <summary>Gets the zero-based forest DFS entry index of a vertex.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>).</param>
    /// <returns>The entry index of <paramref name="u"/> in <see cref="EulerOrder"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Tin(int u) => tin[u];

    /// <summary>Gets the exclusive forest DFS exit index of a vertex's subtree.</summary>
    /// <param name="u">The vertex index in [0, <see cref="Count"/>).</param>
    /// <returns>The exclusive end index of <paramref name="u"/>'s subtree in <see cref="EulerOrder"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Tout(int u) => tin[u] + subSize[u];

    /// <summary>Determines whether one vertex is an ancestor of another within the same hanging tree.</summary>
    /// <param name="ancestor">The candidate ancestor vertex in [0, <see cref="Count"/>).</param>
    /// <param name="u">The candidate descendant vertex in [0, <see cref="Count"/>).</param>
    /// <returns>True if <paramref name="ancestor"/> lies on the tree path from <paramref name="u"/> to <see cref="Root"/>; otherwise false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsTreeAncestor(int ancestor, int u) {
        int t = tin[ancestor], tu = tin[u];
        return t <= tu && tu < t + subSize[ancestor];
    }

    /// <summary>Computes the vertex reached after following outgoing edges a given number of times in O(log n) time, or O(1) time once the cycle is reached.</summary>
    /// <param name="u">The starting vertex in [0, <see cref="Count"/>).</param>
    /// <param name="k">The nonnegative number of steps to advance.</param>
    /// <returns>The vertex reached after <paramref name="k"/> steps from <paramref name="u"/>.</returns>
    public int Jump(int u, long k) {
        int d = depth[u];
        if (k >= d) {
            int r = root[u];
            int id = cycleId[r];
            int s = cycleOff[id];
            int len = cycleOff[id + 1] - s;
            int pos = cyclePos[r] + (int)((k - d) % len);
            if (pos >= len) pos -= len;
            return cycleVerts[s + pos];
        }
        int target = d - (int)k;
        while (depth[head[u]] > target) u = next[head[u]];
        return euler[tin[u] - (depth[u] - target)];
    }

    /// <summary>Computes the vertex reached from every vertex after a given number of steps in O(n) time and O(n) space.</summary>
    /// <param name="k">The nonnegative number of steps to advance.</param>
    /// <returns>An array of length <see cref="Count"/> whose element u is the vertex reached after <paramref name="k"/> steps from u.</returns>
    public int[] JumpAll(long k) {
        int n = next.Length;
        int[] res = new int[n];
        if (n == 0) return res;
        if (k == 0) {
            for (int i = 0; i < n; ++i) res[i] = i;
            return res;
        }
        int[] path = new int[n];
        for (int i = 0; i < n; ++i) {
            int u = euler[i];
            int d = depth[u];
            path[d] = u;
            if (k < d) {
                res[u] = path[d - (int)k];
            } else {
                int r = root[u];
                int id = cycleId[r];
                int s = cycleOff[id];
                int len = cycleOff[id + 1] - s;
                int pos = cyclePos[r] + (int)((k - d) % len);
                if (pos >= len) pos -= len;
                res[u] = cycleVerts[s + pos];
            }
        }
        return res;
    }

    /// <summary>Computes the minimum number of steps required to reach one vertex from another.</summary>
    /// <param name="u">The starting vertex in [0, <see cref="Count"/>).</param>
    /// <param name="v">The target vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The smallest nonnegative step count from <paramref name="u"/> to <paramref name="v"/>, or -1 if <paramref name="v"/> is unreachable from <paramref name="u"/>.</returns>
    public int Distance(int u, int v) {
        if (cycleId[u] != cycleId[v]) return -1;
        if (depth[v] == 0) {
            int r = root[u];
            int id = cycleId[r];
            int len = cycleOff[id + 1] - cycleOff[id];
            int diff = cyclePos[v] - cyclePos[r];
            if (diff < 0) diff += len;
            return depth[u] + diff;
        }
        return IsTreeAncestor(v, u) ? depth[u] - depth[v] : -1;
    }

    /// <summary>Computes the lowest common ancestor of two vertices within the same hanging tree in O(log n) time.</summary>
    /// <param name="u">The first vertex in [0, <see cref="Count"/>).</param>
    /// <param name="v">The second vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The lowest common ancestor of <paramref name="u"/> and <paramref name="v"/>, or -1 if they belong to different hanging trees.</returns>
    public int TreeLca(int u, int v) {
        if (root[u] != root[v]) return -1;
        while (head[u] != head[v]) {
            if (depth[head[u]] < depth[head[v]]) (u, v) = (v, u);
            u = next[head[u]];
        }
        return depth[u] < depth[v] ? u : v;
    }

    /// <summary>Computes the smallest nonnegative time at which two simultaneous walks starting from two vertices reach the same vertex in O(log n) time.</summary>
    /// <param name="u">The first starting vertex in [0, <see cref="Count"/>).</param>
    /// <param name="v">The second starting vertex in [0, <see cref="Count"/>).</param>
    /// <returns>The smallest nonnegative integer t such that jumping t steps from <paramref name="u"/> and <paramref name="v"/> yields the same vertex, or -1 if they never coincide simultaneously.</returns>
    public int MeetTime(int u, int v) {
        if (cycleId[u] != cycleId[v]) return -1;
        int du = depth[u], dv = depth[v];
        if (du == dv) {
            if (root[u] != root[v]) return -1;
            return du - depth[TreeLca(u, v)];
        }
        if (du < dv) {
            (u, v) = (v, u);
            (du, dv) = (dv, du);
        }
        int ru = root[u], rv = root[v];
        int id = cycleId[ru];
        int len = cycleOff[id + 1] - cycleOff[id];
        int pos = (int)((cyclePos[rv] + (long)(du - dv)) % len);
        return pos == cyclePos[ru] ? du : -1;
    }
}
