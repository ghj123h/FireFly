using System.Collections.Generic;
using AtCoder;
using Xunit;
using Z = AtCoder.StaticModInt<AtCoder.Mod998244353>;

namespace FireFly.Tests;

public class LinearSieveTests {
    private readonly struct SmallModId : IDynamicModIntId { }

    private readonly struct XorPrimePowerFunc : IMultiplicativeFunc<long> {
        public long AtPrime(int p) => p ^ 1L;

        public long AtPrimePower(int p, int exp, int pk, long prev) => pk ^ (long)exp;
    }

    private readonly struct ParamFunc(Z c) : IMultiplicativeFunc<Z> {
        public Z AtPrime(int p) => c + p;

        public Z AtPrimePower(int p, int exp, int pk, Z prev) => prev * c + pk;
    }

    private readonly struct RecordingFunc(List<(int P, int Exp, int Pk, long Prev)> calls) : IMultiplicativeFunc<long> {
        public long AtPrime(int p) => p + 1L;

        public long AtPrimePower(int p, int exp, int pk, long prev) {
            calls.Add((p, exp, pk, prev));
            return prev * p + exp;
        }
    }

    [Fact]
    public void SmallBoundsHandleZeroOneAndTwo() {
        LinearSieve s0 = new(0);
        Assert.Equal(0, s0.Max);
        Assert.Empty(s0.Primes.ToArray());
        Assert.Equal([0], s0.Spf.ToArray());
        Assert.False(s0.IsPrime(0));
        Assert.Equal([0], s0.Phi());
        Assert.Equal([0], s0.Mu());
        Assert.Equal([0], s0.DivisorCount());
        Assert.Equal([0L], s0.DivisorSum());
        Assert.Equal([(Z)0], s0.Sigma<Z>(3));

        LinearSieve s1 = new(1);
        Assert.Equal(1, s1.Max);
        Assert.Empty(s1.Primes.ToArray());
        Assert.Equal([0, 0], s1.Spf.ToArray());
        Assert.False(s1.IsPrime(0));
        Assert.False(s1.IsPrime(1));
        Assert.Equal([0, 1], s1.Phi());
        Assert.Equal([0, 1], s1.Mu());
        Assert.Equal([0, 1], s1.DivisorCount());
        Assert.Equal([0L, 1L], s1.DivisorSum());
        Assert.Equal([(Z)0, (Z)1], s1.Sigma<Z>(3));

        LinearSieve s2 = new(2);
        Assert.Equal(2, s2.Max);
        Assert.Equal([2], s2.Primes.ToArray());
        Assert.Equal([0, 0, 2], s2.Spf.ToArray());
        Assert.True(s2.IsPrime(2));
        Assert.Equal([0, 1, 1], s2.Phi());
        Assert.Equal([0, 1, -1], s2.Mu());
        Assert.Equal([0, 1, 2], s2.DivisorCount());
        Assert.Equal([0L, 1L, 3L], s2.DivisorSum());
        Assert.Equal([(Z)0, (Z)1, (Z)9], s2.Sigma<Z>(3));
    }

    [Fact]
    public void PrimesSpfAndBuiltInFunctionsMatchNaive() {
        const int n = 2000;
        LinearSieve sieve = new(n);
        int[] phi = sieve.Phi();
        int[] mu = sieve.Mu();
        int[] d = sieve.DivisorCount();
        long[] sigma1 = sieve.DivisorSum();

        List<int> expectedPrimes = [];
        Assert.Equal(0, sieve.Spf[0]);
        Assert.Equal(0, sieve.Spf[1]);
        Assert.Equal(0, phi[0]);
        Assert.Equal(0, mu[0]);
        Assert.Equal(0, d[0]);
        Assert.Equal(0L, sigma1[0]);

        for (int x = 1; x <= n; ++x) {
            int spf = NaiveSpf(x);
            Assert.Equal(spf, sieve.Spf[x]);
            bool prime = x >= 2 && spf == x;
            Assert.Equal(prime, sieve.IsPrime(x));
            if (prime) expectedPrimes.Add(x);

            Assert.Equal(NaivePhi(x), phi[x]);
            Assert.Equal(NaiveMu(x), mu[x]);
            Assert.Equal(NaiveDivisorCount(x), d[x]);
            Assert.Equal(NaiveDivisorSum(x), sigma1[x]);
        }

        Assert.Equal(expectedPrimes, sieve.Primes.ToArray());

        for (int x = 1; x <= 300; ++x) {
            int sumPhi = 0, sumMu = 0;
            for (int div = 1; div * div <= x; ++div) {
                if (x % div != 0) continue;
                sumPhi += phi[div];
                sumMu += mu[div];
                if (div * div != x) {
                    sumPhi += phi[x / div];
                    sumMu += mu[x / div];
                }
            }
            Assert.Equal(x, sumPhi);
            Assert.Equal(x == 1 ? 1 : 0, sumMu);
        }
    }

    [Fact]
    public void PrimeCountMatchesKnownValue() {
        LinearSieve sieve = new(100_000);
        Assert.Equal(9592, sieve.Primes.Length);
        Assert.Equal(99991, sieve.Primes[^1]);
    }

