namespace GpsTraty.Domain.Models;

public record SettlementSummary
{
    public string ViewerParticipantId { get; }
    public CurrencySettlement Rub { get; }
    public CurrencySettlement Usd { get; }

    public SettlementSummary(string viewerParticipantId, CurrencySettlement rub, CurrencySettlement usd)
    {
        ViewerParticipantId = viewerParticipantId ?? throw new ArgumentNullException(nameof(viewerParticipantId));
        Rub = rub ?? throw new ArgumentNullException(nameof(rub));
        Usd = usd ?? throw new ArgumentNullException(nameof(usd));
    }
};