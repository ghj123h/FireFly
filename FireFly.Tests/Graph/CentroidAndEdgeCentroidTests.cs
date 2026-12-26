using System;
using System.Collections.Generic;
using System.Numerics;
using FireFly.Graph;
using Xunit;

namespace FireFly.Tests.Graph;

public class CentroidAndEdgeCentroidTests {
    private static long[] NaiveDistancesFrom(Graph<Undirected, long> g, int src) {
        int n = g.VertexCount;
        long[] dist = new long[n];
        Array.Fill(dist, long.MinValue);
        Queue<int> q = new();
        dist[src] = 0;
        q.Enqueue(src);
        while (q.Count > 0) {
            int u = q.Dequeue();
            foreach (var (v, w) in g.GetEdges(u)) {
                if (dist[v] != long.MinValue) continue;
                dist[v] = dist[u] + w;
                q.Enqueue(v);
            }
        }
        return dist;
    }

    private static int[] NaiveUnweightedDistancesFrom(Graph<Undirected, NoWeight> g, int src) {
        int n = g.VertexCount;
        int[] dist = new int[n];
        Array.Fill(dist, -1);
        Queue<int> q = new();
        dist[src] = 0;
        q.Enqueue(src);
        while (q.Count > 0) {
            int u = q.Dequeue();
            foreach (int v in g.GetNeighbors(u)) {
                if (dist[v] >= 0) continue;
                dist[v] = dist[u] + 1;
                q.Enqueue(v);
            }
        }
        return dist;
    }

    private static void VerifyCentroidTree<TWeight>(Graph<Undirected, TWeight> g) {
        int n = g.VertexCount;
        CentroidTree ct = g.ToCentroidTree();
        Assert.Equal(n, ct.Count);
        Assert.Equal(n, ct.Order.Length);

        if (n == 0) {
            Assert.Equal(-1, ct.Root);
            return;
        }
        Assert.Equal(ct.Order[0], ct.Root);

        bool[] seen = new bool[n];
        int maxAllowedLvl = BitOperations.Log2((uint)n);
        foreach (int c in ct.Order) {
            Assert.False(seen[c]);
            seen[c] = true;
            int lvl = ct.Level(c);
            Assert.InRange(lvl, 0, maxAllowedLvl);
            int p = ct.Parent(c);
            if (p < 0) {
                Assert.Equal(0, lvl);
            } else {
                Assert.True(seen[p]);
                Assert.Equal(lvl - 1, ct.Level(p));
            }

            // Verify exact centroid balance: traversing each branch with Level > lvl
            // yields subcomponents each of size <= ComponentSize(c) / 2, summing to ComponentSize(c) - 1.
            int compSz = ct.ComponentSize(c);
            int totalSub = 1;
            foreach (int nb in g.GetNeighbors(c)) {
                if (ct.Level(nb) <= lvl) continue;
                int branchSz = 0;
                Queue<int> q = new();
                HashSet<int> vis = [c, nb];
                q.Enqueue(nb);
                while (q.Count > 0) {
                    int x = q.Dequeue();
                    ++branchSz;
                    foreach (int y in g.GetNeighbors(x)) {
                        if (ct.Level(y) <= lvl || !vis.Add(y)) continue;
                        q.Enqueue(y);
                    }
                }
                Assert.True(branchSz <= compSz / 2, $"Branch size {branchSz} exceeded {compSz} / 2 at centroid {c}.");
                totalSub += branchSz;
            }
            Assert.Equal(compSz, totalSub);
        }

        // Verify separator property: on every original edge (u, v), one endpoint is an ancestor of the other in CentroidTree.
        for (int u = 0; u < n; ++u) {
            foreach (int v in g.GetNeighbors(u)) {
                int a = ct.Level(u) < ct.Level(v) ? u : v;
                int b = a == u ? v : u;
                int cur = b;
                while (cur >= 0 && cur != a) cur = ct.Parent(cur);
                Assert.Equal(a, cur);
            }
        }
    }

