namespace SushiAirportManager.Core.Common;

public readonly record struct Money(long Cents) : IComparable<Money>
{
    private const int BasisPointsPerWhole = 10_000;

    public static Money Zero => new(0);

    public static Money FromUnits(long units) => new(checked(units * 100));

    public static Money Sum(IEnumerable<Money> amounts) => new(amounts.Sum(amount => amount.Cents));

    public int CompareTo(Money other) => Cents.CompareTo(other.Cents);

    public Money Plus(Money other) => new(checked(Cents + other.Cents));

    public Money Times(int count) => new(checked(Cents * count));

    public Money Minus(Money other) => new(checked(Cents - other.Cents));

    public Money Negated() => new(checked(-Cents));

    public Money DividedBy(int parts)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(parts, 1);

        return new Money(Cents / parts);
    }

    public Money Share(int basisPoints) => new(checked(Cents * basisPoints) / BasisPointsPerWhole);

    public static bool operator <(Money left, Money right) => left.CompareTo(right) < 0;

    public static bool operator >(Money left, Money right) => left.CompareTo(right) > 0;

    public static bool operator <=(Money left, Money right) => left.CompareTo(right) <= 0;

    public static bool operator >=(Money left, Money right) => left.CompareTo(right) >= 0;
}
