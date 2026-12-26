using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using AtCoder;

namespace FireFly.Graph;

/// <summary>Provides tree difference updates and bottom-up or top-down tree propagation over <see cref="Tree"/>.</summary>
public static class TreeDiffExtensions {
    /// <summary>Applies a lazy vertex-path addition over the path between two vertices in the same tree in O(log n) time, finalized by <see cref="PropagateUp{T}(Tree, Span{T})"/>.</summary>
    /// <param name="tree">The rooted tree decomposition.</param>
    /// <param name="diff">The vertex difference buffer of length at least <see cref="Tree.Count"/>.</param>
    /// <param name="u">One path endpoint in [0, <see cref="Tree.Count"/>).</param>
    /// <param name="v">The other path endpoint in [0, <see cref="Tree.Count"/>), in the same tree as <paramref name="u"/>.</param>
    /// <param name="delta">The value to add to every vertex on the path.</param>
    public static void AddVertexPath<T>(this Tree tree, Span<T> diff, int u, int v, T delta)
        where T : IAdditionOperators<T, T, T>, ISubtractionOperators<T, T, T> =>
        tree.AddVertexPath(diff, u, v, tree.Lca(u, v), delta);

    /// <summary>Applies a lazy vertex-path addition in O(1) time using a precomputed lowest common ancestor, finalized by <see cref="PropagateUp{T}(Tree, Span{T})"/>.</summary>
    /// <param name="tree">The rooted tree decomposition.</param>
    /// <param name="diff">The vertex difference buffer of length at least <see cref="Tree.Count"/>.</param>
    /// <param name="u">One path endpoint in [0, <see cref="Tree.Count"/>).</param>
    /// <param name="v">The other path endpoint in [0, <see cref="Tree.Count"/>).</param>
    /// <param name="lca">The lowest common ancestor of <paramref name="u"/> and <paramref name="v"/> in <paramref name="tree"/>.</param>
    /// <param name="delta">The value to add to every vertex on the path.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AddVertexPath<T>(this Tree tree, Span<T> diff, int u, int v, int lca, T delta)
        where T : IAdditionOperators<T, T, T>, ISubtractionOperators<T, T, T> {
        diff[u] += delta;
        diff[v] += delta;
        diff[lca] -= delta;
        int p = tree.parent[lca];
        if (p >= 0) diff[p] -= delta;
    }

    /// <summary>Applies a lazy edge-path addition over the path between two vertices in the same tree in O(log n) time, storing each edge's value at its deeper endpoint after <see cref="PropagateUp{T}(Tree, Span{T})"/>.</summary>
    /// <param name="tree">The rooted tree decomposition.</param>
    /// <param name="diff">The edge difference buffer of length at least <see cref="Tree.Count"/>.</param>
    /// <param name="u">One path endpoint in [0, <see cref="Tree.Count"/>).</param>
    /// <param name="v">The other path endpoint in [0, <see cref="Tree.Count"/>), in the same tree as <paramref name="u"/>.</param>
    /// <param name="delta">The value to add to every edge on the path.</param>
    public static void AddEdgePath<T>(this Tree tree, Span<T> diff, int u, int v, T delta)
        where T : IAdditionOperators<T, T, T>, ISubtractionOperators<T, T, T> =>
        tree.AddEdgePath(diff, u, v, tree.Lca(u, v), delta);

    /// <summary>Applies a lazy edge-path addition in O(1) time using a precomputed lowest common ancestor, storing each edge's value at its deeper endpoint after <see cref="PropagateUp{T}(Tree, Span{T})"/>.</summary>
    /// <param name="tree">The rooted tree decomposition.</param>
    /// <param name="diff">The edge difference buffer of length at least <see cref="Tree.Count"/>.</param>
    /// <param name="u">One path endpoint in [0, <see cref="Tree.Count"/>).</param>
    /// <param name="v">The other path endpoint in [0, <see cref="Tree.Count"/>).</param>
    /// <param name="lca">The lowest common ancestor of <paramref name="u"/> and <paramref name="v"/> in <paramref name="tree"/>.</param>
    /// <param name="delta">The value to add to every edge on the path.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void AddEdgePath<T>(this Tree tree, Span<T> diff, int u, int v, int lca, T delta)
        where T : IAdditionOperators<T, T, T>, ISubtractionOperators<T, T, T> {
        diff[u] += delta;
        diff[v] += delta;
        diff[lca] -= delta;
        diff[lca] -= delta;
    }

