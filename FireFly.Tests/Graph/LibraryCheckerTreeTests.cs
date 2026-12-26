using System;
using System.Collections.Generic;
using AtCoder;
using FireFly.DS;
using FireFly.Graph;
using Xunit;
using Z = AtCoder.StaticModInt<AtCoder.Mod998244353>;

namespace FireFly.Tests.Graph;

/// <summary>
/// End-to-end verification against official Yosupo Library Checker Tree problems,
/// official sample cases, and Yosupo adversarial killer generators.
/// </summary>
public class LibraryCheckerTreeTests {
    // -------------------------------------------------------------------------
    // 1. Lowest Common Ancestor (https://judge.yosupo.jp/problem/lca)
    // -------------------------------------------------------------------------
    private static int[] SolveLca(int[] pFrom1, (int U, int V)[] queries, bool standaloneGraph) {
        int n = pFrom1.Length + 1;
        SvLca lca;
        if (standaloneGraph) {
            Graph<Undirected, NoWeight> g = new(n, n - 1);
            for (int i = 1; i < n; ++i) g.AddEdge(pFrom1[i - 1], i);
            lca = g.ToFastLca(0);
        } else {
            int[] par = new int[n];
            par[0] = -1;
            Array.Copy(pFrom1, 0, par, 1, n - 1);
            lca = new Tree(par).ToFastLca();
        }
        int[] ans = new int[queries.Length];
        for (int i = 0; i < queries.Length; ++i) {
            ans[i] = lca.Lca(queries[i].U, queries[i].V);
        }
        return ans;
    }

    [Fact]
    public void Yosupo_Lca_OfficialExampleAndStress() {
        // Official example_00.in: N=5, Q=5, p=[0, 0, 2, 2]
        int[] p = [0, 0, 2, 2];
        (int U, int V)[] qs = [(0, 1), (0, 4), (1, 2), (2, 3), (3, 4)];
        int[] expected = [0, 0, 0, 2, 2];
        Assert.Equal(expected, SolveLca(p, qs, false));
        Assert.Equal(expected, SolveLca(p, qs, true));

        // Large Stress (N = 100_000, Q = 200_000) cross-checking SvLca vs Tree.Lca
        const int n = 100_000, q = 200_000;
        Random rng = new(35);
        int[] par = new int[n];
        par[0] = -1;
        Graph<Undirected, NoWeight> g = new(n, n - 1);
        for (int i = 1; i < n; ++i) {
            int fa = i < n / 2 ? i - 1 : rng.Next(i); // half deep line + half random (almost_line)
            par[i] = fa;
            g.AddEdge(fa, i);
        }
        Tree tree = new(par);
        SvLca svTree = tree.ToFastLca();
        SvLca svGraph = g.ToFastLca(0);
        for (int i = 0; i < q; ++i) {
            int u = rng.Next(n), v = rng.Next(n);
            int hldAns = tree.Lca(u, v);
            Assert.Equal(hldAns, svTree.Lca(u, v));
            Assert.Equal(hldAns, svGraph.Lca(u, v));
        }
    }

    // -------------------------------------------------------------------------
    // 2. Jump on Tree (https://judge.yosupo.jp/problem/jump_on_tree)
    // -------------------------------------------------------------------------
    private static int[] SolveJumpOnTree(int n, (int A, int B)[] edges, (int S, int T, int I)[] queries) {
        Graph<Undirected, NoWeight> g = new(n, n - 1);
        foreach (var (a, b) in edges) g.AddEdge(a, b);
        Tree tree = g.ToTree(0);
        int[] ans = new int[queries.Length];
        for (int q = 0; q < queries.Length; ++q) {
            var (s, t, i) = queries[q];
            ans[q] = tree.Jump(s, t, i);
        }
        return ans;
    }

    [Fact]
    public void Yosupo_JumpOnTree_OfficialExample() {
        // Official example_00.in
        (int, int)[] edges = [(0, 1), (1, 2), (2, 3), (1, 4), (4, 7), (1, 5), (2, 6)];
        (int, int, int)[] qs = [
            (5, 5, 0), (5, 5, 1),
            (4, 3, 0), (4, 3, 1), (4, 3, 2), (4, 3, 3), (4, 3, 4),
            (6, 7, 0), (6, 7, 1), (6, 7, 2), (6, 7, 3), (6, 7, 4), (6, 7, 5),
        ];
        int[] expected = [5, -1, 4, 1, 2, 3, -1, 6, 2, 1, 4, 7, -1];
        Assert.Equal(expected, SolveJumpOnTree(8, edges, qs));
    }

