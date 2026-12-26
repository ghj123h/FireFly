using System;
using System.Collections.Generic;
using System.Numerics;

namespace FireFly;

/// <summary>Precomputes primes and smallest prime factors through an upper bound in linear time, and evaluates multiplicative functions over the same range.</summary>
public class LinearSieve {
    private readonly int[] spf;
    private readonly int[] primes;

    private readonly struct DivisorSumFunc : IMultiplicativeFunc<long> {
        public long AtPrime(int p) => 1L + p;

        public long AtPrimePower(int p, int exp, int pk, long prev) => prev * p + 1L;
    }

    /// <summary>Gets the inclusive upper bound covered by this sieve.</summary>
    public int Max => spf.Length - 1;

    /// <summary>Gets all prime numbers not exceeding <see cref="Max"/> in ascending order.</summary>
    public ReadOnlySpan<int> Primes => primes;

    /// <summary>Gets the smallest prime factor table of length <see cref="Max"/> plus one, where elements zero and one are zero.</summary>
    public ReadOnlySpan<int> Spf => spf;

    /// <summary>Builds a linear sieve for integers in [0, <paramref name="n"/>] in O(n) time and O(n) space.</summary>
    /// <param name="n">The nonnegative inclusive upper bound.</param>
    public LinearSieve(int n) {
        spf = new int[n + 1];
        List<int> ps = [];
        for (int i = 2; i <= n; ++i) {
            if (spf[i] == 0) {
                spf[i] = i;
                ps.Add(i);
            }
            int si = spf[i];
            for (int j = 0; j < ps.Count; ++j) {
                int p = ps[j];
                if (p > si || (long)i * p > n) break;
                spf[i * p] = p;
            }
        }
        primes = ps.ToArray();
    }

    /// <summary>Determines whether an integer is prime.</summary>
    /// <param name="x">The integer to test, in [0, <see cref="Max"/>].</param>
    /// <returns>True if <paramref name="x"/> is prime; otherwise false.</returns>
    public bool IsPrime(int x) => x >= 2 && spf[x] == x;

    /// <summary>Evaluates a multiplicative function for integers in [0, <see cref="Max"/>] in O(n) operations plus calls to the function on primes and prime powers, with element zero left as default.</summary>
    /// <param name="func">The multiplicative function instance; defaults to a zero-initialized value for stateless functions.</param>
    /// <returns>An array of length <see cref="Max"/> plus one whose element i is the function value at i for i at least one.</returns>
    public T[] Eval<T, TFunc>(TFunc func = default)
        where T : IMultiplyOperators<T, T, T>, IMultiplicativeIdentity<T, T>
        where TFunc : struct, IMultiplicativeFunc<T> {
        int[] spf = this.spf;
        int n = spf.Length - 1;
        T[] f = new T[n + 1];
        if (n == 0) return f;
        f[1] = T.MultiplicativeIdentity;
        for (int i = 2; i <= n; ++i) {
            int p = spf[i];
            if (p == i) {
                f[i] = func.AtPrime(p);
                continue;
            }
            int m = i / p;
            if (spf[m] != p) {
                f[i] = f[p] * f[m];
            } else {
                int pk = p * p, r = m / p, k = 2;
                while (spf[r] == p) {
                    pk *= p;
                    r /= p;
                    ++k;
                }
                f[i] = r == 1 ? func.AtPrimePower(p, k, pk, f[m]) : f[pk] * f[r];
            }
        }
        return f;
    }

    /// <summary>Computes Euler's totient function for integers in [0, <see cref="Max"/>] in O(n) time, with element zero equal to zero.</summary>
    /// <returns>An array of length <see cref="Max"/> plus one whose element i is phi(i) for i at least one.</returns>
    public int[] Phi() {
        int[] spf = this.spf;
        int n = spf.Length - 1;
        int[] f = new int[n + 1];
        if (n == 0) return f;
        f[1] = 1;
        for (int i = 2; i <= n; ++i) {
            int p = spf[i];
            if (p == i) {
                f[i] = p - 1;
            } else {
                int m = i / p;
                f[i] = spf[m] == p ? f[m] * p : f[m] * (p - 1);
            }
        }
        return f;
    }

    /// <summary>Computes the Mobius function for integers in [0, <see cref="Max"/>] in O(n) time, with element zero equal to zero.</summary>
    /// <returns>An array of length <see cref="Max"/> plus one whose element i is mu(i) for i at least one.</returns>
    public int[] Mu() {
        int[] spf = this.spf;
        int n = spf.Length - 1;
        int[] f = new int[n + 1];
        if (n == 0) return f;
        f[1] = 1;
        for (int i = 2; i <= n; ++i) {
            int p = spf[i];
            if (p == i) {
                f[i] = -1;
            } else {
                int m = i / p;
                f[i] = spf[m] == p ? 0 : -f[m];
            }
        }
        return f;
    }

    /// <summary>Computes the divisor count function for integers in [0, <see cref="Max"/>] in O(n) time, with element zero equal to zero.</summary>
    /// <returns>An array of length <see cref="Max"/> plus one whose element i is the number of positive divisors of i for i at least one.</returns>
    public int[] DivisorCount() {
        int[] spf = this.spf;
        int n = spf.Length - 1;
        int[] d = new int[n + 1];
        if (n == 0) return d;
        byte[] c = new byte[n + 1];
        d[1] = 1;
        for (int i = 2; i <= n; ++i) {
            int p = spf[i];
            if (p == i) {
                d[i] = 2;
                c[i] = 2;
            } else {
                int m = i / p;
                if (spf[m] != p) {
                    d[i] = d[m] << 1;
                    c[i] = 2;
                } else {
                    int cm = c[m];
                    c[i] = (byte)(cm + 1);
                    d[i] = d[m] / cm * (cm + 1);
                }
            }
        }
        return d;
    }

    /// <summary>Computes the sum of positive divisors for integers in [0, <see cref="Max"/>] in O(n) time, with element zero equal to zero.</summary>
    /// <returns>An array of length <see cref="Max"/> plus one whose element i is the sum of positive divisors of i for i at least one.</returns>
    public long[] DivisorSum() => Eval<long, DivisorSumFunc>();
}
