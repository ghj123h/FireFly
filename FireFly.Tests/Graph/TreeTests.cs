using System;
using System.Collections.Generic;
using AtCoder;
using FireFly.DS.Operators;
using FireFly.Graph;
using Xunit;
using Z = AtCoder.StaticModInt<AtCoder.Mod998244353>;

namespace FireFly.Tests.Graph;

public class TreeTests {
    private readonly record struct Affine(Z A, Z B) {
        public Z Eval(Z x) => A * x + B;
    }

    private struct AffineOp : ISegtreeOperator<Affine> {
        public Affine Identity => new(1, 0);

        // Apply left first, then right: right(left(x)) = (r.A * l.A) * x + (r.A * l.B + r.B)
        public Affine Operate(Affine l, Affine r) => new(r.A * l.A, r.A * l.B + r.B);
    }

    private static List<int>? NaivePath(int[] par, int u, int v) {
        List<int> upU = [];
        for (int x = u; x >= 0; x = par[x]) upU.Add(x);
        List<int> upV = [];
        for (int x = v; x >= 0; x = par[x]) upV.Add(x);
        if (upU[^1] != upV[^1]) return null;

        int iu = upU.Count - 1, iv = upV.Count - 1;
        while (iu > 0 && iv > 0 && upU[iu - 1] == upV[iv - 1]) {
            --iu;
            --iv;
        }

        List<int> path = new(iu + iv + 1);
        for (int i = 0; i <= iu; ++i) path.Add(upU[i]);
        for (int i = iv - 1; i >= 0; --i) path.Add(upV[i]);
        return path;
    }

    private static int NaiveLca(int[] par, int u, int v) {
        List<int> upU = [];
        for (int x = u; x >= 0; x = par[x]) upU.Add(x);
        List<int> upV = [];
        for (int x = v; x >= 0; x = par[x]) upV.Add(x);
        if (upU[^1] != upV[^1]) return -1;

        int iu = upU.Count - 1, iv = upV.Count - 1;
        while (iu > 0 && iv > 0 && upU[iu - 1] == upV[iv - 1]) {
            --iu;
            --iv;
        }
        return upU[iu];
    }