    private static void VerifyBinarizeAndEdgeCentroid(Graph<Undirected, long> g) {
        int n = g.VertexCount;
        Graph<Undirected, long> bin = g.Binarize(0L, 0);
        int m = bin.VertexCount;
        if (n <= 2) Assert.Equal(n, m);
        else Assert.InRange(m, n, 2 * n - 2);

        for (int u = 0; u < m; ++u) {
            int deg = 0;
            foreach (var _ in bin.GetNeighbors(u)) ++deg;
            Assert.True(deg <= 3, $"Vertex {u} in binarized graph had degree {deg} > 3.");
        }

        // Verify all pairwise distances among original vertices [0, n) are preserved.
        long[][] origDist = new long[n][];
        for (int u = 0; u < n; ++u) {
            origDist[u] = NaiveDistancesFrom(g, u);
            long[] binDist = NaiveDistancesFrom(bin, u);
            for (int v = 0; v < n; ++v) {
                Assert.Equal(origDist[u][v], binDist[v]);
            }
        }

        // Build EdgeCentroidTree on binarized graph and verify binary tree + offline D&C distances!
        EdgeCentroidTree ect = bin.ToEdgeCentroidTree();
        Assert.Equal(m, ect.VertexCount);
        int expectedSplits = bin.EdgeCount >> 1;
        Assert.Equal(expectedSplits, ect.SplitCount);
        Assert.Equal(m + expectedSplits, ect.NodeCount);
        Assert.Equal(expectedSplits, ect.Order.Length);

        for (int u = 0; u < m; ++u) Assert.True(ect.IsLeaf(u));

        // Reconstruct all unordered real-pair path sums via offline Edge D&C and compare to naive!
        Dictionary<long, int> edgeDcFreq = [];
        foreach (int id in ect.Order) {
            Assert.False(ect.IsLeaf(id));
            int lvl = ect.Level(id);
            Assert.True(lvl <= 3 * BitOperations.Log2((uint)Math.Max(1, m)) + 3);

            int lc = ect.Left(id), rc = ect.Right(id);
            Assert.Equal(id, ect.Parent(lc));
            Assert.Equal(id, ect.Parent(rc));

            var (su, sv) = ect.SplitEdge(id);
            long wSplit = ect.SplitWeight(bin, id);

            List<long> leftDists = [];
            int leftAllCnt = CollectHalf(ect, bin, su, lvl, n, leftDists);
            List<long> rightDists = [];
            int rightAllCnt = CollectHalf(ect, bin, sv, lvl, n, rightDists);

            Assert.Equal(ect.ComponentSize(id), leftAllCnt + rightAllCnt);
            foreach (long dl in leftDists) {
                foreach (long dr in rightDists) {
                    long total = dl + wSplit + dr;
                    edgeDcFreq[total] = edgeDcFreq.GetValueOrDefault(total) + 1;
                }
            }
        }

        Dictionary<long, int> naiveFreq = [];
        for (int u = 0; u < n; ++u) {
            for (int v = u + 1; v < n; ++v) {
                if (origDist[u][v] == long.MinValue) continue;
                long d = origDist[u][v];
                naiveFreq[d] = naiveFreq.GetValueOrDefault(d) + 1;
            }
        }
        Assert.Equal(naiveFreq.Count, edgeDcFreq.Count);
        foreach (var (d, cnt) in naiveFreq) {
            Assert.Equal(cnt, edgeDcFreq[d]);
        }
    }

    private static int CollectHalf(
        EdgeCentroidTree ect, Graph<Undirected, long> bin,
        int start, int lvl, int realN, List<long> realDists) {
        Queue<(int U, int Par, long Dist)> q = new();
        q.Enqueue((start, -1, 0L));
        int totalVerts = 0;
        while (q.Count > 0) {
            var (u, p, d) = q.Dequeue();
            ++totalVerts;
            if (u < realN) realDists.Add(d);
            foreach (var (v, w) in ect.GetActiveEdges(bin, u, lvl)) {
                if (v == p) continue;
                q.Enqueue((v, u, d + w));
            }
        }
        return totalVerts;
    }

    [Fact]
    public void EmptyAndSingleVertexDecompositions() {
        Graph<Undirected, NoWeight> g0 = new(0, 0);
        VerifyCentroidTree(g0);
        EdgeCentroidTree ect0 = g0.Binarize().ToEdgeCentroidTree();
        Assert.Equal(0, ect0.VertexCount);
        Assert.Equal(0, ect0.SplitCount);
        Assert.Equal(-1, ect0.Root);

        Graph<Undirected, NoWeight> g1 = new(1, 0);
        VerifyCentroidTree(g1);
        EdgeCentroidTree ect1 = g1.Binarize().ToEdgeCentroidTree();
        Assert.Equal(1, ect1.VertexCount);
        Assert.Equal(0, ect1.SplitCount);
        Assert.Equal(0, ect1.Root);
        Assert.Equal(-1, ect1.Parent(0));
    }

