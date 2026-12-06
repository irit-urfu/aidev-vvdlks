namespace GpsTraty.Domain.Models;

public record TransferItem
{
    public string DebtorParticipantId { get; }
    public string DebtorName { get; }
    public string CreditorParticipantId { get; }
    public string CreditorName { get; }
    public decimal Amount { get; }
    public Currency Currency { get; }
    public SettlementMode SettlementMode { get; }
    public string? RecipientPhoneE164 { get; }
    public string? RecipientBankName { get; }

    public TransferItem(string debtorParticipantId, string debtorName, string creditorParticipantId, string creditorName, decimal amount, Currency currency, SettlementMode settlementMode, string? recipientPhoneE164, string? recipientBankName)
    {
        DebtorParticipantId = debtorParticipantId ?? throw new ArgumentNullException(nameof(debtorParticipantId));
        DebtorName = debtorName ?? throw new ArgumentNullException(nameof(debtorName));
        CreditorParticipantId = creditorParticipantId ?? throw new ArgumentNullException(nameof(creditorParticipantId));
        CreditorName = creditorName ?? throw new ArgumentNullException(nameof(creditorName));
        Amount = amount;
        Currency = currency;
        SettlementMode = settlementMode;
        RecipientPhoneE164 = recipientPhoneE164;
        RecipientBankName = recipientBankName;
    }
};