    private static void VerifyTreeAll(Tree tree, SvLca fastFromTree, SvLca fastStandalone, int[] expectedPar) {
        int n = expectedPar.Length;
        Assert.Equal(n, tree.Count);
        Assert.Equal(n, fastFromTree.Count);
        Assert.Equal(n, fastStandalone.Count);

        ReadOnlySpan<int> ord = tree.Order;
        Assert.Equal(n, ord.Length);
        bool[] seen = new bool[n];
        for (int i = 0; i < n; ++i) {
            int u = ord[i];
            Assert.False(seen[u]);
            seen[u] = true;
            Assert.Equal(i, tree.Tin(u));
            Assert.Equal(expectedPar[u], tree.Parent(u));
            int p = expectedPar[u];
            if (p >= 0) Assert.True(tree.Tin(p) < i);
        }

        for (int u = 0; u < n; ++u) {
            var (l, r) = tree.Subtree(u);
            Assert.Equal(tree.Tin(u), l);
            Assert.Equal(tree.Tout(u), r);
            Assert.Equal(tree.Size(u), r - l);

            int d = 0;
            for (int x = u; expectedPar[x] >= 0; x = expectedPar[x]) ++d;
            Assert.Equal(d, tree.Depth(u));

            int maxChildSz = 0;
            for (int v = 0; v < n; ++v) {
                if (expectedPar[v] == u) {
                    Assert.Equal(v, tree.EdgeVertex(u, v));
                    Assert.Equal(v, tree.EdgeVertex(v, u));
                    if (tree.Size(v) > maxChildSz) maxChildSz = tree.Size(v);
                }
            }
            int hc = tree.HeavyChild(u);
            if (maxChildSz == 0) {
                Assert.Equal(-1, hc);
            } else {
                Assert.Equal(u, expectedPar[hc]);
                Assert.Equal(maxChildSz, tree.Size(hc));
                Assert.Equal(tree.Head(u), tree.Head(hc));
            }
        }

        // Verify GetDfs() full Euler enter/exit stream and GetDfs(root) subtree stream.
        VerifyDfsEnumeration(tree, expectedPar);

        for (int u = 0; u < n; ++u) {
            for (int k = 0; k <= n + 1; ++k) {
                int cur = u;
                for (int s = 0; s < k && cur >= 0; ++s) cur = expectedPar[cur];
                Assert.Equal(cur, tree.Jump(u, k));
            }

            for (int v = 0; v < n; ++v) {
                int lca = NaiveLca(expectedPar, u, v);
                Assert.Equal(lca, tree.Lca(u, v));
                Assert.Equal(lca == u, tree.IsAncestor(u, v));

                List<int>? path = NaivePath(expectedPar, u, v);
                if (path is null) {
                    Assert.Equal(-1, tree.Dist(u, v));
                    Assert.Equal(-1, tree.Jump(u, v, 0));
                    continue;
                }

                Assert.Equal(lca, fastFromTree.Lca(u, v));
                Assert.Equal(lca, fastStandalone.Lca(u, v));
                Assert.Equal(path.Count - 1, tree.Dist(u, v));

                for (int k = 0; k <= path.Count + 1; ++k) {
                    int exp = k < path.Count ? path[k] : -1;
                    Assert.Equal(exp, tree.Jump(u, v, k));
                }

                // Verify unordered vertex path decomposition.
                List<int> coveredVerts = [];
                int segCnt = 0;
                foreach (var (l, r) in tree.GetPath(u, v, false)) {
                    Assert.True(l < r);
                    ++segCnt;
                    for (int idx = l; idx < r; ++idx) coveredVerts.Add(ord[idx]);
                }
                Assert.True(segCnt <= 2 * (int)Math.Log2(Math.Max(1, n)) + 3);
                List<int> sortedExpected = [.. path];
                sortedExpected.Sort();
                coveredVerts.Sort();
                Assert.Equal(sortedExpected, coveredVerts);

                // Verify unordered edge path decomposition (excludes LCA).
                List<int> coveredEdgeVerts = [];
                foreach (var (l, r) in tree.GetPath(u, v, true)) {
                    Assert.True(l < r);
                    for (int idx = l; idx < r; ++idx) coveredEdgeVerts.Add(ord[idx]);
                }
                List<int> expectedEdgeVerts = [.. path];
                expectedEdgeVerts.Remove(lca);
                expectedEdgeVerts.Sort();
                coveredEdgeVerts.Sort();
                Assert.Equal(expectedEdgeVerts, coveredEdgeVerts);

                // Verify directed vertex path decomposition in exact u -> v order.
                List<int> dirVerts = [];
                foreach (var (l, r, rev) in tree.GetDirectedPath(u, v, false)) {
                    Assert.True(l < r);
                    if (rev) {
                        for (int idx = r - 1; idx >= l; --idx) dirVerts.Add(ord[idx]);
                    } else {
                        for (int idx = l; idx < r; ++idx) dirVerts.Add(ord[idx]);
                    }
                }
                Assert.Equal(path, dirVerts);

                // Verify directed edge path decomposition in exact u -> v edge order.
                List<int> dirEdges = [];
                foreach (var (l, r, rev) in tree.GetDirectedPath(u, v, true)) {
                    Assert.True(l < r);
                    if (rev) {
                        for (int idx = r - 1; idx >= l; --idx) dirEdges.Add(ord[idx]);
                    } else {
                        for (int idx = l; idx < r; ++idx) dirEdges.Add(ord[idx]);
                    }
                }
                List<int> expectedOrderedEdgeVerts = new(path.Count - 1);
                for (int i = 0; i < path.Count - 1; ++i) {
                    expectedOrderedEdgeVerts.Add(tree.EdgeVertex(path[i], path[i + 1]));
                }
                Assert.Equal(expectedOrderedEdgeVerts, dirEdges);
            }
        }
    }

