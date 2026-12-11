using System.Numerics;

namespace FireFly;

/// <summary>Defines a multiplicative arithmetic function over T by its values on primes and prime powers.</summary>
public interface IMultiplicativeFunc<T>
    where T : IMultiplyOperators<T, T, T>, IMultiplicativeIdentity<T, T> {
    /// <summary>Computes the function value at a prime number.</summary>
    /// <param name="p">The prime number.</param>
    /// <returns>The value of the function at <paramref name="p"/>.</returns>
    T AtPrime(int p);

    /// <summary>Computes the function value at a prime power with exponent at least two.</summary>
    /// <param name="p">The prime base.</param>
    /// <param name="exp">The exponent, at least two.</param>
    /// <param name="pk">The prime power equal to <paramref name="p"/> raised to <paramref name="exp"/>.</param>
    /// <param name="prev">The function value at <paramref name="p"/> raised to <paramref name="exp"/> minus one.</param>
    /// <returns>The value of the function at <paramref name="pk"/>.</returns>
    T AtPrimePower(int p, int exp, int pk, T prev);
}
