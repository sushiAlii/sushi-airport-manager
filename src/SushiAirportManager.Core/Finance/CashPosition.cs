using SushiAirportManager.Core.Common;

namespace SushiAirportManager.Core.Finance;

public sealed record CashPosition(
    Money Balance,
    IReadOnlyList<Loan> Loans,
    int DeficitDays,
    int GraceDays,
    bool RescueAvailable,
    bool IsBankrupt);