    // -------------------------------------------------------------------------
    // 3. Vertex Add Path Sum (https://judge.yosupo.jp/problem/vertex_add_path_sum)
    // -------------------------------------------------------------------------
    private static List<long> SolveVertexAddPathSum(
        long[] initA, (int U, int V)[] edges, (int Type, int A, long B)[] queries) {
        int n = initA.Length;
        Graph<Undirected, NoWeight> g = new(n, Math.Max(0, n - 1));
        foreach (var (u, v) in edges) g.AddEdge(u, v);
        Tree tree = g.ToTree(0);

        long[] ordered = new long[n];
        for (int u = 0; u < n; ++u) ordered[tree.Tin(u)] = initA[u];
        Fenwick<long> bit = new(ordered);

        List<long> res = [];
        foreach (var (type, a, b) in queries) {
            if (type == 0) {
                bit.Update(tree.Tin(a) + 1, b);
            } else {
                long sum = 0;
                int v = (int)b;
                foreach (var (l, r) in tree.GetPath(a, v)) {
                    sum += bit.Query(r) - bit.Query(l);
                }
                res.Add(sum);
            }
        }
        return res;
    }

    [Fact]
    public void Yosupo_VertexAddPathSum_OfficialExample() {
        // Official example_00.in
        long[] a = [1, 10, 100, 1000, 10000];
        (int, int)[] edges = [(0, 1), (1, 2), (2, 3), (1, 4)];
        (int, int, long)[] qs = [
            (1, 0, 3),
            (1, 2, 4),
            (0, 1, 100000),
            (1, 1, 3),
            (1, 3, 2),
        ];
        Assert.Equal([1111L, 10110L, 101110L, 1100L], SolveVertexAddPathSum(a, edges, qs));
    }

    // -------------------------------------------------------------------------
    // 4. Vertex Set Path Composite (https://judge.yosupo.jp/problem/vertex_set_path_composite)
    // -------------------------------------------------------------------------
    private readonly record struct Affine(Z A, Z B) {
        public Z Eval(Z x) => A * x + B;
    }

    private readonly record struct BiAffine(Affine Fwd, Affine Rev) {
        public static BiAffine Single(Z a, Z b) {
            Affine f = new(a, b);
            return new(f, f);
        }
    }

    private struct BiAffineOp : ISegtreeOperator<BiAffine> {
        public BiAffine Identity => new(new(1, 0), new(1, 0));

        private static Affine Compose(Affine first, Affine second) =>
            new(second.A * first.A, second.A * first.B + second.B);

        public BiAffine Operate(BiAffine l, BiAffine r) =>
            new(Compose(l.Fwd, r.Fwd), Compose(r.Rev, l.Rev));
    }

    private static List<uint> SolveVertexSetPathComposite(
        (int A, int B)[] initFn, (int U, int V)[] edges, (int Type, int P, int C, int D)[] queries) {
        int n = initFn.Length;
        Graph<Undirected, NoWeight> g = new(n, Math.Max(0, n - 1));
        foreach (var (u, v) in edges) g.AddEdge(u, v);
        Tree tree = g.ToTree(0);

        BiAffine[] init = new BiAffine[n];
        for (int u = 0; u < n; ++u) {
            init[tree.Tin(u)] = BiAffine.Single(initFn[u].A, initFn[u].B);
        }
        Segtree<BiAffine, BiAffineOp> seg = new(init);

        List<uint> res = [];
        foreach (var (type, p, c, d) in queries) {
            if (type == 0) {
                seg[tree.Tin(p)] = BiAffine.Single(c, d);
            } else {
                int u = p, v = c;
                Z x = d;
                foreach (var (l, r, rev) in tree.GetDirectedPath(u, v)) {
                    BiAffine prod = seg.Prod(l, r);
                    x = rev ? prod.Rev.Eval(x) : prod.Fwd.Eval(x);
                }
                res.Add((uint)x.Value);
            }
        }
        return res;
    }

