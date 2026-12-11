using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FireFly.DS;
using FireFly.Extensions;
using Xunit;

namespace FireFly.Tests.DS;

public class TreeMapTests {
    private struct Counter {
        public int A;
        public int B;
    }

    private static void VerifyRbInvariants<TKey, TValue>(TreeMap<TKey, TValue> map) {
        Type t = typeof(TreeMap<TKey, TValue>);
        object header = t.GetField("header", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(map)!;
        int count = (int)t.GetField("count", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(map)!;
        IComparer<TKey> cmp = map.Comparer;

        Type nodeType = header.GetType();
        FieldInfo fKey = nodeType.GetField("Key")!;
        FieldInfo fLeft = nodeType.GetField("Left")!;
        FieldInfo fRight = nodeType.GetField("Right")!;
        FieldInfo fParent = nodeType.GetField("Parent")!;
        FieldInfo fColor = nodeType.GetField("Color")!;

        Assert.Equal(2, Convert.ToInt32(fColor.GetValue(header))); // Header
        object? root = fParent.GetValue(header);
        object? leftmost = fLeft.GetValue(header);
        object? rightmost = fRight.GetValue(header);

        if (count == 0) {
            Assert.Null(root);
            Assert.Same(header, leftmost);
            Assert.Same(header, rightmost);
            Assert.True(map.IsEmpty);
            Assert.Equal(map.End, map.Begin);
            Assert.Equal(map.End, map.Last);
            return;
        }

        Assert.NotNull(root);
        Assert.Same(header, fParent.GetValue(root));
        Assert.Equal(0, Convert.ToInt32(fColor.GetValue(root))); // Root must be Black

        int visited = 0;
        bool hasPrev = false;
        TKey prevKey = default!;
        object? firstNode = null;
        object? lastNode = null;

        int Check(object? n, object expectedParent) {
            if (n == null) return 1;
            Assert.Same(expectedParent, fParent.GetValue(n));
            int color = Convert.ToInt32(fColor.GetValue(n));
            Assert.True(color == 0 || color == 1);

            object? l = fLeft.GetValue(n);
            object? r = fRight.GetValue(n);
            if (color == 1) {
                if (l != null) Assert.Equal(0, Convert.ToInt32(fColor.GetValue(l)));
                if (r != null) Assert.Equal(0, Convert.ToInt32(fColor.GetValue(r)));
            }

            int bhL = Check(l, n);

            TKey key = (TKey)fKey.GetValue(n)!;
            if (hasPrev) Assert.True(cmp.Compare(prevKey, key) < 0);
            prevKey = key;
            hasPrev = true;
            firstNode ??= n;
            lastNode = n;
            visited++;

            int bhR = Check(r, n);
            Assert.Equal(bhL, bhR);
            return bhL + (color == 0 ? 1 : 0);
        }

        Check(root, header);
        Assert.Equal(count, visited);
        Assert.Same(firstNode, leftmost);
        Assert.Same(lastNode, rightmost);
    }

    [Fact]
    public void EmptyMapAndDistinctEndSentinels() {
        TreeMap<int, string> a = new();
        TreeMap<int, string> b = new();

        Assert.Empty(a);
        Assert.True(a.IsEmpty);
        Assert.Equal(a.End, a.Begin);
        Assert.Equal(a.End, a.Last);
        Assert.True(a.End.IsEnd);
        Assert.NotEqual(a.End, b.End);
        Assert.True(a.End != b.End);

        Assert.Equal(a.End, a.Find(10));
        Assert.Equal(a.End, a.LowerBound(10));
        Assert.Equal(a.End, a.UpperBound(10));
        Assert.Equal((a.End, a.End), a.EqualRange(10));
        Assert.False(a.ContainsKey(10));
        Assert.False(a.TryGetValue(10, out _));
        Assert.False(a.Remove(10));
        Assert.Empty(a);
        Assert.Empty(a.Reversed());
        Assert.Empty(a.Range(a.Begin, a.End));
        Assert.Equal(a.End, a.Erase(a.Begin, a.End));
        VerifyRbInvariants(a);
    }

    [Fact]
    public void RefIndexerAtAndInPlaceStructMutation() {
        TreeMap<int, int> mp = new();
        Assert.Equal(0, mp[5]);
        Assert.Single(mp);

        mp[5]++;
        mp[5] += 9;
        Assert.Equal(10, mp[5]);
        Assert.Equal(10, mp.At(5));

        ref int v5 = ref mp[5];
        for (int i = 0; i < 64; i++) {
            if (i != 5) mp[i] = i * 2;
        }
        v5 = 999;
        Assert.Equal(999, mp.At(5));
        VerifyRbInvariants(mp);

        TreeMap<int, Counter> cs = new();
        cs[1].A = 7;
        cs[1].B = 11;
        Assert.Equal(7, cs.At(1).A);
        Assert.Equal(11, cs.At(1).B);

        var it = cs.Find(1);
        it.Value.A += 3;
        Assert.Equal(10, cs[1].A);
        VerifyRbInvariants(cs);
    }

    [Fact]
    public void ConstructorsInitializersAndCustomComparer() {
        TreeMap<int, string> mp = new() { { 3, "c" }, { 1, "a" }, { 2, "b" } };
        Assert.Equal([1, 2, 3], mp.Select(kv => kv.Key).ToArray());
        Assert.Equal(["a", "b", "c"], mp.Select(kv => kv.Value).ToArray());

        KeyValuePair<int, int>[] pairs = [new(2, 20), new(1, 10), new(2, 99), new(3, 30)];
        TreeMap<int, int> desc = new(pairs, Comparer<int>.Create((x, y) => y.CompareTo(x)));
        Assert.Equal([3, 2, 1], desc.Select(kv => kv.Key).ToArray());
        Assert.Equal(20, desc.At(2));
        VerifyRbInvariants(desc);
    }

    [Fact]
    public void IteratorNavigationBoundsAndEnumerables() {
        TreeMap<int, int> mp = new();
        int[] keys = [10, 20, 30, 40, 50];
        foreach (int k in keys) mp.Add(k, k * 10);
        VerifyRbInvariants(mp);

        Assert.Equal(10, mp.Begin.Key);
        Assert.Equal(50, mp.Last.Key);
        Assert.Equal(mp.Last, mp.End.Prev());

        var it = mp.Begin;
        var (k0, v0) = it;
        Assert.Equal(10, k0);
        Assert.Equal(100, v0);

        Assert.Equal(30, it.Next(2).Key);
        Assert.Equal(50, it.Next(4).Key);
        Assert.Equal(mp.End, it.Next(5));
        Assert.Equal(20, mp.End.Prev(4).Key);
        Assert.Equal(20, mp.Find(40).Next(-2).Key);
        Assert.Equal(40, mp.Find(20).Prev(-2).Key);

        List<int> fwd = [];
        for (var p = mp.Begin; p != mp.End; ++p) fwd.Add(p.Key);
        Assert.Equal(keys, fwd);

        List<int> bwd = [];
        for (var p = mp.End; p != mp.Begin;) {
            --p;
            bwd.Add(p.Key);
        }
        Assert.Equal(keys.Reverse(), bwd);
        Assert.Equal(keys.Reverse(), mp.Reversed().Select(kv => kv.Key));

        Assert.Equal(20, mp.LowerBound(15).Key);
        Assert.Equal(20, mp.LowerBound(20).Key);
        Assert.Equal(30, mp.UpperBound(20).Key);
        Assert.Equal(mp.End, mp.LowerBound(51));
        Assert.Equal(mp.End, mp.UpperBound(50));

        var (lo20, hi20) = mp.EqualRange(20);
        Assert.Equal(20, lo20.Key);
        Assert.Equal(30, hi20.Key);

        var (lo25, hi25) = mp.EqualRange(25);
        Assert.Equal(30, lo25.Key);
        Assert.Equal(lo25, hi25);

        var (lo50, hi50) = mp.EqualRange(50);
        Assert.Equal(50, lo50.Key);
        Assert.Equal(mp.End, hi50);

        Assert.Equal([20, 30, 40], mp.Range(mp.LowerBound(20), mp.UpperBound(40)).Select(kv => kv.Key));
        Assert.Empty(mp.Range(mp.Find(30), mp.Find(30)));

        var e = mp.GetEnumerator();
        Assert.True(e.MoveNext());
        Assert.Equal(10, e.Current.Key);
        e.Reset();
        Assert.True(e.MoveNext());
        Assert.Equal(10, e.Current.Key);
        e.Dispose();
    }

    [Fact]
    public void InsertHintAllPaths() {
        TreeMap<int, int> mp = new();
        // Empty tree with End hint
        var it10 = mp.Insert(mp.End, 10, 100);
        Assert.Equal(10, it10.Key);

        // End hint hit (new max) and dup
        var it30 = mp.Insert(mp.End, 30, 300);
        Assert.Equal(it30, mp.Insert(mp.End, 30, 999));
        Assert.Equal(300, it30.Value);

        // Begin hint hit (new min)
        var it0 = mp.Insert(mp.Begin, 0, 0);
        Assert.Equal(0, mp.Begin.Key);

        // Interior before-hint hit (between 10 and 30)
        var it20 = mp.Insert(it30, 20, 200);
        Assert.Equal(20, it20.Key);

        // Interior after-hint hit (between 20 and 30)
        var it25 = mp.Insert(it20, 25, 250);
        Assert.Equal(25, it25.Key);

        // Duplicate via predecessor/successor of hint
        Assert.Equal(it20, mp.Insert(it25, 20, 777));
        Assert.Equal(it25, mp.Insert(it20, 25, 777));

        // Bad hint fallback
        var it5 = mp.Insert(mp.End, 5, 50);
        Assert.Equal(5, it5.Key);
        var it40 = mp.Insert(it0, 40, 400);
        Assert.Equal(40, it40.Key);

        Assert.Equal([0, 5, 10, 20, 25, 30, 40], mp.Select(kv => kv.Key).ToArray());
        VerifyRbInvariants(mp);

        // Ascending bulk insert with End hint
        TreeMap<int, int> asc = new();
        for (int i = 0; i < 200; i++) asc.Insert(asc.End, i, i);
        Assert.Equal(Enumerable.Range(0, 200), asc.Select(kv => kv.Key));
        VerifyRbInvariants(asc);

        // Descending bulk insert with Begin hint
        TreeMap<int, int> desc = new();
        for (int i = 199; i >= 0; i--) desc.Insert(desc.Begin, i, i);
        Assert.Equal(Enumerable.Range(0, 200), desc.Select(kv => kv.Key));
        VerifyRbInvariants(desc);
    }

    [Fact]
    public void NodeIteratorStabilityAcrossInsertsAndTwoChildDeletes() {
        TreeMap<int, int> mp = new();
        Dictionary<int, TreeMap<int, int>.Iterator> saved = new();

        for (int i = 0; i < 100; i++) {
            int k = i * 2;
            var (it, ok) = mp.Insert(k, k * 10);
            Assert.True(ok);
            saved[k] = it;
        }
        VerifyRbInvariants(mp);

        // Insert odd keys and verify all existing iterators stayed valid
        for (int i = 0; i < 100; i++) {
            int k = i * 2 + 1;
            var (it, ok) = mp.Insert(k, k * 10);
            Assert.True(ok);
            saved[k] = it;
        }
        VerifyRbInvariants(mp);

        foreach (var (k, it) in saved) {
            Assert.Equal(k, it.Key);
            Assert.Equal(k * 10, it.Value);
            Assert.Equal(it, mp.Find(k));
        }

        // Delete every even key (many have 2 children whose successors are held in saved!)
        for (int i = 0; i < 100; i++) {
            int k = i * 2;
            var nextExpected = saved[k + 1];
            var nextActual = mp.Erase(saved[k]);
            Assert.Equal(nextExpected, nextActual);
            saved.Remove(k);
        }
        VerifyRbInvariants(mp);

        foreach (var (k, it) in saved) {
            Assert.Equal(k, it.Key);
            Assert.Equal(k * 10, it.Value);
            Assert.Equal(it, mp.Find(k));
        }

        // Classic erase-while-iterating range [51, 149]
        for (var it = mp.LowerBound(51); it != mp.End && it.Key <= 149;) {
            saved.Remove(it.Key);
            it = mp.Erase(it);
        }
        VerifyRbInvariants(mp);
        Assert.Equal(saved.Keys.OrderBy(x => x), mp.Select(kv => kv.Key));

        // Erase(first, last)
        var rEnd = mp.Erase(mp.LowerBound(15), mp.UpperBound(35));
        Assert.Equal(mp.UpperBound(35), rEnd);
        VerifyRbInvariants(mp);
        Assert.DoesNotContain(mp, kv => kv.Key >= 15 && kv.Key <= 35);

        // Full range erase
        Assert.Equal(mp.End, mp.Erase(mp.Begin, mp.End));
        Assert.True(mp.IsEmpty);
        VerifyRbInvariants(mp);
    }

    [Fact]
    public void MergePreservesNodesAndHandlesCollisions() {
        TreeMap<int, int> a = new() { { 1, 10 }, { 3, 30 }, { 5, 50 } };
        TreeMap<int, int> b = new() { { 2, 20 }, { 3, 999 }, { 4, 40 }, { 6, 60 } };
        var it2 = b.Find(2);
        var it3b = b.Find(3);

        a.Merge(b);
        VerifyRbInvariants(a);
        VerifyRbInvariants(b);

        Assert.Equal([1, 2, 3, 4, 5, 6], a.Select(kv => kv.Key).ToArray());
        Assert.Equal(30, a.At(3));
        Assert.Equal([3], b.Select(kv => kv.Key).ToArray());
        Assert.Equal(999, b.At(3));

        // Moved node iterator still valid in a; colliding node iterator still valid in b
        Assert.Equal(it2, a.Find(2));
        Assert.Equal(20, it2.Value);
        Assert.Equal(it3b, b.Find(3));

        // Merge into empty map with same comparer (O(1) path)
        TreeMap<int, int> empty = new();
        empty.Merge(a);
        Assert.True(a.IsEmpty);
        Assert.Equal([1, 2, 3, 4, 5, 6], empty.Select(kv => kv.Key).ToArray());
        Assert.Equal(it2, empty.Find(2));
        VerifyRbInvariants(a);
        VerifyRbInvariants(empty);

        // Self-merge is a no-op
        empty.Merge(empty);
        Assert.Equal(6, empty.Count);
        VerifyRbInvariants(empty);
    }

    [Fact]
    public void IDictionaryAndDictExtCompatibility() {
        TreeMap<int, int> cnt = new();
        cnt.Inc(3, 5);
        cnt.Inc(3, 7);
        cnt.Inc(1, 2);
        Assert.Equal(12, cnt.At(3));
        Assert.Equal(2, cnt.At(1));

        TreeMap<int, List<int>> adj = new();
        adj.Inc(2, 10);
        adj.Inc(2, 20);
        adj.Inc(1, 5);
        Assert.Equal([10, 20], adj.At(2));
        Assert.Equal([5], adj.At(1));

        IDictionary<int, int> dict = cnt;
        Assert.False(dict.IsReadOnly);
        Assert.Equal([1, 3], dict.Keys.ToArray());
        Assert.Equal([2, 12], dict.Values.ToArray());
        Assert.True(dict.Contains(new KeyValuePair<int, int>(3, 12)));
        Assert.False(dict.Contains(new KeyValuePair<int, int>(3, 99)));
        dict[4] = 40;
        Assert.Equal(40, dict[4]);
        Assert.False(dict.Remove(new KeyValuePair<int, int>(4, 99)));
        Assert.True(dict.Remove(new KeyValuePair<int, int>(4, 40)));

        KeyValuePair<int, int>[] buf = new KeyValuePair<int, int>[3];
        dict.CopyTo(buf, 1);
        Assert.Equal(new KeyValuePair<int, int>(1, 2), buf[1]);
        Assert.Equal(new KeyValuePair<int, int>(3, 12), buf[2]);
        VerifyRbInvariants(cnt);
    }

    [Fact]
    public void RandomizedStressAgainstSortedDictionary() {
        Random rng = new(20261212);
        TreeMap<int, int> mp = new();
        SortedDictionary<int, int> refMap = new();

        const int keyRange = 120;
        for (int step = 0; step < 5000; step++) {
            int op = rng.Next(100);
            int k = rng.Next(keyRange);
            int v = rng.Next(-1000, 1000);

            if (op < 15) {
                var (it, ins) = mp.Insert(k, v);
                bool refIns = refMap.TryAdd(k, v);
                Assert.Equal(refIns, ins);
                Assert.Equal(k, it.Key);
                Assert.Equal(refMap[k], it.Value);
            } else if (op < 28) {
                var (it, ins) = mp.InsertOrAssign(k, v);
                bool refIns = !refMap.ContainsKey(k);
                refMap[k] = v;
                Assert.Equal(refIns, ins);
                Assert.Equal(v, it.Value);
            } else if (op < 38) {
                int hintKey = rng.Next(keyRange + 5);
                var hint = rng.Next(3) == 0 ? mp.End : mp.LowerBound(hintKey);
                var it = mp.Insert(hint, k, v);
                refMap.TryAdd(k, v);
                Assert.Equal(k, it.Key);
                Assert.Equal(refMap[k], it.Value);
            } else if (op < 46) {
                mp[k] += v;
                refMap[k] = refMap.GetValueOrDefault(k) + v;
                Assert.Equal(refMap[k], mp.At(k));
            } else if (op < 52) {
                Assert.Equal(refMap.TryAdd(k, v), mp.TryAdd(k, v));
            } else if (op < 64) {
                Assert.Equal(refMap.Remove(k), mp.Remove(k));
            } else if (op < 72) {
                var it = mp.LowerBound(k);
                if (it != mp.End) {
                    int delKey = it.Key;
                    var nextIt = mp.Erase(it);
                    refMap.Remove(delKey);
                    var expectedNext = mp.UpperBound(delKey);
                    Assert.Equal(expectedNext, nextIt);
                }
            } else if (op < 77) {
                int l = rng.Next(keyRange);
                int r = l + rng.Next(10);
                var first = mp.LowerBound(l);
                var last = mp.UpperBound(r);
                Assert.Equal(last, mp.Erase(first, last));
                foreach (int rk in refMap.Keys.Where(x => x >= l && x <= r).ToList()) {
                    refMap.Remove(rk);
                }
            } else if (op < 88) {
                Assert.Equal(refMap.ContainsKey(k), mp.ContainsKey(k));
                Assert.Equal(refMap.TryGetValue(k, out int rv), mp.TryGetValue(k, out int mv));
                Assert.Equal(rv, mv);

                var lb = mp.LowerBound(k);
                var ub = mp.UpperBound(k);
                var (el, eu) = mp.EqualRange(k);
                Assert.Equal(lb, el);
                Assert.Equal(ub, eu);

                int? refLb = refMap.Keys.Cast<int?>().FirstOrDefault(x => x >= k);
                int? refUb = refMap.Keys.Cast<int?>().FirstOrDefault(x => x > k);
                Assert.Equal(refLb == null, lb == mp.End);
                if (refLb != null) Assert.Equal(refLb.Value, lb.Key);
                Assert.Equal(refUb == null, ub == mp.End);
                if (refUb != null) Assert.Equal(refUb.Value, ub.Key);
            } else if (op < 96) {
                TreeMap<int, int> other = new();
                int m = rng.Next(6);
                for (int i = 0; i < m; i++) {
                    int ok = rng.Next(keyRange);
                    int ov = rng.Next(-100, 100);
                    other.Insert(ok, ov);
                }
                List<int> kept = [];
                foreach (var kv in other) {
                    if (!refMap.TryAdd(kv.Key, kv.Value)) kept.Add(kv.Key);
                }
                mp.Merge(other);
                Assert.Equal(kept, other.Select(kv => kv.Key).ToArray());
                VerifyRbInvariants(other);
            } else {
                mp.Clear();
                refMap.Clear();
            }

            Assert.Equal(refMap.Count, mp.Count);
            if (step % 50 == 0) {
                VerifyRbInvariants(mp);
                Assert.Equal(refMap.ToArray(), mp.ToArray());
                Assert.Equal(refMap.Reverse().ToArray(), mp.Reversed().ToArray());
            }
        }

        VerifyRbInvariants(mp);
        Assert.Equal(refMap.ToArray(), mp.ToArray());
    }
}
