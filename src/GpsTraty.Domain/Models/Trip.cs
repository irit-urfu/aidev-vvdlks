namespace GpsTraty.Domain.Models;

public sealed record Trip
{
    public string Id { get; }
    public string Title { get; }
    public string AdministratorParticipantId { get; }
    public IReadOnlyList<Participant> Participants { get; }
    public IReadOnlyList<Expense> Expenses { get; }

    public Trip(
        string id,
        string title,
        string administratorParticipantId,
        IReadOnlyList<Participant> participants,
        IReadOnlyList<Expense> expenses)
    {
        Id = id;
        Title = title;
        AdministratorParticipantId = administratorParticipantId;
        Participants = Array.AsReadOnly(participants.ToArray());
        Expenses = Array.AsReadOnly(expenses.ToArray());
    }
}