    [Fact]
    public void Yosupo_VertexSetPathComposite_OfficialExamplesAndAdversarialKillers() {
        // Official example_00.in
        (int, int)[] fn0 = [(1, 2), (3, 4), (5, 6), (7, 8), (9, 10)];
        (int, int)[] e0 = [(0, 1), (1, 2), (2, 3), (2, 4)];
        (int, int, int, int)[] q0 = [
            (1, 0, 3, 11),
            (1, 2, 4, 12),
            (0, 2, 13, 14),
            (1, 0, 4, 15),
            (1, 2, 2, 16),
        ];
        // Path 0->1->2->3 on x=11: f0(11)=13, f1(13)=43, f2(43)=221, f3(221)=1555
        // Path 2->4 on x=12: f2(12)=66, f4(66)=604
        // Update f2 = 13x+14; Path 0->1->2->4 on x=15: f0(15)=17, f1(17)=55, f2(55)=729, f4(729)=6571
        // Path 2->2 on x=16: f2(16)=222
        Assert.Equal([1555u, 604u, 6571u, 222u], SolveVertexSetPathComposite(fn0, e0, q0));

        // Official example_01.in
        (int, int)[] fn1 = [(1, 2), (2, 3), (3, 4), (4, 5), (5, 6), (6, 7), (7, 8)];
        (int, int)[] e1 = [(0, 1), (1, 2), (0, 3), (3, 4), (0, 5), (5, 6)];
        (int, int, int, int)[] q1 = [
            (1, 2, 4, 1),
            (1, 4, 6, 1),
            (1, 6, 2, 1),
            (0, 1, 20, 30),
            (1, 2, 4, 1),
            (1, 4, 6, 1),
            (1, 6, 2, 1),
        ];
        // Verify example_01 against naive path composition:
        Assert.Equal(NaiveVertexSetPathComposite(fn1, e1, q1), SolveVertexSetPathComposite(fn1, e1, q1));

        // Port of Yosupo worst_for_path_decomposition.cpp (LG = 7 -> complete binary tree subdivided to N = 900)
        VerifyWorstForPathDecomposition(lg: 7, n: 900, qCount: 400);

        // Port of Yosupo long-path-decomposition_killer.cpp (sqrtn = 25 -> N = 625)
        VerifyLongPathDecompositionKiller(sqrtn: 25, qCount: 300);
    }

    private static List<uint> NaiveVertexSetPathComposite(
        (int A, int B)[] initFn, (int U, int V)[] edges, (int Type, int P, int C, int D)[] queries) {
        int n = initFn.Length;
        Affine[] fn = new Affine[n];
        for (int i = 0; i < n; ++i) fn[i] = new(initFn[i].A, initFn[i].B);
        List<int>[] adj = new List<int>[n];
        for (int i = 0; i < n; ++i) adj[i] = [];
        foreach (var (u, v) in edges) {
            adj[u].Add(v);
            adj[v].Add(u);
        }

        int[] par = new int[n];
        List<uint> res = [];
        foreach (var (type, p, c, d) in queries) {
            if (type == 0) {
                fn[p] = new(c, d);
            } else {
                int u = p, v = c;
                Array.Fill(par, -2);
                Queue<int> q = new();
                par[v] = -1;
                q.Enqueue(v);
                while (q.Count > 0) {
                    int x = q.Dequeue();
                    if (x == u) break;
                    foreach (int y in adj[x]) {
                        if (par[y] != -2) continue;
                        par[y] = x;
                        q.Enqueue(y);
                    }
                }
                Z val = d;
                for (int cur = u; cur != -1; cur = par[cur]) val = fn[cur].Eval(val);
                res.Add((uint)val.Value);
            }
        }
        return res;
    }

    private static void VerifyWorstForPathDecomposition(int lg, int n, int qCount) {
        Random rng = new(190);
        int leafBegin = 2 << lg, leafMid = 3 << lg, leafEnd = 4 << lg;
        int[] top = new int[leafEnd];
        for (int i = 0; i < leafEnd; ++i) top[i] = i;

        List<(int, int)> rawEdges = new(n - 1);
        for (int i = leafEnd; i < n; ++i) {
            int u = rng.Next(leafBegin, leafEnd) >> rng.Next(1, lg + 1);
            rawEdges.Add((i, top[u]));
            top[u] = i;
        }
        for (int i = 1; i < leafEnd; ++i) rawEdges.Add((top[i], i / 2));

        int[] perm = new int[n];
        for (int i = 0; i < n; ++i) perm[i] = i;
        for (int i = n - 1; i > 1; --i) {
            int j = rng.Next(1, i + 1);
            (perm[i], perm[j]) = (perm[j], perm[i]);
        }

        (int, int)[] edges = new (int, int)[rawEdges.Count];
        for (int i = 0; i < rawEdges.Count; ++i) {
            var (u, v) = rawEdges[i];
            edges[i] = rng.Next(2) == 0 ? (perm[u], perm[v]) : (perm[v], perm[u]);
        }

        (int, int)[] fn = new (int, int)[n];
        for (int i = 0; i < n; ++i) fn[i] = (rng.Next(1, 998244353), rng.Next(0, 998244353));

        (int, int, int, int)[] qs = new (int, int, int, int)[qCount];
        for (int i = 0; i < qCount; ++i) {
            if (rng.Next(10) == 0) {
                qs[i] = (0, rng.Next(n), rng.Next(1, 998244353), rng.Next(0, 998244353));
            } else {
                int u = perm[rng.Next(leafBegin, leafMid)];
                int v = perm[rng.Next(leafMid, leafEnd)];
                if (rng.Next(2) == 0) (u, v) = (v, u);
                qs[i] = (1, u, v, rng.Next(0, 998244353));
            }
        }
        Assert.Equal(NaiveVertexSetPathComposite(fn, edges, qs), SolveVertexSetPathComposite(fn, edges, qs));
    }

