using System;
using System.Collections.Generic;
using FireFly.DS;
using Xunit;

namespace FireFly.Tests.DS;

public class FunctionalGraphTests {
    private static int NaiveJump(int[] next, int u, long k) {
        int n = next.Length;
        int[] seen = new int[n];
        Array.Fill(seen, -1);
        int cur = u;
        for (long step = 0; step < k; ++step) {
            if (seen[cur] != -1) {
                long cycLen = step - seen[cur];
                long rem = (k - step) % cycLen;
                for (long j = 0; j < rem; ++j) cur = next[cur];
                return cur;
            }
            seen[cur] = (int)step;
            cur = next[cur];
        }
        return cur;
    }

    private static int NaiveDistance(int[] next, int u, int v) {
        int n = next.Length;
        int cur = u;
        for (int step = 0; step <= n; ++step) {
            if (cur == v) return step;
            cur = next[cur];
        }
        return -1;
    }

    private static int NaiveMeetTime(int[] next, int u, int v) {
        int n = next.Length;
        int a = u, b = v;
        for (int t = 0; t <= 2 * n; ++t) {
            if (a == b) return t;
            a = next[a];
            b = next[b];
        }
        return -1;
    }

    private static void VerifyAllAgainstNaive(int[] next) {
        int n = next.Length;
        int[] copy = (int[])next.Clone();
        FunctionalGraph fg = new(copy);
        // Mutating input array must not affect FunctionalGraph.
        Array.Fill(copy, 0);

        Assert.Equal(n, fg.Count);
        for (int u = 0; u < n; ++u) Assert.Equal(next[u], fg[u]);

        // Verify cycles cover every cycle vertex once and follow outgoing edges.
        bool[] inAnyCycle = new bool[n];
        int totalCompSize = 0;
        for (int cid = 0; cid < fg.CycleCount; ++cid) {
            ReadOnlySpan<int> cyc = fg.GetCycle(cid);
            Assert.True(cyc.Length >= 1);
            totalCompSize += fg.ComponentSize(cid);
            for (int i = 0; i < cyc.Length; ++i) {
                int u = cyc[i];
                Assert.False(inAnyCycle[u]);
                inAnyCycle[u] = true;
                Assert.True(fg.IsOnCycle(u));
                Assert.Equal(cid, fg.CycleId(u));
                Assert.Equal(i, fg.CyclePos(u));
                Assert.Equal(cyc.Length, fg.CycleLength(u));
                Assert.Equal(u, fg.Root(u));
                Assert.Equal(0, fg.Depth(u));
                Assert.Equal(cyc[(i + 1) % cyc.Length], fg[u]);
                Assert.Equal(cyc[(i - 1 + cyc.Length) % cyc.Length], fg.CyclePrev(u));
            }
        }
        Assert.Equal(n, totalCompSize);

        // Verify component sizes and cycle membership per vertex.
        int[] compCount = new int[fg.CycleCount];
        for (int u = 0; u < n; ++u) {
            int cid = fg.CycleId(u);
            ++compCount[cid];
            Assert.Equal(inAnyCycle[u], fg.IsOnCycle(u));
            Assert.Equal(fg.GetCycle(cid).Length, fg.CycleLength(u));
            int r = fg.Root(u);
            Assert.True(fg.IsOnCycle(r));
            Assert.Equal(cid, fg.CycleId(r));
            int d = fg.Depth(u);
            if (inAnyCycle[u]) {
                Assert.Equal(0, d);
                Assert.Equal(u, r);
            } else {
                Assert.True(d > 0);
                Assert.Equal(r, NaiveJump(next, u, d));
                Assert.False(fg.IsOnCycle(NaiveJump(next, u, d - 1)));
            }
        }
        for (int cid = 0; cid < fg.CycleCount; ++cid) {
            Assert.Equal(compCount[cid], fg.ComponentSize(cid));
        }

        // Verify TreeOrder: exact set of non-cycle vertices, every child before its parent.
        ReadOnlySpan<int> treeOrder = fg.TreeOrder;
        int[] posInOrder = new int[n];
        Array.Fill(posInOrder, -1);
        for (int i = 0; i < treeOrder.Length; ++i) {
            int u = treeOrder[i];
            Assert.False(fg.IsOnCycle(u));
            Assert.Equal(-1, posInOrder[u]);
            posInOrder[u] = i;
        }
        int expectedTreeCount = 0;
        for (int u = 0; u < n; ++u) {
            if (!fg.IsOnCycle(u)) {
                ++expectedTreeCount;
                Assert.NotEqual(-1, posInOrder[u]);
                int p = fg[u];
                if (!fg.IsOnCycle(p)) Assert.True(posInOrder[u] < posInOrder[p]);
            }
        }
        Assert.Equal(expectedTreeCount, treeOrder.Length);

        // Verify GetTreeChildren: exact non-cycle preimages.
        int totalTreeChildren = 0;
        for (int u = 0; u < n; ++u) {
            HashSet<int> expected = [];
            for (int v = 0; v < n; ++v) {
                if (next[v] == u && !fg.IsOnCycle(v)) expected.Add(v);
            }
            ReadOnlySpan<int> children = fg.GetTreeChildren(u);
            Assert.Equal(expected.Count, children.Length);
            totalTreeChildren += children.Length;
            foreach (int v in children) Assert.True(expected.Remove(v));
            Assert.Empty(expected);
        }
        Assert.Equal(expectedTreeCount, totalTreeChildren);

        // Verify EulerOrder, Tin, Tout, SubtreeSize, IsTreeAncestor.
        ReadOnlySpan<int> euler = fg.EulerOrder;
        Assert.Equal(n, euler.Length);
        bool[] seenEuler = new bool[n];
        for (int i = 0; i < n; ++i) {
            int u = euler[i];
            Assert.False(seenEuler[u]);
            seenEuler[u] = true;
            Assert.Equal(i, fg.Tin(u));
        }
        for (int u = 0; u < n; ++u) {
            int l = fg.Tin(u), r = fg.Tout(u);
            Assert.Equal(fg.SubtreeSize(u), r - l);
            Assert.True(r > l);
            int actualSub = 0;
            for (int v = 0; v < n; ++v) {
                bool isAnc = fg.Root(u) == fg.Root(v) && fg.Depth(v) >= fg.Depth(u) &&
                    NaiveJump(next, v, fg.Depth(v) - fg.Depth(u)) == u;
                Assert.Equal(isAnc, fg.IsTreeAncestor(u, v));
                if (isAnc) {
                    ++actualSub;
                    Assert.InRange(fg.Tin(v), l, r - 1);
                }
            }
            Assert.Equal(actualSub, fg.SubtreeSize(u));
        }

        // Verify Jump and JumpAll across small and huge k.
        long[] ks = [0, 1, 2, 3, Math.Max(1, n / 2), n, 2L * n, 1_000_000_007L, 1_000_000_000_000_000_000L, long.MaxValue];
        foreach (long k in ks) {
            int[] all = fg.JumpAll(k);
            Assert.Equal(n, all.Length);
            for (int u = 0; u < n; ++u) {
                int expected = NaiveJump(next, u, k);
                Assert.Equal(expected, fg.Jump(u, k));
                Assert.Equal(expected, all[u]);
            }
        }

        // Verify Distance, TreeLca, MeetTime for all pairs.
        for (int u = 0; u < n; ++u) {
            for (int v = 0; v < n; ++v) {
                Assert.Equal(NaiveDistance(next, u, v), fg.Distance(u, v));
                Assert.Equal(NaiveMeetTime(next, u, v), fg.MeetTime(u, v));

                int expectedLca = -1;
                if (fg.Root(u) == fg.Root(v)) {
                    int a = u, b = v;
                    while (fg.Depth(a) > fg.Depth(b)) a = next[a];
                    while (fg.Depth(b) > fg.Depth(a)) b = next[b];
                    while (a != b) {
                        a = next[a];
                        b = next[b];
                    }
                    expectedLca = a;
                }
                Assert.Equal(expectedLca, fg.TreeLca(u, v));
            }
        }
    }

