using GpsTraty.Domain.Models;

namespace GpsTraty.Domain.Services;

public sealed class ExpenseService
{
    public Trip SaveEqualSplit(
        Trip trip,
        string expenseId,
        string payerParticipantId,
        string title,
        decimal amount,
        Currency currency,
        IReadOnlyList<string> participantIds,
        Participant? inlineParticipant = null)
    {
        return trip;
    }

    public Trip SaveManualSplit(
        Trip trip,
        string expenseId,
        string payerParticipantId,
        string title,
        decimal amount,
        Currency currency,
        IReadOnlyList<ExpenseShare> shares,
        Participant? inlineParticipant = null)
    {
        return trip;
    }
}