    private static void VerifyDfsEnumeration(Tree tree, int[] expectedPar) {
        int n = expectedPar.Length;
        List<int> activeStack = [];
        int[] enterTime = new int[n];
        int[] exitTime = new int[n];
        Array.Fill(enterTime, -1);
        Array.Fill(exitTime, -1);
        int step = 0, enterIdx = 0;
        ReadOnlySpan<int> ord = tree.Order;

        foreach (var (u, p, entering) in tree.GetDfs()) {
            Assert.Equal(expectedPar[u], p);
            if (entering) {
                Assert.Equal(ord[enterIdx++], u);
                Assert.Equal(-1, enterTime[u]);
                if (p < 0) Assert.Empty(activeStack);
                else Assert.Equal(p, activeStack[^1]);
                activeStack.Add(u);
                enterTime[u] = step++;
            } else {
                Assert.NotEmpty(activeStack);
                Assert.Equal(u, activeStack[^1]);
                activeStack.RemoveAt(activeStack.Count - 1);
                Assert.Equal(-1, exitTime[u]);
                exitTime[u] = step++;
            }
        }
        Assert.Equal(2 * n, step);
        Assert.Empty(activeStack);

        for (int subRoot = 0; subRoot < n; ++subRoot) {
            int subSteps = 0;
            int subIdx = tree.Tin(subRoot);
            foreach (var (u, p, entering) in tree.GetDfs(subRoot)) {
                Assert.Equal(expectedPar[u], p);
                Assert.True(tree.IsAncestor(subRoot, u));
                if (entering) {
                    Assert.Equal(ord[subIdx++], u);
                    if (u == subRoot) Assert.Empty(activeStack);
                    else Assert.Equal(p, activeStack[^1]);
                    activeStack.Add(u);
                } else {
                    Assert.Equal(u, activeStack[^1]);
                    activeStack.RemoveAt(activeStack.Count - 1);
                }
                ++subSteps;
            }
            Assert.Empty(activeStack);
            Assert.Equal(2 * tree.Size(subRoot), subSteps);
        }
    }

    [Fact]
    public void EmptyAndSingleVertex() {
        Tree emptyFromPar = new(ReadOnlySpan<int>.Empty);
        int emptyDfsSteps = 0;
        foreach (var _ in emptyFromPar.GetDfs()) ++emptyDfsSteps;
        Assert.Equal(0, emptyDfsSteps);
        Graph<Undirected, NoWeight> emptyG = new(0, 0);
        Tree emptyFromG = emptyG.ToTree();
        SvLca emptyLca1 = emptyFromPar.ToFastLca();
        SvLca emptyLca2 = emptyG.ToFastLca();

        Assert.Equal(0, emptyFromPar.Count);
        Assert.Equal(0, emptyFromG.Count);
        Assert.Equal(0, emptyLca1.Count);
        Assert.Equal(0, emptyLca2.Count);
        Assert.True(emptyFromPar.Order.IsEmpty);
        Assert.Empty(emptyFromG.ComputeDepths(new Graph<Undirected, long>(0, 0)));
        Assert.Empty(emptyFromG.MapEdgeWeights(new Graph<Undirected, long>(0, 0)));

        Graph<Undirected, NoWeight> g1 = new(1, 0);
        VerifyTreeAll(new Tree([-1]), new Tree([-1]).ToFastLca(), g1.ToFastLca(0), [-1]);
        VerifyTreeAll(g1.ToTree(0), g1.ToTree(0).ToFastLca(), g1.ToFastLca(0), [-1]);
    }

    [Fact]
    public void MultiComponentForestAndNonTopologicalParents() {
        // Component A rooted at 4: 4 -> 1 -> 0, 4 -> 3
        // Component B rooted at 2: 2 -> 5
        int[] par = [1, 4, -1, 4, -1, 2];
        int[] copy = (int[])par.Clone();
        Tree treeFromPar = new(copy);
        Array.Fill(copy, 0); // Verify input defensive copy.

        Graph<Undirected, NoWeight> g = new(6, 4);
        for (int i = 0; i < 6; ++i) {
            if (par[i] >= 0) g.AddEdge(i, par[i]);
        }

        // For ToForest, each component roots at its smallest vertex (0 and 2).
        Tree forest = g.ToForest();
        int[] forestPar = [-1, 0, -1, 4, 1, 2];
        VerifyTreeAll(treeFromPar, treeFromPar.ToFastLca(), treeFromPar.ToFastLca(), par);
        VerifyTreeAll(forest, forest.ToFastLca(), g.ToFastLcaForest(), forestPar);
    }