    private static void VerifyLongPathDecompositionKiller(int sqrtn, int qCount) {
        Random rng = new(191);
        int n = sqrtn * sqrtn;
        List<(int, int)> edgeList = new(n - 1);
        int len = 2 * sqrtn - 1, pr = 0;
        while (len > 1) {
            edgeList.Add((pr, pr + len));
            for (int i = 0; i < len - 1; ++i) edgeList.Add((pr + i, pr + i + 1));
            pr += len;
            len -= 2;
        }
        (int, int)[] edges = [.. edgeList];
        (int, int)[] fn = new (int, int)[n];
        for (int i = 0; i < n; ++i) fn[i] = (rng.Next(1, 998244353), rng.Next(0, 998244353));

        (int, int, int, int)[] qs = new (int, int, int, int)[qCount];
        for (int i = 0; i < qCount; ++i) {
            if (i % 5 == 0) qs[i] = (0, rng.Next(n), rng.Next(1, 998244353), rng.Next(0, 998244353));
            else qs[i] = (1, i % 2 == 0 ? 0 : n - 1, i % 2 == 0 ? n - 1 : 0, rng.Next(0, 998244353));
        }
        Assert.Equal(NaiveVertexSetPathComposite(fn, edges, qs), SolveVertexSetPathComposite(fn, edges, qs));
    }

    // -------------------------------------------------------------------------
    // 5. Vertex Add Subtree Sum (https://judge.yosupo.jp/problem/vertex_add_subtree_sum)
    // -------------------------------------------------------------------------
    private static List<long> SolveVertexAddSubtreeSum(
        long[] initA, int[] pFrom1, (int Type, int U, long X)[] queries) {
        int n = initA.Length;
        int[] par = new int[n];
        par[0] = -1;
        Array.Copy(pFrom1, 0, par, 1, n - 1);
        Tree tree = new(par);

        long[] ordered = new long[n];
        for (int u = 0; u < n; ++u) ordered[tree.Tin(u)] = initA[u];
        Fenwick<long> bit = new(ordered);

        List<long> res = [];
        foreach (var (type, u, x) in queries) {
            if (type == 0) {
                bit.Update(tree.Tin(u) + 1, x);
            } else {
                var (l, r) = tree.Subtree(u);
                res.Add(bit.Query(r) - bit.Query(l));
            }
        }
        return res;
    }

    [Fact]
    public void Yosupo_VertexAddSubtreeSum_OfficialExample() {
        // Official example_00.in
        long[] a = [1, 10, 100, 1000, 10000];
        int[] p = [0, 1, 2, 2];
        (int, int, long)[] qs = [
            (1, 1, 0),
            (1, 2, 0),
            (0, 1, 100000),
            (1, 0, 0),
            (1, 3, 0),
        ];
        Assert.Equal([11110L, 11100L, 111111L, 1000L], SolveVertexAddSubtreeSum(a, p, qs));
    }

