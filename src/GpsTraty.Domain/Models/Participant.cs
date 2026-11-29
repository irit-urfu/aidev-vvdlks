namespace GpsTraty.Domain.Models;

public record Participant
{
    public string Id { get; }
    public string DisplayName { get; }
    public ParticipantKind Kind { get; }
    public ParticipantProfile? Profile { get; }

    public Participant(string id, string displayName, ParticipantKind kind, ParticipantProfile? profile)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
        Kind = kind;
        Profile = profile;
    }
};