    [Fact]
    public void WeightedTreeAndTreeDifferenceOperations() {
        const int n = 12;
        int[] par = [-1, 0, 0, 1, 1, 2, 3, 3, 5, 5, 8, 9];
        long[] weights = [0, 7, 3, 11, -5, 4, 2, 9, 6, 8, 13, -2];
        Graph<Undirected, long> ug = new(n, n - 1);
        Graph<Directed, long> dg = new(n, n - 1);
        for (int i = 1; i < n; ++i) {
            ug.AddEdge(par[i], i, weights[i]);
            dg.AddEdge(par[i], i, weights[i]);
        }

        Tree tU = ug.ToTree(0);
        Tree tD = dg.ToTree(0);
        SvLca sv = tU.ToFastLca();

        long[] dU = tU.ComputeDepths(ug);
        long[] dD = tD.ComputeDepths(dg);
        long[] eU = tU.MapEdgeWeights(ug);
        long[] eD = tD.MapEdgeWeights(dg);
        Assert.Equal(weights, eU);
        Assert.Equal(weights, eD);
        Assert.Equal(dU, dD);
        for (int i = 0; i < n; ++i) {
            long expected = 0;
            for (int x = i; x > 0; x = par[x]) expected += weights[x];
            Assert.Equal(expected, dU[i]);
        }

        // PropagateDown over mapped edge weights reproduces ComputeDepths.
        long[] downCheck = (long[])eU.Clone();
        tU.PropagateDown(downCheck);
        Assert.Equal(dU, downCheck);

        // Non-commutative PropagateDown<Affine, AffineOp> from root to each vertex.
        Random rng = new(20261225);
        Affine[] nodeFn = new Affine[n];
        for (int i = 0; i < n; ++i) nodeFn[i] = new((Z)rng.Next(1, 100), (Z)rng.Next(0, 100));
        Affine[] prefFn = (Affine[])nodeFn.Clone();
        tU.PropagateDown<Affine, AffineOp>(prefFn);
        for (int u = 0; u < n; ++u) {
            List<int> rootPath = NaivePath(par, 0, u)!;
            Z x = 37;
            Z expected = x;
            foreach (int v in rootPath) expected = nodeFn[v].Eval(expected);
            Assert.Equal(expected, prefFn[u].Eval(x));
        }

        // Monoid PropagateUp<int, XorOp<int>> computes subtree XORs.
        int[] xorVals = new int[n];
        for (int i = 0; i < n; ++i) xorVals[i] = rng.Next(1, 1 << 20);
        int[] subXor = (int[])xorVals.Clone();
        tU.PropagateUp<int, XorOp<int>>(subXor);
        for (int u = 0; u < n; ++u) {
            int exp = 0;
            for (int v = 0; v < n; ++v) {
                if (tU.IsAncestor(u, v)) exp ^= xorVals[v];
            }
            Assert.Equal(exp, subXor[u]);
        }

        // Vertex & Edge path differences (with both HLD LCA and precomputed SvLca, and ModInt).
        Z[] vDiff1 = new Z[n], vDiff2 = new Z[n], vNaive = new Z[n];
        long[] eDiff1 = new long[n], eDiff2 = new long[n], eNaive = new long[n];
        for (int q = 0; q < 100; ++q) {
            int u = rng.Next(n), v = rng.Next(n);
            Z dz = (Z)rng.Next(1, 998244353);
            long de = rng.Next(-1000, 1000);
            int lca = sv.Lca(u, v);

            tU.AddVertexPath(vDiff1, u, v, dz);
            tU.AddVertexPath(vDiff2, u, v, lca, dz);
            tU.AddEdgePath(eDiff1, u, v, de);
            tU.AddEdgePath(eDiff2, u, v, lca, de);

            List<int> path = NaivePath(par, u, v)!;
            foreach (int x in path) vNaive[x] += dz;
            for (int i = 0; i < path.Count - 1; ++i) {
                eNaive[tU.EdgeVertex(path[i], path[i + 1])] += de;
            }
        }
        tU.PropagateUp(vDiff1);
        tU.PropagateUp(vDiff2);
        tU.PropagateUp(eDiff1);
        tU.PropagateUp(eDiff2);
        Assert.Equal(vNaive, vDiff1);
        Assert.Equal(vNaive, vDiff2);
        Assert.Equal(eNaive, eDiff1);
        Assert.Equal(eNaive, eDiff2);
    }