    // -------------------------------------------------------------------------
    // 6. Frequency Table of Tree Distance (https://judge.yosupo.jp/problem/frequency_table_of_tree_distance)
    //    Solved independently via BOTH CentroidTree + NTT AND Binarize + EdgeCentroidTree + NTT!
    // -------------------------------------------------------------------------
    private static long[] SolveFrequencyTableViaCentroid(int n, (int A, int B)[] edges) {
        if (n <= 1) return [];
        Graph<Undirected, NoWeight> g = new(n, n - 1);
        foreach (var (a, b) in edges) g.AddEdge(a, b);
        CentroidTree ct = g.ToCentroidTree();

        long[] ans = new long[n - 1];
        int[] bfs = new int[n];
        int[] fa = new int[n];
        int[] dep = new int[n];
        long[] tot = new long[n];
        long[] sub = new long[n];

        foreach (int c in ct.Order) {
            int lvl = ct.Level(c);
            tot[0] = 1;
            int maxTot = 0;

            foreach (int nb in g.GetNeighbors(c)) {
                if (ct.Level(nb) <= lvl) continue;
                fa[nb] = c;
                dep[nb] = 1;
                bfs[0] = nb;
                int tail = 1, maxSub = 1;
                for (int h = 0; h < tail; ++h) {
                    int u = bfs[h], p = fa[u], du = dep[u];
                    if (du > maxSub) maxSub = du;
                    foreach (int v in g.GetNeighbors(u)) {
                        if (v == p || ct.Level(v) <= lvl) continue;
                        fa[v] = u;
                        dep[v] = du + 1;
                        bfs[tail++] = v;
                    }
                }

                Array.Clear(sub, 0, maxSub + 1);
                for (int i = 0; i < tail; ++i) ++sub[dep[bfs[i]]];

                long[] subSq = MathLib.ConvolutionLong(sub.AsSpan(0, maxSub + 1), sub.AsSpan(0, maxSub + 1));
                for (int k = 1; (k << 1) < subSq.Length; ++k) subSq[k << 1] -= sub[k];
                for (int d = 1; d < subSq.Length && d < n; ++d) ans[d - 1] -= subSq[d] >> 1;

                if (maxSub > maxTot) {
                    Array.Clear(tot, maxTot + 1, maxSub - maxTot);
                    maxTot = maxSub;
                }
                for (int d = 1; d <= maxSub; ++d) tot[d] += sub[d];
            }

            if (maxTot > 0) {
                long[] totSq = MathLib.ConvolutionLong(tot.AsSpan(0, maxTot + 1), tot.AsSpan(0, maxTot + 1));
                for (int k = 1; (k << 1) < totSq.Length; ++k) totSq[k << 1] -= tot[k];
                for (int d = 1; d < totSq.Length && d < n; ++d) ans[d - 1] += totSq[d] >> 1;
            }
        }
        return ans;
    }

    private static long[] SolveFrequencyTableViaEdgeCentroid(int n, (int A, int B)[] edges) {
        if (n <= 1) return [];
        Graph<Undirected, NoWeight> g = new(n, n - 1);
        foreach (var (a, b) in edges) g.AddEdge(a, b);

        Graph<Undirected, int> bin = g.Binarize(0);
        EdgeCentroidTree ect = bin.ToEdgeCentroidTree();
        int m = bin.VertexCount;

        long[] ans = new long[n - 1];
        int[] q = new int[m];
        int[] fa = new int[m];
        int[] dep = new int[m];
        long[] cntL = new long[n];
        long[] cntR = new long[n];

        foreach (int id in ect.Order) {
            int lvl = ect.Level(id);
            var (su, sv) = ect.SplitEdge(id);
            int wSplit = ect.SplitWeight(bin, id);

            int maxL = CollectHistogram(ect, bin, su, lvl, n, q, fa, dep, cntL);
            if (maxL < 0) continue;
            int maxR = CollectHistogram(ect, bin, sv, lvl, n, q, fa, dep, cntR);
            if (maxR < 0) continue;

            long[] conv = MathLib.ConvolutionLong(cntL.AsSpan(0, maxL + 1), cntR.AsSpan(0, maxR + 1));
            for (int d = 0; d < conv.Length; ++d) {
                int dist = d + wSplit;
                if (dist >= 1 && dist < n) ans[dist - 1] += conv[d];
            }
        }
        return ans;
    }

    private static int CollectHistogram(
        EdgeCentroidTree ect, Graph<Undirected, int> bin,
        int start, int lvl, int realN,
        int[] q, int[] fa, int[] dep, long[] hist) {
        fa[start] = -1;
        dep[start] = 0;
        q[0] = start;
        int tail = 1, maxRealDep = -1;
        for (int h = 0; h < tail; ++h) {
            int u = q[h], p = fa[u], du = dep[u];
            if (u < realN && du > maxRealDep) maxRealDep = du;
            foreach (var (v, w) in ect.GetActiveEdges(bin, u, lvl)) {
                if (v == p) continue;
                fa[v] = u;
                dep[v] = du + w;
                q[tail++] = v;
            }
        }
        if (maxRealDep < 0) return -1;
        Array.Clear(hist, 0, maxRealDep + 1);
        for (int i = 0; i < tail; ++i) {
            int u = q[i];
            if (u < realN) ++hist[dep[u]];
        }
        return maxRealDep;
    }

