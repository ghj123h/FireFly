using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace FireFly.DS;

/// <summary>Represents a sorted map implemented as a red-black tree with node-based iterator stability; keys must be nonnull and the comparer must define a consistent total order.</summary>
public class TreeMap<TKey, TValue> : IDictionary<TKey, TValue>, IReadOnlyCollection<KeyValuePair<TKey, TValue>> {
    internal enum NodeColor : byte {
        Black = 0,
        Red = 1,
        Header = 2,
    }

    internal sealed class Node {
        public TKey Key;
        public TValue Value;
        public Node? Left;
        public Node? Right;
        public Node? Parent;
        public NodeColor Color;

        public Node() {
            Key = default!;
            Value = default!;
            Left = this;
            Right = this;
            Color = NodeColor.Header;
        }

        public Node(TKey key, TValue value) {
            Key = key;
            Value = value;
            Color = NodeColor.Red;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Node Successor() {
            if (Right != null) {
                Node p = Right;
                while (p.Left != null) p = p.Left;
                return p;
            }
            Node x = this;
            Node y = Parent!;
            while (y.Color != NodeColor.Header && x == y.Right) {
                x = y;
                y = y.Parent!;
            }
            return y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Node Predecessor() {
            if (Color == NodeColor.Header) return Right!;
            if (Left != null) {
                Node p = Left;
                while (p.Right != null) p = p.Right;
                return p;
            }
            Node x = this;
            Node y = Parent!;
            while (y.Color != NodeColor.Header && x == y.Left) {
                x = y;
                y = y.Parent!;
            }
            return y;
        }
    }

    /// <summary>Represents a bidirectional position in a tree map in ascending key order; an iterator remains valid until its element is removed or the map is cleared.</summary>
    public readonly struct Iterator : IEquatable<Iterator> {
        internal readonly Node node;

        internal Iterator(Node node) => this.node = node;

        /// <summary>Gets the key at the current position; the iterator must not be the past-the-end iterator.</summary>
        public TKey Key => node.Key;

        /// <summary>Gets a mutable reference to the value at the current position; the iterator must not be the past-the-end iterator.</summary>
        public ref TValue Value => ref node.Value;

        /// <summary>Gets whether this iterator is the past-the-end iterator.</summary>
        public bool IsEnd => node.Color == NodeColor.Header;

        /// <summary>Advances an iterator to its successor in amortized O(1) and worst-case O(log n) time.</summary>
        /// <param name="it">The iterator to advance; it must not be the past-the-end iterator.</param>
        /// <returns>An iterator to the next position, or the past-the-end iterator.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Iterator operator ++(Iterator it) => new(it.node.Successor());

        /// <summary>Moves an iterator to its predecessor in amortized O(1) and worst-case O(log n) time.</summary>
        /// <param name="it">The iterator to move; its map must be nonempty and it must not be at the beginning.</param>
        /// <returns>An iterator to the preceding position; the past-the-end iterator moves to the largest element in O(1) time.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Iterator operator --(Iterator it) => new(it.node.Predecessor());

        /// <summary>Returns the successor iterator in amortized O(1) and worst-case O(log n) time; this iterator must not be past the end.</summary>
        /// <returns>An iterator to the next position, or the past-the-end iterator.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Iterator Next() => new(node.Successor());

        /// <summary>Returns the predecessor iterator in amortized O(1) and worst-case O(log n) time; the map must be nonempty and this iterator must not be at the beginning.</summary>
        /// <returns>An iterator to the preceding position; the past-the-end iterator moves to the largest element in O(1) time.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Iterator Prev() => new(node.Predecessor());

        /// <summary>Returns an iterator advanced by a signed number of steps in O(abs(steps) + log n) time.</summary>
        /// <param name="steps">The signed step count; all intermediate and final positions must remain within the map and its past-the-end sentinel.</param>
        /// <returns>The iterator after moving <paramref name="steps"/> positions forward.</returns>
        public Iterator Next(int steps) {
            Node p = node;
            if (steps >= 0) {
                for (int i = 0; i < steps; i++) p = p.Successor();
            } else {
                for (int i = 0; i > steps; i--) p = p.Predecessor();
            }
            return new Iterator(p);
        }

        /// <summary>Returns an iterator moved backward by a signed number of steps in O(abs(steps) + log n) time.</summary>
        /// <param name="steps">The signed step count; all intermediate and final positions must remain within the map and its past-the-end sentinel.</param>
        /// <returns>The iterator after moving <paramref name="steps"/> positions backward.</returns>
        public Iterator Prev(int steps) {
            Node p = node;
            if (steps >= 0) {
                for (int i = 0; i < steps; i++) p = p.Predecessor();
            } else {
                for (int i = 0; i > steps; i--) p = p.Successor();
            }
            return new Iterator(p);
        }

        /// <summary>Deconstructs the current entry into its key and value; the iterator must not be past the end.</summary>
        /// <param name="key">Receives the key at the current position.</param>
        /// <param name="value">Receives the value at the current position.</param>
        public void Deconstruct(out TKey key, out TValue value) {
            key = node.Key;
            value = node.Value;
        }

        /// <summary>Determines whether this iterator refers to the same position as another iterator.</summary>
        /// <param name="other">The iterator to compare with.</param>
        /// <returns>Whether both iterators refer to the same underlying node or sentinel.</returns>
        public bool Equals(Iterator other) => ReferenceEquals(node, other.node);

        /// <summary>Determines whether this iterator refers to the same position as another object.</summary>
        /// <param name="obj">The object to compare with.</param>
        /// <returns>Whether <paramref name="obj"/> is an <see cref="Iterator"/> referring to the same underlying node or sentinel.</returns>
        public override bool Equals(object? obj) => obj is Iterator other && ReferenceEquals(node, other.node);

        /// <summary>Computes a hash code for the iterator position.</summary>
        /// <returns>The hash code of the underlying node.</returns>
        public override int GetHashCode() => RuntimeHelpers.GetHashCode(node);

        /// <summary>Determines whether two iterators refer to the same position.</summary>
        /// <param name="left">The first iterator.</param>
        /// <param name="right">The second iterator.</param>
        /// <returns>Whether both iterators refer to the same underlying node or sentinel.</returns>
        public static bool operator ==(Iterator left, Iterator right) => ReferenceEquals(left.node, right.node);

        /// <summary>Determines whether two iterators refer to different positions.</summary>
        /// <param name="left">The first iterator.</param>
        /// <param name="right">The second iterator.</param>
        /// <returns>Whether the iterators refer to different underlying nodes or sentinels.</returns>
        public static bool operator !=(Iterator left, Iterator right) => !ReferenceEquals(left.node, right.node);
    }

    /// <summary>Enumerates a half-open range of entries in ascending key order in O(k + log n) time and O(1) auxiliary space.</summary>
    public struct Enumerator : IEnumerator<KeyValuePair<TKey, TValue>> {
        private readonly Node start;
        private readonly Node end;
        private Node? cur;
        private bool started;

        internal Enumerator(Node start, Node end) {
            this.start = start;
            this.end = end;
            cur = null;
            started = false;
        }

        /// <summary>Gets the key-value pair at the current position.</summary>
        public KeyValuePair<TKey, TValue> Current => new(cur!.Key, cur.Value);

        object IEnumerator.Current => Current;

        /// <summary>Advances the enumerator to the next entry in amortized O(1) time.</summary>
        /// <returns>Whether the enumerator moved to a valid entry.</returns>
        public bool MoveNext() {
            if (!started) {
                started = true;
                cur = start;
            } else if (cur != end) {
                cur = cur!.Successor();
            }
            return cur != end;
        }

        /// <summary>Resets the enumerator to before the first entry in its range.</summary>
        public void Reset() {
            cur = null;
            started = false;
        }

        /// <summary>Releases enumerator resources.</summary>
        public void Dispose() { }
    }

    /// <summary>Enumerates all entries of a tree map in descending key order in O(n) total time and O(1) auxiliary space.</summary>
    public struct ReverseEnumerator : IEnumerator<KeyValuePair<TKey, TValue>> {
        private readonly Node header;
        private Node? cur;
        private bool started;

        internal ReverseEnumerator(Node header) {
            this.header = header;
            cur = null;
            started = false;
        }

        /// <summary>Gets the key-value pair at the current position.</summary>
        public KeyValuePair<TKey, TValue> Current => new(cur!.Key, cur.Value);

        object IEnumerator.Current => Current;

        /// <summary>Advances the enumerator to the previous entry in ascending key order in amortized O(1) time.</summary>
        /// <returns>Whether the enumerator moved to a valid entry.</returns>
        public bool MoveNext() {
            if (!started) {
                started = true;
                cur = header.Right!;
            } else if (cur != header) {
                cur = cur!.Predecessor();
            }
            return cur != header;
        }

        /// <summary>Resets the enumerator to before the largest entry.</summary>
        public void Reset() {
            cur = null;
            started = false;
        }

        /// <summary>Releases enumerator resources.</summary>
        public void Dispose() { }
    }

    /// <summary>Represents a zero-allocation enumerable view over a half-open iterator range in ascending key order.</summary>
    public readonly struct RangeEnumerable : IEnumerable<KeyValuePair<TKey, TValue>> {
        private readonly Node first;
        private readonly Node last;

        internal RangeEnumerable(Node first, Node last) {
            this.first = first;
            this.last = last;
        }

        /// <summary>Returns an enumerator over the half-open range in ascending key order.</summary>
        /// <returns>An enumerator for the range.</returns>
        public Enumerator GetEnumerator() => new(first, last);

        IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() => GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Represents a zero-allocation enumerable view over a tree map in descending key order.</summary>
    public readonly struct ReverseEnumerable : IEnumerable<KeyValuePair<TKey, TValue>> {
        private readonly Node header;

        internal ReverseEnumerable(Node header) => this.header = header;

        /// <summary>Returns an enumerator over the map in descending key order.</summary>
        /// <returns>A reverse enumerator for the map.</returns>
        public ReverseEnumerator GetEnumerator() => new(header);

        IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() => GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private readonly Node header;
    private readonly IComparer<TKey> comparer;
    private int count;

    /// <summary>Creates an empty tree map using the default key comparer.</summary>
    public TreeMap() : this((IComparer<TKey>?)null) { }

    /// <summary>Creates an empty tree map using the specified key comparer.</summary>
    /// <param name="comparer">The key comparer, or null to use the default comparer.</param>
    public TreeMap(IComparer<TKey>? comparer) {
        header = new Node();
        this.comparer = comparer ?? Comparer<TKey>.Default;
    }

    /// <summary>Creates a tree map populated with the given key-value pairs in O(n log n) time; duplicate keys keep the first inserted value.</summary>
    /// <param name="items">The nonnull sequence of pairs to insert.</param>
    /// <param name="comparer">The key comparer, or null to use the default comparer.</param>
    public TreeMap(IEnumerable<KeyValuePair<TKey, TValue>> items, IComparer<TKey>? comparer = null) : this(comparer) {
        foreach (var kv in items) Insert(kv.Key, kv.Value);
    }

    /// <summary>Gets the number of entries in the map.</summary>
    public int Count => count;

    /// <summary>Gets whether the map contains no entries.</summary>
    public bool IsEmpty => count == 0;

    /// <summary>Gets the comparer used to order keys.</summary>
    public IComparer<TKey> Comparer => comparer;

    /// <summary>Gets an iterator to the smallest key, or <see cref="End"/> when the map is empty.</summary>
    public Iterator Begin => new(header.Left!);

    /// <summary>Gets the past-the-end sentinel iterator.</summary>
    public Iterator End => new(header);

    /// <summary>Gets an iterator to the largest key, or <see cref="End"/> when the map is empty.</summary>
    public Iterator Last => new(header.Right!);

    /// <summary>Gets a mutable reference to the value associated with a key in O(log n) time, inserting the default value if the key is absent.</summary>
    /// <param name="key">The key to look up or insert; it must not be null.</param>
    /// <returns>A reference to the stored value associated with <paramref name="key"/>.</returns>
    public ref TValue this[TKey key] {
        get {
            Node? x = FindInsertPos(key, out Node p, out bool left);
            if (x != null) return ref x.Value;
            Node z = new(key, default!);
            LinkAndFixInsert(z, p, left);
            return ref z.Value;
        }
    }

    /// <summary>Gets a mutable reference to the value associated with an existing key in O(log n) time without inserting.</summary>
    /// <param name="key">The key to look up; it must not be null and must already exist in the map.</param>
    /// <returns>A reference to the stored value associated with <paramref name="key"/>.</returns>
    public ref TValue At(TKey key) => ref FindNode(key)!.Value;

    /// <summary>Attempts to get the value associated with a key in O(log n) time.</summary>
    /// <param name="key">The key to look up; it must not be null.</param>
    /// <param name="value">Receives the associated value when found, or the default value otherwise.</param>
    /// <returns>Whether <paramref name="key"/> was found.</returns>
    public bool TryGetValue(TKey key, out TValue value) {
        Node? x = FindNode(key);
        if (x != null) {
            value = x.Value;
            return true;
        }
        value = default!;
        return false;
    }

    /// <summary>Finds the position of a key in O(log n) time.</summary>
    /// <param name="key">The key to find; it must not be null.</param>
    /// <returns>An iterator to the matching entry, or <see cref="End"/> when the key is absent.</returns>
    public Iterator Find(TKey key) => new(FindNode(key) ?? header);

    /// <summary>Determines whether the map contains a key in O(log n) time.</summary>
    /// <param name="key">The key to find; it must not be null.</param>
    /// <returns>Whether <paramref name="key"/> is present.</returns>
    public bool ContainsKey(TKey key) => FindNode(key) != null;

    /// <summary>Finds the first position whose key is not less than the given key in O(log n) time.</summary>
    /// <param name="key">The search key; it must not be null.</param>
    /// <returns>The first matching position, or <see cref="End"/> when no such entry exists.</returns>
    public Iterator LowerBound(TKey key) {
        Node? x = header.Parent;
        Node res = header;
        while (x != null) {
            if (comparer.Compare(key, x.Key) <= 0) {
                res = x;
                x = x.Left;
            } else {
                x = x.Right;
            }
        }
        return new Iterator(res);
    }

    /// <summary>Finds the first position whose key is greater than the given key in O(log n) time.</summary>
    /// <param name="key">The search key; it must not be null.</param>
    /// <returns>The first matching position, or <see cref="End"/> when no such entry exists.</returns>
    public Iterator UpperBound(TKey key) {
        Node? x = header.Parent;
        Node res = header;
        while (x != null) {
            if (comparer.Compare(key, x.Key) < 0) {
                res = x;
                x = x.Left;
            } else {
                x = x.Right;
            }
        }
        return new Iterator(res);
    }

    /// <summary>Finds the half-open range of positions matching a key in O(log n) time.</summary>
    /// <param name="key">The search key; it must not be null.</param>
    /// <returns>A tuple of the lower bound and upper bound for <paramref name="key"/>.</returns>
    public (Iterator Lower, Iterator Upper) EqualRange(TKey key) {
        Node? x = header.Parent;
        Node res = header;
        while (x != null) {
            int c = comparer.Compare(key, x.Key);
            if (c < 0) {
                res = x;
                x = x.Left;
            } else if (c > 0) {
                x = x.Right;
            } else {
                return (new Iterator(x), new Iterator(x.Successor()));
            }
        }
        return (new Iterator(res), new Iterator(res));
    }

    /// <summary>Inserts a key-value pair if the key is not already present in O(log n) time.</summary>
    /// <param name="key">The key to insert; it must not be null.</param>
    /// <param name="value">The value to associate with the key if inserted.</param>
    /// <returns>The iterator to the inserted or existing entry, and whether a new entry was inserted.</returns>
    public (Iterator Iterator, bool Inserted) Insert(TKey key, TValue value) {
        Node? x = FindInsertPos(key, out Node p, out bool left);
        if (x != null) return (new Iterator(x), false);
        Node z = new(key, value);
        LinkAndFixInsert(z, p, left);
        return (new Iterator(z), true);
    }

    /// <summary>Inserts a key-value pair using a position hint in amortized O(1) time when the key belongs immediately before or after the hint, or O(log n) time otherwise.</summary>
    /// <param name="hint">A valid iterator belonging to this map, including <see cref="End"/>.</param>
    /// <param name="key">The key to insert; it must not be null.</param>
    /// <param name="value">The value to associate with the key if inserted.</param>
    /// <returns>The iterator to the inserted or existing entry.</returns>
    public Iterator Insert(Iterator hint, TKey key, TValue value) {
        if (count == 0) {
            Node z = new(key, value);
            LinkAndFixInsert(z, header, true);
            return new Iterator(z);
        }

        Node h = hint.node;
        if (h == header) {
            Node max = header.Right!;
            int cm = comparer.Compare(key, max.Key);
            if (cm > 0) {
                Node z = new(key, value);
                LinkAndFixInsert(z, max, false);
                return new Iterator(z);
            }
            if (cm == 0) return new Iterator(max);
            return Insert(key, value).Iterator;
        }

        int c = comparer.Compare(key, h.Key);
        if (c == 0) return hint;
        if (c < 0) {
            if (h == header.Left) {
                Node z = new(key, value);
                LinkAndFixInsert(z, h, true);
                return new Iterator(z);
            }
            Node prev = h.Predecessor();
            int cp = comparer.Compare(key, prev.Key);
            if (cp == 0) return new Iterator(prev);
            if (cp > 0) {
                Node z = new(key, value);
                if (prev.Right == null) LinkAndFixInsert(z, prev, false);
                else LinkAndFixInsert(z, h, true);
                return new Iterator(z);
            }
        } else {
            if (h == header.Right) {
                Node z = new(key, value);
                LinkAndFixInsert(z, h, false);
                return new Iterator(z);
            }
            Node next = h.Successor();
            int cn = comparer.Compare(key, next.Key);
            if (cn == 0) return new Iterator(next);
            if (cn < 0) {
                Node z = new(key, value);
                if (h.Right == null) LinkAndFixInsert(z, h, false);
                else LinkAndFixInsert(z, next, true);
                return new Iterator(z);
            }
        }
        return Insert(key, value).Iterator;
    }

    /// <summary>Inserts a key-value pair or assigns to the existing entry in O(log n) time.</summary>
    /// <param name="key">The key to insert or update; it must not be null.</param>
    /// <param name="value">The value to store.</param>
    /// <returns>The iterator to the inserted or updated entry, and whether a new entry was inserted.</returns>
    public (Iterator Iterator, bool Inserted) InsertOrAssign(TKey key, TValue value) {
        Node? x = FindInsertPos(key, out Node p, out bool left);
        if (x != null) {
            x.Value = value;
            return (new Iterator(x), false);
        }
        Node z = new(key, value);
        LinkAndFixInsert(z, p, left);
        return (new Iterator(z), true);
    }

    /// <summary>Attempts to insert a key-value pair in O(log n) time without overwriting an existing key.</summary>
    /// <param name="key">The key to insert; it must not be null.</param>
    /// <param name="value">The value to associate with the key if inserted.</param>
    /// <returns>Whether a new entry was inserted.</returns>
    public bool TryAdd(TKey key, TValue value) {
        Node? x = FindInsertPos(key, out Node p, out bool left);
        if (x != null) return false;
        LinkAndFixInsert(new Node(key, value), p, left);
        return true;
    }

    /// <summary>Adds a new key-value pair in O(log n) time.</summary>
    /// <param name="key">The key to add; it must not be null or already present in the map.</param>
    /// <param name="value">The value to associate with the key.</param>
    public void Add(TKey key, TValue value) {
        FindInsertPos(key, out Node p, out bool left);
        LinkAndFixInsert(new Node(key, value), p, left);
    }

    /// <summary>Removes a key if present in O(log n) time.</summary>
    /// <param name="key">The key to remove; it must not be null.</param>
    /// <returns>Whether the key was present and removed.</returns>
    public bool Remove(TKey key) {
        Node? z = FindNode(key);
        if (z == null) return false;
        UnlinkNode(z);
        return true;
    }

    /// <summary>Removes the entry at a valid iterator position in amortized O(1) and worst-case O(log n) time without invalidating other iterators.</summary>
    /// <param name="pos">A dereferenceable iterator belonging to this map.</param>
    /// <returns>An iterator to the entry following <paramref name="pos"/>, or <see cref="End"/>.</returns>
    public Iterator Erase(Iterator pos) {
        Node z = pos.node;
        Node next = z.Successor();
        UnlinkNode(z);
        return new Iterator(next);
    }

    /// <summary>Removes all entries in a half-open iterator range in O(k + log n) time, or O(1) time when erasing the entire map.</summary>
    /// <param name="first">The inclusive start of the range; it must belong to this map and precede or equal <paramref name="last"/>.</param>
    /// <param name="last">The exclusive end of the range; it must belong to this map.</param>
    /// <returns><paramref name="last"/>.</returns>
    public Iterator Erase(Iterator first, Iterator last) {
        if (first.node == header.Left && last.node == header) {
            Clear();
            return End;
        }
        while (first != last) first = Erase(first);
        return last;
    }

    /// <summary>Removes all entries in O(1) time.</summary>
    public void Clear() {
        header.Parent = null;
        header.Left = header;
        header.Right = header;
        count = 0;
    }

    /// <summary>Splices all entries from another map whose keys are not already present into this map in O(m log(n + m)) time without allocating nodes.</summary>
    /// <param name="other">The nonnull source map; entries whose keys collide with this map remain in <paramref name="other"/>.</param>
    public void Merge(TreeMap<TKey, TValue> other) {
        if (ReferenceEquals(this, other) || other.count == 0) return;
        if (count == 0 && comparer.Equals(other.comparer)) {
            Node root = other.header.Parent!;
            header.Parent = root;
            root.Parent = header;
            header.Left = other.header.Left;
            header.Right = other.header.Right;
            count = other.count;
            other.Clear();
            return;
        }

        Node cur = other.header.Left!;
        while (cur != other.header) {
            Node next = cur.Successor();
            if (FindInsertPos(cur.Key, out Node p, out bool left) == null) {
                other.UnlinkNode(cur);
                LinkAndFixInsert(cur, p, left);
            }
            cur = next;
        }
    }

    /// <summary>Returns an enumerator over all entries in ascending key order in O(n) total time and O(1) auxiliary space.</summary>
    /// <returns>An enumerator over the map entries.</returns>
    public Enumerator GetEnumerator() => new(header.Left!, header);

    /// <summary>Returns an enumerable view over a half-open iterator range in ascending key order.</summary>
    /// <param name="first">The inclusive start of the range; it must belong to this map and precede or equal <paramref name="last"/>.</param>
    /// <param name="last">The exclusive end of the range; it must belong to this map.</param>
    /// <returns>An enumerable view over the range.</returns>
    public RangeEnumerable Range(Iterator first, Iterator last) => new(first.node, last.node);

    /// <summary>Returns an enumerable view over all entries in descending key order.</summary>
    /// <returns>A descending enumerable view over the map.</returns>
    public ReverseEnumerable Reversed() => new(header);

    TValue IDictionary<TKey, TValue>.this[TKey key] {
        get => At(key);
        set => InsertOrAssign(key, value);
    }

    ICollection<TKey> IDictionary<TKey, TValue>.Keys {
        get {
            List<TKey> res = new(count);
            for (Node p = header.Left!; p != header; p = p.Successor()) res.Add(p.Key);
            return res;
        }
    }

    ICollection<TValue> IDictionary<TKey, TValue>.Values {
        get {
            List<TValue> res = new(count);
            for (Node p = header.Left!; p != header; p = p.Successor()) res.Add(p.Value);
            return res;
        }
    }

    bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

    void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);

    bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item) {
        Node? x = FindNode(item.Key);
        return x != null && EqualityComparer<TValue>.Default.Equals(x.Value, item.Value);
    }

    void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) {
        for (Node p = header.Left!; p != header; p = p.Successor()) {
            array[arrayIndex++] = new KeyValuePair<TKey, TValue>(p.Key, p.Value);
        }
    }

    bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) {
        Node? x = FindNode(item.Key);
        if (x == null || !EqualityComparer<TValue>.Default.Equals(x.Value, item.Value)) return false;
        UnlinkNode(x);
        return true;
    }

    IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() => GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private Node? FindNode(TKey key) {
        Node? x = header.Parent;
        while (x != null) {
            int c = comparer.Compare(key, x.Key);
            if (c < 0) x = x.Left;
            else if (c > 0) x = x.Right;
            else return x;
        }
        return null;
    }

    private Node? FindInsertPos(TKey key, out Node parent, out bool insertLeft) {
        Node? x = header.Parent;
        parent = header;
        insertLeft = true;
        while (x != null) {
            parent = x;
            int c = comparer.Compare(key, x.Key);
            if (c < 0) {
                x = x.Left;
                insertLeft = true;
            } else if (c > 0) {
                x = x.Right;
                insertLeft = false;
            } else {
                return x;
            }
        }
        return null;
    }

    private void RotateLeft(Node x) {
        Node y = x.Right!;
        x.Right = y.Left;
        if (y.Left != null) y.Left.Parent = x;
        Node p = x.Parent!;
        y.Parent = p;
        if (p == header) header.Parent = y;
        else if (x == p.Left) p.Left = y;
        else p.Right = y;
        y.Left = x;
        x.Parent = y;
    }