    /// <summary>Accumulates subtree sums bottom-up in place in O(n) time so each entry holds the sum over its subtree.</summary>
    /// <param name="tree">The rooted tree decomposition.</param>
    /// <param name="values">The array of length at least <see cref="Tree.Count"/> to accumulate in place.</param>
    public static void PropagateUp<T>(this Tree tree, T[] values)
        where T : IAdditionOperators<T, T, T> =>
        tree.PropagateUp(values.AsSpan());

    /// <summary>Accumulates subtree sums bottom-up in place in O(n) time so each entry holds the sum over its subtree.</summary>
    /// <param name="tree">The rooted tree decomposition.</param>
    /// <param name="values">The buffer of length at least <see cref="Tree.Count"/> to accumulate in place.</param>
    public static void PropagateUp<T>(this Tree tree, Span<T> values)
        where T : IAdditionOperators<T, T, T> {
        int[] ord = tree.order, par = tree.parent;
        for (int i = ord.Length - 1; i >= 0; --i) {
            int u = ord[i];
            int p = par[u];
            if (p >= 0) values[p] += values[u];
        }
    }

    /// <summary>Accumulates root-to-vertex prefix sums top-down in place in O(n) time so each entry holds the sum along its path from the root.</summary>
    /// <param name="tree">The rooted tree decomposition.</param>
    /// <param name="values">The array of length at least <see cref="Tree.Count"/> to accumulate in place.</param>
    public static void PropagateDown<T>(this Tree tree, T[] values)
        where T : IAdditionOperators<T, T, T> =>
        tree.PropagateDown(values.AsSpan());

    /// <summary>Accumulates root-to-vertex prefix sums top-down in place in O(n) time so each entry holds the sum along its path from the root.</summary>
    /// <param name="tree">The rooted tree decomposition.</param>
    /// <param name="values">The buffer of length at least <see cref="Tree.Count"/> to accumulate in place.</param>
    public static void PropagateDown<T>(this Tree tree, Span<T> values)
        where T : IAdditionOperators<T, T, T> {
        int[] ord = tree.order, par = tree.parent;
        for (int i = 0; i < ord.Length; ++i) {
            int u = ord[i];
            int p = par[u];
            if (p >= 0) values[u] += values[p];
        }
    }

    /// <summary>Accumulates subtree aggregates bottom-up in place in O(n) time using the monoid operator TOp.</summary>
    /// <param name="tree">The rooted tree decomposition.</param>
    /// <param name="values">The buffer of length at least <see cref="Tree.Count"/> to accumulate in place.</param>
    public static void PropagateUp<T, TOp>(this Tree tree, Span<T> values)
        where TOp : struct, ISegtreeOperator<T> {
        TOp op = default;
        int[] ord = tree.order, par = tree.parent;
        for (int i = ord.Length - 1; i >= 0; --i) {
            int u = ord[i];
            int p = par[u];
            if (p >= 0) values[p] = op.Operate(values[p], values[u]);
        }
    }

    /// <summary>Accumulates root-to-vertex prefix aggregates top-down in place in O(n) time by combining each parent aggregate on the left with the child value on the right under TOp.</summary>
    /// <param name="tree">The rooted tree decomposition.</param>
    /// <param name="values">The buffer of length at least <see cref="Tree.Count"/> to accumulate in place.</param>
    public static void PropagateDown<T, TOp>(this Tree tree, Span<T> values)
        where TOp : struct, ISegtreeOperator<T> {
        TOp op = default;
        int[] ord = tree.order, par = tree.parent;
        for (int i = 0; i < ord.Length; ++i) {
            int u = ord[i];
            int p = par[u];
            if (p >= 0) values[u] = op.Operate(values[p], values[u]);
        }
    }
}
