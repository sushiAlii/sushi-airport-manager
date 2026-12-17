namespace SushiAirportManager.Core.Finance;

public static class TransactionKinds
{
    public static bool IsCredit(TransactionKind kind) =>
        kind switch
        {
            TransactionKind.LandingFee or TransactionKind.PassengerFees or TransactionKind.LoanReceived => true,
            TransactionKind.RunningCost or TransactionKind.MovementCost or TransactionKind.LoanInstalment or TransactionKind.Construction => false,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown transaction kind."),
        };
}
