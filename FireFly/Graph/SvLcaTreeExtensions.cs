using System;

namespace FireFly.Graph;

/// <summary>Provides <see cref="Tree"/> extensions for building <see cref="SvLca"/> while sharing DFS entry indices.</summary>
public static class SvLcaTreeExtensions {
    /// <summary>Builds an O(1) lowest common ancestor structure from an existing <see cref="Tree"/> in O(n) time and 2n extra integers of space.</summary>
    /// <param name="tree">The rooted tree or forest decomposition whose DFS entry order is reused directly.</param>
    /// <returns>The precomputed <see cref="SvLca"/> structure.</returns>
    public static SvLca ToFastLca(this Tree tree) {
        int n = tree.Count;
        if (n == 0) return new([], [], []);

        int[] mask = GC.AllocateUninitializedArray<int>(n);
        int[] parHead = GC.AllocateUninitializedArray<int>(n + 1);
        int[] ord = tree.order, sz = tree.size, par = tree.parent;

        for (int i = n - 1; i >= 0; --i) {
            int u = ord[i];
            int du = (i << 1) | 1;
            int t = ((i + sz[u]) << 1) | 1;
            int x = t & -SvLca.High(du ^ t);
            mask[u] = x;
            parHead[x >> 1] = par[u];
        }

        for (int i = 0; i < n; ++i) {
            int v = ord[i];
            int x = mask[v];
            int f = parHead[x >> 1];
            mask[v] = (f >= 0 ? mask[f] : 0) | (x & -x);
        }

        return new(tree.tin, mask, parHead);
    }
}
