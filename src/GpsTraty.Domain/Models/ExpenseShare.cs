namespace GpsTraty.Domain.Models;

public record ExpenseShare
{
    public string ParticipantId { get; }
    public decimal ShareAmount { get; }

    public ExpenseShare(string participantId, decimal shareAmount)
    {
        ParticipantId = participantId ?? throw new ArgumentNullException(nameof(participantId));
        ShareAmount = shareAmount;
    }
};