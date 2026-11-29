using System.Collections.Generic;
using GpsTraty.Domain.Models;

namespace GpsTraty.Domain.Services;

public sealed class SettlementService
{
    public SettlementSummary Calculate(
        IReadOnlyList<Participant> participants,
        IReadOnlyList<Expense> expenses,
        string viewerParticipantId)
    {
        throw new NotImplementedException();
    }
}