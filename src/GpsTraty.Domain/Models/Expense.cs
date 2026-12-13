using System.Collections.ObjectModel;

namespace GpsTraty.Domain.Models;

public record Expense
{
    public string Id { get; }
    public string PayerParticipantId { get; }
    public string Title { get; }
    public decimal Amount { get; }
    public Currency Currency { get; }
    public DateOnly Date { get; }
    public IReadOnlyList<ExpenseShare> Shares { get; }

    public Expense(string id, string payerParticipantId, string title, decimal amount, Currency currency, DateOnly date, IReadOnlyList<ExpenseShare> shares)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        PayerParticipantId = payerParticipantId ?? throw new ArgumentNullException(nameof(payerParticipantId));
        Title = title ?? throw new ArgumentNullException(nameof(title));
        Amount = amount;
        Currency = currency;
        Date = date;
        Shares = new ReadOnlyCollection<ExpenseShare>(
            (shares ?? throw new ArgumentNullException(nameof(shares))).ToArray());
    }
};