    [Fact]
    public void EmptyGraph() {
        FunctionalGraph fg = new(ReadOnlySpan<int>.Empty);
        Assert.Equal(0, fg.Count);
        Assert.Equal(0, fg.CycleCount);
        Assert.True(fg.TreeOrder.IsEmpty);
        Assert.True(fg.EulerOrder.IsEmpty);
        Assert.Empty(fg.JumpAll(0));
        Assert.Empty(fg.JumpAll(10));
    }

    [Fact]
    public void SingleSelfLoop() {
        int[] next = [0];
        VerifyAllAgainstNaive(next);
    }

    [Fact]
    public void PurePermutationMultipleCycles() {
        // Cycles: (0 -> 1 -> 2 -> 0), (3 -> 4 -> 3), (5 -> 5)
        int[] next = [1, 2, 0, 4, 3, 5];
        VerifyAllAgainstNaive(next);
    }

    [Fact]
    public void HandCraftedMultiComponentGraph() {
        // Component 0: cycle 0 -> 1 -> 2 -> 0, with tree 3 -> 0, 4 -> 3, 5 -> 3, 6 -> 1
        // Component 1: self-loop 7 -> 7, with tree 8 -> 7, 9 -> 8
        int[] next = [1, 2, 0, 0, 3, 3, 1, 7, 7, 8];
        VerifyAllAgainstNaive(next);

        FunctionalGraph fg = new(next);
        Assert.Equal(2, fg.CycleCount);
        Assert.Equal(3, fg.TreeLca(4, 5));
        Assert.Equal(0, fg.TreeLca(4, 0));
        Assert.Equal(-1, fg.TreeLca(4, 6));
        Assert.Equal(-1, fg.TreeLca(4, 9));
        Assert.Equal(1, fg.MeetTime(4, 5));
        Assert.Equal(-1, fg.MeetTime(4, 6));
        Assert.Equal(2, fg.MeetTime(4, 1));
        Assert.Equal(2, fg.MeetTime(9, 7));
        Assert.Equal(2, fg.MeetTime(9, 8));
    }