    [Fact]
    public void Yosupo_FrequencyTableOfTreeDistance_OfficialExampleAndLineStar() {
        // Official example_00.in (N = 8): deg(1)=4, deg(2)=3, deg(4)=2 => dist-2 = C(4,2)+C(3,2)+C(2,2) = 10, diameter = 4
        (int, int)[] exEdges = [(0, 1), (1, 2), (2, 3), (1, 4), (4, 7), (1, 5), (2, 6)];
        long[] expected = [7, 10, 9, 2, 0, 0, 0];
        Assert.Equal(expected, SolveFrequencyTableViaCentroid(8, exEdges));
        Assert.Equal(expected, SolveFrequencyTableViaEdgeCentroid(8, exEdges));

        // Port of Yosupo line_star.cpp (N = 2000) cross-checking Centroid D&C, Edge D&C, and Naive BFS!
        const int n = 2000;
        Random rng = new(292);
        int[] v = new int[n];
        for (int i = 0; i < n; ++i) v[i] = i;
        for (int i = n - 1; i > 0; --i) {
            int j = rng.Next(i + 1);
            (v[i], v[j]) = (v[j], v[i]);
        }
        int k = n / 2;
        (int A, int B)[] lsEdges = new (int, int)[n - 1];
        int idx = 0;
        for (int i = 1; i < k; ++i) lsEdges[idx++] = (v[i - 1], v[i]);
        for (int i = k; i < n; ++i) lsEdges[idx++] = (v[0], v[i]);

        long[] centAns = SolveFrequencyTableViaCentroid(n, lsEdges);
        long[] edgeAns = SolveFrequencyTableViaEdgeCentroid(n, lsEdges);
        Assert.Equal(centAns, edgeAns);

        Graph<Undirected, NoWeight> g = new(n, n - 1);
        foreach (var (a, b) in lsEdges) g.AddEdge(a, b);
        Tree tree = g.ToTree(0);
        SvLca lca = tree.ToFastLca();
        long[] naive = new long[n - 1];
        for (int i = 0; i < n; ++i) {
            for (int j = i + 1; j < n; ++j) {
                int d = tree.Depth(i) + tree.Depth(j) - 2 * tree.Depth(lca.Lca(i, j));
                ++naive[d - 1];
            }
        }
        Assert.Equal(naive, centAns);
    }

    // -------------------------------------------------------------------------
    // 7. Vertex Add Range Contour Sum on Tree
    //    (https://judge.yosupo.jp/problem/vertex_add_range_contour_sum_on_tree)
    //    Dynamic CentroidTree + Tree + SvLca + Fenwick<long>
    // -------------------------------------------------------------------------
    private static List<long> SolveVertexAddRangeContourSum(
        long[] initA, (int U, int V)[] edges, (int Type, int P, long A, int B)[] queries) {
        int n = initA.Length;
        Graph<Undirected, NoWeight> g = new(n, Math.Max(0, n - 1));
        foreach (var (u, v) in edges) g.AddEdge(u, v);

        Tree tree = g.ToTree(0);
        SvLca lca = tree.ToFastLca();
        CentroidTree ct = g.ToCentroidTree();

        int Dist(int u, int v) => tree.Depth(u) + tree.Depth(v) - (tree.Depth(lca.Lca(u, v)) << 1);

        // Compute tight max distance inside each centroid component and child-branch to parent centroid.
        int[] maxSelf = new int[n];
        int[] maxToPar = new int[n];
        for (int u = 0; u < n; ++u) {
            int prev = -1;
            for (int c = u; c >= 0; prev = c, c = ct.Parent(c)) {
                int d = Dist(u, c);
                if (d > maxSelf[c]) maxSelf[c] = d;
                if (prev >= 0 && d > maxToPar[prev]) maxToPar[prev] = d;
            }
        }

        Fenwick<long>[] selfBit = new Fenwick<long>[n];
        Fenwick<long>?[] subBit = new Fenwick<long>?[n];
        for (int c = 0; c < n; ++c) {
            selfBit[c] = new(maxSelf[c] + 1);
            if (ct.Parent(c) >= 0) subBit[c] = new(maxToPar[c] + 1);
        }

        void Add(int u, long delta) {
            int prev = -1;
            for (int c = u; c >= 0; prev = c, c = ct.Parent(c)) {
                int d = Dist(u, c);
                selfBit[c].Update(d + 1, delta);
                if (prev >= 0) subBit[prev]!.Update(d + 1, delta);
            }
        }

        static long RangeSum(Fenwick<long> bit, int l, int r) {
            if (l >= r || r <= 0) return 0;
            return bit.Query(r) - bit.Query(l);
        }

        for (int u = 0; u < n; ++u) {
            if (initA[u] != 0) Add(u, initA[u]);
        }

        List<long> res = [];
        foreach (var (type, p, a, b) in queries) {
            if (type == 0) {
                Add(p, a);
            } else {
                int l = (int)a, r = b;
                long sum = 0;
                int prev = -1;
                for (int c = p; c >= 0; prev = c, c = ct.Parent(c)) {
                    int d = Dist(p, c);
                    sum += RangeSum(selfBit[c], l - d, r - d);
                    if (prev >= 0) sum -= RangeSum(subBit[prev]!, l - d, r - d);
                }
                res.Add(sum);
            }
        }
        return res;
    }