    [Fact]
    public void UnweightedBinarizePreservesExactDistancesOnStarAndForest() {
        const int n = 25;
        Graph<Undirected, NoWeight> g = new(n, n);
        // Star component on 0..14 centered at 0, plus binary tree component on 15..24 rooted at 15
        for (int i = 1; i < 15; ++i) g.AddEdge(0, i);
        for (int i = 16; i < n; ++i) g.AddEdge(15 + (i - 16) / 2, i);

        VerifyCentroidTree(g);
        Graph<Undirected, int> bin = g.Binarize(0);
        for (int u = 0; u < bin.VertexCount; ++u) {
            int deg = 0;
            foreach (int _ in bin.GetNeighbors(u)) ++deg;
            Assert.True(deg <= 3);
        }

        for (int u = 0; u < n; ++u) {
            int[] exp = NaiveUnweightedDistancesFrom(g, u);
            int[] act = new int[bin.VertexCount];
            Array.Fill(act, -1);
            DequeBfs01(bin, u, act);
            for (int v = 0; v < n; ++v) Assert.Equal(exp[v], act[v]);
        }
    }

    private static void DequeBfs01(Graph<Undirected, int> g, int src, int[] dist) {
        LinkedList<int> dq = new();
        dist[src] = 0;
        dq.AddFirst(src);
        while (dq.Count > 0) {
            int u = dq.First!.Value;
            dq.RemoveFirst();
            foreach (var (v, w) in g.GetEdges(u)) {
                int nd = dist[u] + w;
                if (dist[v] < 0 || nd < dist[v]) {
                    dist[v] = nd;
                    if (w == 0) dq.AddFirst(v);
                    else dq.AddLast(v);
                }
            }
        }
    }

    [Fact]
    public void LargeChainAndLargeStarLogarithmicDepthAndNoStackOverflow() {
        const int n = 80_000;
        Graph<Undirected, NoWeight> chain = new(n, n - 1);
        for (int i = 1; i < n; ++i) chain.AddEdge(i - 1, i);

        CentroidTree ctChain = chain.ToCentroidTree();
        for (int i = 0; i < n; ++i) Assert.True(ctChain.Level(i) <= 17);

        EdgeCentroidTree ectChain = chain.Binarize().ToEdgeCentroidTree();
        foreach (int id in ectChain.Order) Assert.True(ectChain.Level(id) <= 28);

        Graph<Undirected, NoWeight> star = new(n, n - 1);
        for (int i = 1; i < n; ++i) star.AddEdge(0, i);

        CentroidTree ctStar = star.ToCentroidTree();
        Assert.Equal(0, ctStar.Root);
        for (int i = 1; i < n; ++i) Assert.Equal(1, ctStar.Level(i));

        Graph<Undirected, int> binStar = star.Binarize();
        Assert.True(binStar.VertexCount <= 2 * n - 2);
        EdgeCentroidTree ectStar = binStar.ToEdgeCentroidTree();
        foreach (int id in ectStar.Order) Assert.True(ectStar.Level(id) <= 28);
    }

    [Fact]
    public void RandomWeightedTreesAndForests() {
        Random rng = new(20261226);
        for (int tc = 0; tc < 100; ++tc) {
            int n = rng.Next(1, 30);
            int mode = tc % 5;
            Graph<Undirected, long> g = new(n, n);
            for (int i = 1; i < n; ++i) {
                if (mode == 4 && rng.Next(5) == 0) continue; // forest
                int p = mode switch {
                    0 => rng.Next(i),
                    1 => i - 1,
                    2 => 0,
                    3 => i < n / 2 ? i - 1 : 0, // line_star
                    _ => rng.Next(i),
                };
                g.AddEdge(p, i, rng.Next(-50, 51));
            }
            VerifyCentroidTree(g);
            VerifyBinarizeAndEdgeCentroid(g);
        }
    }
}
