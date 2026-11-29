namespace GpsTraty.Domain.Models;

public record ParticipantProfile
{
    public string ParticipantId { get; }
    public SettlementMode SettlementMode { get; }
    public string? PhoneE164 { get; }
    public string? BankName { get; }
    public bool ConsentGiven { get; }

    public ParticipantProfile(string participantId, SettlementMode settlementMode, string? phoneE164, string? bankName, bool consentGiven)
    {
        ParticipantId = participantId ?? throw new ArgumentNullException(nameof(participantId));
        SettlementMode = settlementMode;
        PhoneE164 = phoneE164;
        BankName = bankName;
        ConsentGiven = consentGiven;
    }
};