    // -------------------------------------------------------------------------
    // 8. Vertex Get Range Contour Add on Tree
    //    (https://judge.yosupo.jp/problem/vertex_get_range_contour_add_on_tree)
    //    Dynamic CentroidTree + Tree + SvLca + difference Fenwick<long>
    // -------------------------------------------------------------------------
    private static List<long> SolveVertexGetRangeContourAdd(
        long[] initA, (int U, int V)[] edges, (int Type, int P, int L, int R, long X)[] queries) {
        int n = initA.Length;
        Graph<Undirected, NoWeight> g = new(n, Math.Max(0, n - 1));
        foreach (var (u, v) in edges) g.AddEdge(u, v);

        Tree tree = g.ToTree(0);
        SvLca lca = tree.ToFastLca();
        CentroidTree ct = g.ToCentroidTree();

        int Dist(int u, int v) => tree.Depth(u) + tree.Depth(v) - (tree.Depth(lca.Lca(u, v)) << 1);

        int[] maxSelf = new int[n];
        int[] maxToPar = new int[n];
        for (int u = 0; u < n; ++u) {
            int prev = -1;
            for (int c = u; c >= 0; prev = c, c = ct.Parent(c)) {
                int d = Dist(u, c);
                if (d > maxSelf[c]) maxSelf[c] = d;
                if (prev >= 0 && d > maxToPar[prev]) maxToPar[prev] = d;
            }
        }

        Fenwick<long>[] selfDiff = new Fenwick<long>[n];
        Fenwick<long>?[] subDiff = new Fenwick<long>?[n];
        for (int c = 0; c < n; ++c) {
            selfDiff[c] = new(maxSelf[c] + 2);
            if (ct.Parent(c) >= 0) subDiff[c] = new(maxToPar[c] + 2);
        }

        static void RangeAdd(Fenwick<long> bit, int l, int r, long x) {
            int lo = Math.Max(0, l);
            int hi = Math.Min(bit.Count - 1, r);
            if (lo >= hi) return;
            bit.Update(lo + 1, x);
            bit.Update(hi + 1, -x);
        }

        long[] baseA = (long[])initA.Clone();
        List<long> res = [];
        foreach (var (type, p, l, r, x) in queries) {
            if (type == 0) {
                int prev = -1;
                for (int c = p; c >= 0; prev = c, c = ct.Parent(c)) {
                    int d = Dist(p, c);
                    RangeAdd(selfDiff[c], l - d, r - d, x);
                    if (prev >= 0) RangeAdd(subDiff[prev]!, l - d, r - d, x);
                }
            } else {
                long ans = baseA[p];
                int prev = -1;
                for (int c = p; c >= 0; prev = c, c = ct.Parent(c)) {
                    int d = Dist(p, c);
                    ans += selfDiff[c].Query(d + 1);
                    if (prev >= 0) ans -= subDiff[prev]!.Query(d + 1);
                }
                res.Add(ans);
            }
        }
        return res;
    }