    private void RotateRight(Node x) {
        Node y = x.Left!;
        x.Left = y.Right;
        if (y.Right != null) y.Right.Parent = x;
        Node p = x.Parent!;
        y.Parent = p;
        if (p == header) header.Parent = y;
        else if (x == p.Right) p.Right = y;
        else p.Left = y;
        y.Right = x;
        x.Parent = y;
    }

    private void LinkAndFixInsert(Node z, Node parent, bool insertLeft) {
        z.Parent = parent;
        z.Left = null;
        z.Right = null;
        z.Color = NodeColor.Red;

        if (parent == header) {
            header.Parent = z;
            header.Left = z;
            header.Right = z;
        } else if (insertLeft) {
            parent.Left = z;
            if (parent == header.Left) header.Left = z;
        } else {
            parent.Right = z;
            if (parent == header.Right) header.Right = z;
        }

        count++;
        InsertFixup(z);
    }

    private void InsertFixup(Node z) {
        while (z.Parent!.Color == NodeColor.Red) {
            Node p = z.Parent!;
            Node g = p.Parent!;
            if (p == g.Left) {
                Node? u = g.Right;
                if (u != null && u.Color == NodeColor.Red) {
                    p.Color = NodeColor.Black;
                    u.Color = NodeColor.Black;
                    g.Color = NodeColor.Red;
                    z = g;
                } else {
                    if (z == p.Right) {
                        z = p;
                        RotateLeft(z);
                        p = z.Parent!;
                        g = p.Parent!;
                    }
                    p.Color = NodeColor.Black;
                    g.Color = NodeColor.Red;
                    RotateRight(g);
                }
            } else {
                Node? u = g.Left;
                if (u != null && u.Color == NodeColor.Red) {
                    p.Color = NodeColor.Black;
                    u.Color = NodeColor.Black;
                    g.Color = NodeColor.Red;
                    z = g;
                } else {
                    if (z == p.Left) {
                        z = p;
                        RotateRight(z);
                        p = z.Parent!;
                        g = p.Parent!;
                    }
                    p.Color = NodeColor.Black;
                    g.Color = NodeColor.Red;
                    RotateLeft(g);
                }
            }
        }
        header.Parent!.Color = NodeColor.Black;
    }

