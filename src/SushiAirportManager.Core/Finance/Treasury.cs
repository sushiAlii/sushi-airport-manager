using SushiAirportManager.Core.Common;
using SushiAirportManager.Core.Flights;
using SushiAirportManager.Core.Time;

namespace SushiAirportManager.Core.Finance;

public sealed class Treasury
{
    private readonly FinanceRules _rules;
    private readonly List<Transaction> _transactions = [];
    private readonly List<Loan> _loans = [];

    public Treasury(FinanceRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        RequireUsable(rules);

        _rules = rules;
        Balance = rules.StartingFunds;
    }

    public Money Balance { get; private set; }

    public IReadOnlyList<Transaction> Transactions => _transactions;

    public IReadOnlyList<Loan> Loans => _loans;

    public int DeficitDays { get; private set; }

    public bool RescueUsed { get; private set; }

    public bool IsBankrupt { get; private set; }

    public void Earn(TransactionKind kind, Money amount, SimulationTime at, FlightId? flight = null)
    {
        RequireKind(kind, credit: true);
        RequireNotNegative(amount);

        Record(new Transaction(at, kind, amount, flight));
    }

    public void Spend(TransactionKind kind, Money amount, SimulationTime at, FlightId? flight = null)
    {
        RequireKind(kind, credit: false);
        RequireNotNegative(amount);

        Record(new Transaction(at, kind, amount.Negated(), flight));
    }

    public LoanIssue? CanTake(LoanTier tier)
    {
        if (IsBankrupt)
        {
            return new AirportBankrupt();
        }

        if (!_rules.Offers(tier))
        {
            return new LoanNotOffered(tier);
        }

        if (tier == LoanTier.Emergency && (RescueUsed || Balance >= Money.Zero))
        {
            return new RescueNotAvailable();
        }

        return _loans.Exists(loan => loan.Tier == tier) ? new LoanAlreadyActive(tier) : null;
    }

    public CashPosition Position() =>
        new(Balance, [.. _loans], DeficitDays, _rules.GraceDays, CanTake(LoanTier.Emergency) is null, IsBankrupt);

    public Result<Loan, LoanIssue> TakeLoan(LoanTier tier, SimulationTime at)
    {
        if (CanTake(tier) is { } issue)
        {
            return Result<Loan, LoanIssue>.Failure(issue);
        }

        var offer = _rules.OfferFor(tier);
        var loan = new Loan(tier, offer.TotalRepayment, offer.Days);

        Record(new Transaction(at, TransactionKind.LoanReceived, offer.Principal, null));
        _loans.Add(loan);
        _loans.Sort(static (first, second) => first.Tier.CompareTo(second.Tier));

        if (tier == LoanTier.Emergency)
        {
            RescueUsed = true;
            DeficitDays = 0;
        }

        return Result<Loan, LoanIssue>.Success(loan);
    }

    public void SettleDay(SimulationTime at)
    {
        if (IsBankrupt)
        {
            return;
        }

        PayInstalments(at);

        DeficitDays = Balance < Money.Zero ? DeficitDays + 1 : 0;

        if (DeficitDays >= _rules.GraceDays)
        {
            IsBankrupt = true;
        }
    }

    private static void RequireUsable(FinanceRules rules)
    {
        var menuTiers = rules.Menu.Select(offer => offer.Tier).ToList();

        if (rules.GraceDays < 1)
        {
            throw new ArgumentException("The grace window must be at least a day.", nameof(rules));
        }

        if (rules.Rescue.Tier != LoanTier.Emergency)
        {
            throw new ArgumentException("The rescue offer must be an emergency loan.", nameof(rules));
        }

        if (menuTiers.Contains(LoanTier.Emergency) || menuTiers.Distinct().Count() != menuTiers.Count)
        {
            throw new ArgumentException("The menu holds each ordinary tier at most once and no emergency loan.", nameof(rules));
        }
    }

    private static void RequireKind(TransactionKind kind, bool credit)
    {
        if (TransactionKinds.IsCredit(kind) != credit)
        {
            throw new ArgumentException(
                credit ? "Only an income kind can be earned." : "Only a cost kind can be spent.",
                nameof(kind));
        }
    }

    private static void RequireNotNegative(Money amount) =>
        ArgumentOutOfRangeException.ThrowIfLessThan(amount.Cents, 0, nameof(amount));

    private void PayInstalments(SimulationTime at)
    {
        var running = new List<Loan>(_loans.Count);

        foreach (var loan in _loans)
        {
            Record(new Transaction(at, TransactionKind.LoanInstalment, loan.NextInstalment.Negated(), null));

            var after = loan.AfterInstalment();

            if (!after.IsRepaid)
            {
                running.Add(after);
            }
        }

        _loans.Clear();
        _loans.AddRange(running);
    }

    private void Record(Transaction transaction)
    {
        Balance = Balance.Plus(transaction.Amount);
        _transactions.Add(transaction);
    }
}