    [Fact]
    public void DeepChainAndLargeStarIterativeNoStackOverflow() {
        const int n = 200_000;
        Graph<Undirected, NoWeight> chain = new(n, n - 1);
        for (int i = 1; i < n; ++i) chain.AddEdge(i - 1, i);

        Tree tc = chain.ToTree(0);
        SvLca lcaFromTree = tc.ToFastLca();
        SvLca lcaStandalone = chain.ToFastLca(0);
        Assert.Equal(n - 1, tc.Depth(n - 1));
        Assert.Equal(42_000, tc.Lca(42_000, 199_999));
        Assert.Equal(42_000, lcaFromTree.Lca(42_000, 199_999));
        Assert.Equal(42_000, lcaStandalone.Lca(42_000, 199_999));
        Assert.Equal(100_000, tc.Jump(199_999, 0, 99_999));

        int chainDfsSteps = 0, activeDepth = 0, maxActiveDepth = 0;
        foreach (var (_, _, entering) in tc.GetDfs()) {
            ++chainDfsSteps;
            if (entering) {
                if (++activeDepth > maxActiveDepth) maxActiveDepth = activeDepth;
            } else {
                --activeDepth;
            }
        }
        Assert.Equal(2 * n, chainDfsSteps);
        Assert.Equal(0, activeDepth);
        Assert.Equal(n, maxActiveDepth);

        const int m = 100_000;
        Graph<Undirected, NoWeight> star = new(m, m - 1);
        for (int i = 1; i < m; ++i) star.AddEdge(0, i);
        Tree ts = star.ToTree(0);
        SvLca ls = star.ToFastLca(0);
        Assert.Equal(0, ts.Lca(1, m - 1));
        Assert.Equal(0, ls.Lca(1, m - 1));
        Assert.Equal(2, ts.Dist(1, m - 1));
        Assert.Equal(m - 1, ts.Jump(1, m - 1, 2));
    }

    [Fact]
    public void RandomDifferentialTests() {
        Random rng = new(20261224);
        for (int tc = 0; tc < 120; ++tc) {
            int n = rng.Next(1, 28);
            int mode = tc % 5;
            Graph<Undirected, NoWeight> g = new(n, n);
            int[] par = new int[n];
            Array.Fill(par, -1);

            if (mode == 4) {
                // Multi-root forest with shuffled labels
                int[] perm = new int[n];
                for (int i = 0; i < n; ++i) perm[i] = i;
                for (int i = n - 1; i > 0; --i) {
                    int j = rng.Next(i + 1);
                    (perm[i], perm[j]) = (perm[j], perm[i]);
                }
                for (int i = 1; i < n; ++i) {
                    if (rng.Next(4) == 0) continue;
                    int p = perm[rng.Next(i)];
                    par[perm[i]] = p;
                    g.AddEdge(perm[i], p);
                }
                Tree tPar = new(par);
                VerifyTreeAll(tPar, tPar.ToFastLca(), tPar.ToFastLca(), par);

                Tree tFor = g.ToForest();
                int[] fPar = new int[n];
                for (int i = 0; i < n; ++i) fPar[i] = tFor.Parent(i);
                VerifyTreeAll(tFor, tFor.ToFastLca(), g.ToFastLcaForest(), fPar);
            } else {
                int root = rng.Next(n);
                int[] perm = new int[n];
                for (int i = 0; i < n; ++i) perm[i] = i;
                (perm[0], perm[root]) = (perm[root], perm[0]);
                for (int i = n - 1; i > 1; --i) {
                    int j = rng.Next(1, i + 1);
                    (perm[i], perm[j]) = (perm[j], perm[i]);
                }
                for (int i = 1; i < n; ++i) {
                    int p = mode switch {
                        0 => perm[rng.Next(i)],
                        1 => perm[i - 1],
                        2 => perm[0],
                        _ => perm[(i - 1) / 2],
                    };
                    par[perm[i]] = p;
                    g.AddEdge(perm[i], p);
                }

                Tree tGraph = g.ToTree(root);
                Tree tPar = new(par);
                VerifyTreeAll(tGraph, tGraph.ToFastLca(), g.ToFastLca(root), par);
                VerifyTreeAll(tPar, tPar.ToFastLca(), g.ToFastLca(root), par);
            }
        }
    }
}