    [Fact]
    public void Yosupo_DynamicContourQueries_OfficialExamplesAndDifferential() {
        long[] initA = [1, 10, 100, 1000, 10000, 100000, 1000000, 10000000, 100000000];
        (int, int)[] edges = [(0, 1), (1, 2), (1, 3), (3, 4), (3, 5), (0, 6), (6, 7), (6, 8)];

        // Problem 7: vertex_add_range_contour_sum_on_tree example_00.in & example_01.in
        (int Type, int P, long A, int B)[] qSum0 = [
            (1, 0, 2, 3),
            (1, 1, 1, 3),
            (1, 6, 2, 4),
            (1, 2, 0, 1),
            (1, 8, 6, 9),
            (0, 0, 999999999, 0),
            (1, 0, 2, 3),
            (1, 4, 0, 3),
            (0, 6, -999999, 0),
            (0, 4, 990000, 0),
            (1, 3, 1, 3),
            (1, 7, 0, 5),
        ];
        Assert.Equal(
            NaiveContourSum(initA, edges, qSum0),
            SolveVertexAddRangeContourSum(initA, edges, qSum0));
        Assert.Equal(
            [2L],
            SolveVertexAddRangeContourSum([1L], [], [(0, 0, 1, 0), (1, 0, 0, 1)]));

        // Problem 8: vertex_get_range_contour_add_on_tree example_00.in & example_01.in
        (int Type, int P, int L, int R, long X)[] qAdd0 = [
            (0, 0, 1, 3, 1),
            (1, 0, 0, 0, 0),
            (1, 1, 0, 0, 0),
            (1, 7, 0, 0, 0),
            (1, 4, 0, 0, 0),
            (0, 3, 0, 9, 10),
            (1, 2, 0, 0, 0),
            (1, 3, 0, 0, 0),
            (0, 6, 1, 2, 100),
            (1, 6, 0, 0, 0),
            (1, 7, 0, 0, 0),
            (1, 0, 0, 0, 0),
            (1, 1, 0, 0, 0),
            (0, 2, 5, 9, 100),
            (1, 5, 0, 0, 0),
            (1, 8, 0, 0, 0),
        ];
        Assert.Equal(
            NaiveContourAdd(initA, edges, qAdd0),
            SolveVertexGetRangeContourAdd(initA, edges, qAdd0));
        Assert.Equal(
            [1L, 11L],
            SolveVertexGetRangeContourAdd([1L], [], [(1, 0, 0, 0, 0), (0, 0, 0, 1, 10), (1, 0, 0, 0, 0)]));

        // Random differential test across 30 random trees x 200 queries
        Random rng = new(816831);
        for (int tc = 0; tc < 30; ++tc) {
            int n = rng.Next(1, 60);
            long[] a = new long[n];
            for (int i = 0; i < n; ++i) a[i] = rng.Next(-1000, 1001);
            (int, int)[] es = new (int, int)[n - 1];
            for (int i = 1; i < n; ++i) es[i - 1] = (rng.Next(i), i);

            (int, int, long, int)[] qs1 = new (int, int, long, int)[150];
            (int, int, int, int, long)[] qs2 = new (int, int, int, int, long)[150];
            for (int q = 0; q < 150; ++q) {
                int p = rng.Next(n);
                int l = rng.Next(0, n);
                int r = rng.Next(l + 1, n + 1);
                if (rng.Next(2) == 0) {
                    qs1[q] = (0, p, rng.Next(-1000, 1001), 0);
                    qs2[q] = (0, p, l, r, rng.Next(-1000, 1001));
                } else {
                    qs1[q] = (1, p, l, r);
                    qs2[q] = (1, p, 0, 0, 0);
                }
            }
            Assert.Equal(NaiveContourSum(a, es, qs1), SolveVertexAddRangeContourSum(a, es, qs1));
            Assert.Equal(NaiveContourAdd(a, es, qs2), SolveVertexGetRangeContourAdd(a, es, qs2));
        }
    }

    private static List<long> NaiveContourSum(
        long[] initA, (int U, int V)[] edges, (int Type, int P, long A, int B)[] queries) {
        int n = initA.Length;
        Graph<Undirected, NoWeight> g = new(n, Math.Max(0, n - 1));
        foreach (var (u, v) in edges) g.AddEdge(u, v);
        Tree t = g.ToTree(0);

        long[] cur = (long[])initA.Clone();
        List<long> res = [];
        foreach (var (type, p, a, b) in queries) {
            if (type == 0) {
                cur[p] += a;
            } else {
                long sum = 0;
                for (int u = 0; u < n; ++u) {
                    int d = t.Dist(p, u);
                    if (a <= d && d < b) sum += cur[u];
                }
                res.Add(sum);
            }
        }
        return res;
    }

    private static List<long> NaiveContourAdd(
        long[] initA, (int U, int V)[] edges, (int Type, int P, int L, int R, long X)[] queries) {
        int n = initA.Length;
        Graph<Undirected, NoWeight> g = new(n, Math.Max(0, n - 1));
        foreach (var (u, v) in edges) g.AddEdge(u, v);
        Tree t = g.ToTree(0);

        long[] cur = (long[])initA.Clone();
        List<long> res = [];
        foreach (var (type, p, l, r, x) in queries) {
            if (type == 0) {
                for (int u = 0; u < n; ++u) {
                    int d = t.Dist(p, u);
                    if (l <= d && d < r) cur[u] += x;
                }
            } else {
                res.Add(cur[p]);
            }
        }
        return res;
    }
}