    [Fact]
    public void EvalSupportsStatelessAndStatefulMultiplicativeFunctions() {
        const int n = 600;
        LinearSieve sieve = new(n);

        long[] xorValues = sieve.Eval<long, XorPrimePowerFunc>();
        Assert.Equal(0L, xorValues[0]);
        Assert.Equal(1L, xorValues[1]);
        for (int x = 2; x <= n; ++x) {
            long expected = 1;
            int tmp = x;
            for (int p = 2; p * p <= tmp; ++p) {
                if (tmp % p != 0) continue;
                int exp = 0, pk = 1;
                while (tmp % p == 0) {
                    tmp /= p;
                    pk *= p;
                    ++exp;
                }
                expected *= pk ^ (long)exp;
            }
            if (tmp > 1) expected *= tmp ^ 1L;
            Assert.Equal(expected, xorValues[x]);
        }

        Z c = 17;
        Z[] paramValues = sieve.Eval<Z, ParamFunc>(new(c));
        Assert.Equal((Z)0, paramValues[0]);
        Assert.Equal((Z)1, paramValues[1]);
        for (int x = 2; x <= n; ++x) {
            Z expected = 1;
            int tmp = x;
            for (int p = 2; p * p <= tmp; ++p) {
                if (tmp % p != 0) continue;
                Z cur = c + p;
                int pk = p;
                tmp /= p;
                while (tmp % p == 0) {
                    tmp /= p;
                    pk *= p;
                    cur = cur * c + pk;
                }
                expected *= cur;
            }
            if (tmp > 1) expected *= c + tmp;
            Assert.Equal(expected, paramValues[x]);
        }
    }

    [Fact]
    public void EvalPassesExactPrimePowerArguments() {
        LinearSieve sieve = new(100);
        List<(int P, int Exp, int Pk, long Prev)> calls = [];
        long[] res = sieve.Eval<long, RecordingFunc>(new(calls));

        Assert.Contains((2, 2, 4, res[2]), calls);
        Assert.Contains((2, 3, 8, res[4]), calls);
        Assert.Contains((2, 6, 64, res[32]), calls);
        Assert.Contains((3, 2, 9, res[3]), calls);
        Assert.Contains((3, 4, 81, res[27]), calls);
        Assert.Contains((5, 2, 25, res[5]), calls);
        Assert.Contains((7, 2, 49, res[7]), calls);
        Assert.Equal(10, calls.Count);
        Assert.Equal(res[8] * res[9], res[72]);
    }

    [Fact]
    public void SigmaMatchesNaiveForStaticAndSmallDynamicMod() {
        const int n = 300;
        LinearSieve sieve = new(n);
        int[] d = sieve.DivisorCount();
        long[] s1 = sieve.DivisorSum();

        Z[] sig0 = sieve.Sigma<Z>(0);
        Z[] sig1 = sieve.Sigma<Z>(1);
        Z[] sig2 = sieve.Sigma<Z>(2);
        Z[] sigBig = sieve.Sigma<Z>(1_000_000_000_000_000_000L);

        Assert.Equal((Z)0, sig0[0]);
        Assert.Equal((Z)0, sigBig[0]);
        for (int x = 1; x <= n; ++x) {
            Assert.Equal((Z)d[x], sig0[x]);
            Assert.Equal((Z)s1[x], sig1[x]);
            Assert.Equal(NaiveSigma<Z>(x, 2), sig2[x]);
            Assert.Equal(NaiveSigma<Z>(x, 1_000_000_000_000_000_000L), sigBig[x]);
        }

        DynamicModInt<SmallModId>.Mod = 7;
        foreach (long k in new[] { 0L, 1L, 2L, 5L }) {
            DynamicModInt<SmallModId>[] actual = sieve.Sigma<DynamicModInt<SmallModId>>(k);
            Assert.Equal(DynamicModInt<SmallModId>.Zero, actual[0]);
            for (int x = 1; x <= n; ++x) {
                Assert.Equal(NaiveSigma<DynamicModInt<SmallModId>>(x, k), actual[x]);
            }
        }
    }

    private static int NaiveSpf(int x) {
        if (x < 2) return 0;
        for (int d = 2; d * d <= x; ++d) {
            if (x % d == 0) return d;
        }
        return x;
    }

    private static int NaivePhi(int x) {
        int res = x, tmp = x;
        for (int p = 2; p * p <= tmp; ++p) {
            if (tmp % p != 0) continue;
            while (tmp % p == 0) tmp /= p;
            res = res / p * (p - 1);
        }
        if (tmp > 1) res = res / tmp * (tmp - 1);
        return res;
    }

    private static int NaiveMu(int x) {
        int mu = 1, tmp = x;
        for (int p = 2; p * p <= tmp; ++p) {
            if (tmp % p != 0) continue;
            tmp /= p;
            if (tmp % p == 0) return 0;
            mu = -mu;
        }
        if (tmp > 1) mu = -mu;
        return mu;
    }

    private static int NaiveDivisorCount(int x) {
        int cnt = 0;
        for (int d = 1; d * d <= x; ++d) {
            if (x % d != 0) continue;
            ++cnt;
            if (d * d != x) ++cnt;
        }
        return cnt;
    }

    private static long NaiveDivisorSum(int x) {
        long sum = 0;
        for (int d = 1; d * d <= x; ++d) {
            if (x % d != 0) continue;
            sum += d;
            if (d * d != x) sum += x / d;
        }
        return sum;
    }

    private static T NaiveSigma<T>(int x, long k) where T : IModInt<T> {
        T sum = T.Zero;
        ulong uk = (ulong)k;
        for (int d = 1; d * d <= x; ++d) {
            if (x % d != 0) continue;
            sum += T.CreateChecked(d).Pow(uk);
            if (d * d != x) sum += T.CreateChecked(x / d).Pow(uk);
        }
        return sum;
    }
}