    [Fact]
    public void BottomUpTreeDpAndCycleDp() {
        // Verify typical pseudotree DP workflow: compute subtree sums via TreeOrder,
        // then sum around each cycle via GetCycle.
        int[] next = [1, 2, 0, 0, 3, 3, 1, 7, 7, 8];
        int[] w = [10, 20, 30, 4, 5, 6, 7, 100, 1, 2];
        FunctionalGraph fg = new(next);

        int[] dp = (int[])w.Clone();
        foreach (int u in fg.TreeOrder) dp[fg[u]] += dp[u];

        Assert.Equal(25, dp[0]);  // 10 + 4 + 5 + 6
        Assert.Equal(27, dp[1]);  // 20 + 7
        Assert.Equal(30, dp[2]);  // 30
        Assert.Equal(103, dp[7]); // 100 + 1 + 2

        int total = 0;
        for (int cid = 0; cid < fg.CycleCount; ++cid) {
            int compSum = 0;
            foreach (int r in fg.GetCycle(cid)) compSum += dp[r];
            total += compSum;
        }
        Assert.Equal(185, total);
    }

    [Fact]
    public void DeepChainIterativeNoStackOverflow() {
        const int n = 200_000;
        int[] next = new int[n];
        next[0] = 0;
        for (int i = 1; i < n; ++i) next[i] = i - 1;

        FunctionalGraph fg = new(next);
        Assert.Equal(n, fg.Count);
        Assert.Equal(1, fg.CycleCount);
        Assert.Equal(n - 1, fg.Depth(n - 1));
        Assert.Equal(n, fg.SubtreeSize(0));
        Assert.Equal(n - 1 - 12345, fg.Jump(n - 1, 12345));
        Assert.Equal(0, fg.Jump(n - 1, n));
        Assert.Equal(0, fg.Jump(n - 1, long.MaxValue));
        Assert.Equal(n - 1, fg.Distance(n - 1, 0));
        Assert.Equal(-1, fg.Distance(0, n - 1));
        Assert.Equal(50_000, fg.TreeLca(50_000, 150_000));
        Assert.Equal(150_000, fg.MeetTime(50_000, 150_000));

        int[] jumped = fg.JumpAll(12345);
        for (int i = 0; i < n; ++i) {
            Assert.Equal(Math.Max(0, i - 12345), jumped[i]);
        }
    }

    [Fact]
    public void LargeStarGraph() {
        const int n = 100_000;
        int[] next = new int[n];
        FunctionalGraph fg = new(next);

        Assert.Equal(n, fg.Count);
        Assert.Equal(1, fg.CycleCount);
        Assert.Equal(n - 1, fg.GetTreeChildren(0).Length);
        Assert.Equal(n, fg.SubtreeSize(0));
        Assert.Equal(0, fg.TreeLca(1, n - 1));
        Assert.Equal(1, fg.MeetTime(1, n - 1));
        Assert.Equal(1, fg.MeetTime(0, n - 1));
    }

    [Fact]
    public void RandomDifferentialTests() {
        Random rng = new(20261212);
        for (int tc = 0; tc < 200; ++tc) {
            int n = rng.Next(1, 35);
            int[] next = new int[n];
            int mode = tc % 4;
            for (int i = 0; i < n; ++i) {
                next[i] = mode switch {
                    0 => rng.Next(n),
                    1 => rng.Next(4) == 0 ? i : rng.Next(n),
                    2 => i == 0 ? rng.Next(n) : rng.Next(i),
                    _ => (i + 1) % n,
                };
            }
            if (mode == 3) {
                // Perturb a pure cycle into a few cycles and trees.
                for (int j = 0; j < n / 3; ++j) next[rng.Next(n)] = rng.Next(n);
            }
            VerifyAllAgainstNaive(next);
        }
    }
}
