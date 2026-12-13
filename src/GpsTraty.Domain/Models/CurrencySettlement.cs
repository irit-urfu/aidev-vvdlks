using System.Collections.ObjectModel;

namespace GpsTraty.Domain.Models;

public record CurrencySettlement
{
    public Currency Currency { get; }
    public decimal ViewerNetBalance { get; }
    public IReadOnlyDictionary<string, decimal> NetBalancesByParticipant { get; }
    public IReadOnlyList<TransferItem> Transfers { get; }

    public CurrencySettlement(Currency currency, decimal viewerNetBalance, IReadOnlyDictionary<string, decimal> netBalancesByParticipant, IReadOnlyList<TransferItem> transfers)
    {
        Currency = currency;
        ViewerNetBalance = viewerNetBalance;
        NetBalancesByParticipant = netBalancesByParticipant ?? throw new ArgumentNullException(nameof(netBalancesByParticipant));
        Transfers = transfers ?? throw new ArgumentNullException(nameof(transfers));
    }
};