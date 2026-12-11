using AtCoder;

namespace FireFly;

/// <summary>Provides modular multiplicative-function extensions for <see cref="LinearSieve"/>.</summary>
public static class LinearSieveExtensions {
    private readonly struct SigmaFunc<T>(ulong k) : IMultiplicativeFunc<T> where T : IModInt<T> {
        public T AtPrime(int p) => T.One + T.CreateChecked(p).Pow(k);

        public T AtPrimePower(int p, int exp, int pk, T prev) => prev * T.CreateChecked(p).Pow(k) + T.One;
    }

    /// <summary>Computes the modular k-th divisor-power sum function for integers in [0, <see cref="LinearSieve.Max"/>] in O(n + (n / log n) log(k + 1)) time, with element zero equal to zero.</summary>
    /// <param name="sieve">The linear sieve defining the upper bound.</param>
    /// <param name="k">The nonnegative exponent.</param>
    /// <returns>An array of length <see cref="LinearSieve.Max"/> plus one whose element i is the sum of the k-th powers of the positive divisors of i modulo the modulus of T for i at least one.</returns>
    public static T[] Sigma<T>(this LinearSieve sieve, long k) where T : IModInt<T> =>
        sieve.Eval<T, SigmaFunc<T>>(new((ulong)k));
}