    private void Transplant(Node u, Node? v) {
        Node p = u.Parent!;
        if (p == header) header.Parent = v;
        else if (u == p.Left) p.Left = v;
        else p.Right = v;
        if (v != null) v.Parent = p;
    }

    private void UnlinkNode(Node z) {
        Node y = z;
        NodeColor yOrigColor = y.Color;
        Node? x;
        Node xParent;

        if (z.Left == null) {
            x = z.Right;
            xParent = z.Parent!;
            Transplant(z, z.Right);
        } else if (z.Right == null) {
            x = z.Left;
            xParent = z.Parent!;
            Transplant(z, z.Left);
        } else {
            y = z.Right;
            while (y.Left != null) y = y.Left;
            yOrigColor = y.Color;
            x = y.Right;

            if (y.Parent == z) {
                xParent = y;
            } else {
                xParent = y.Parent!;
                Transplant(y, y.Right);
                y.Right = z.Right;
                y.Right.Parent = y;
            }

            Transplant(z, y);
            y.Left = z.Left;
            y.Left.Parent = y;
            y.Color = z.Color;
        }

        count--;
        if (count == 0) {
            header.Parent = null;
            header.Left = header;
            header.Right = header;
            return;
        }

        if (header.Left == z) {
            if (x != null) {
                Node m = x;
                while (m.Left != null) m = m.Left;
                header.Left = m;
            } else {
                header.Left = xParent;
            }
        }
        if (header.Right == z) {
            if (x != null) {
                Node m = x;
                while (m.Right != null) m = m.Right;
                header.Right = m;
            } else {
                header.Right = xParent;
            }
        }
        if (yOrigColor == NodeColor.Black) DeleteFixup(x, xParent);
    }

    private void DeleteFixup(Node? x, Node xParent) {
        while (x != header.Parent && (x == null || x.Color == NodeColor.Black)) {
            if (x == xParent.Left) {
                Node w = xParent.Right!;
                if (w.Color == NodeColor.Red) {
                    w.Color = NodeColor.Black;
                    xParent.Color = NodeColor.Red;
                    RotateLeft(xParent);
                    w = xParent.Right!;
                }
                if ((w.Left == null || w.Left.Color == NodeColor.Black) &&
                    (w.Right == null || w.Right.Color == NodeColor.Black)) {
                    w.Color = NodeColor.Red;
                    x = xParent;
                    xParent = x.Parent!;
                } else {
                    if (w.Right == null || w.Right.Color == NodeColor.Black) {
                        w.Left!.Color = NodeColor.Black;
                        w.Color = NodeColor.Red;
                        RotateRight(w);
                        w = xParent.Right!;
                    }
                    w.Color = xParent.Color;
                    xParent.Color = NodeColor.Black;
                    w.Right!.Color = NodeColor.Black;
                    RotateLeft(xParent);
                    break;
                }
            } else {
                Node w = xParent.Left!;
                if (w.Color == NodeColor.Red) {
                    w.Color = NodeColor.Black;
                    xParent.Color = NodeColor.Red;
                    RotateRight(xParent);
                    w = xParent.Left!;
                }
                if ((w.Right == null || w.Right.Color == NodeColor.Black) &&
                    (w.Left == null || w.Left.Color == NodeColor.Black)) {
                    w.Color = NodeColor.Red;
                    x = xParent;
                    xParent = x.Parent!;
                } else {
                    if (w.Left == null || w.Left.Color == NodeColor.Black) {
                        w.Right!.Color = NodeColor.Black;
                        w.Color = NodeColor.Red;
                        RotateLeft(w);
                        w = xParent.Left!;
                    }
                    w.Color = xParent.Color;
                    xParent.Color = NodeColor.Black;
                    w.Left!.Color = NodeColor.Black;
                    RotateRight(xParent);
                    break;
                }
            }
        }
        if (x != null) x.Color = NodeColor.Black;
    }
}
