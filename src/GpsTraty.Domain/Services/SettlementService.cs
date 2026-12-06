using System;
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
        ValidateInput(participants, expenses, viewerParticipantId, out var participantsById);

        var rubBalances = new Dictionary<string, decimal>();
        var usdBalances = new Dictionary<string, decimal>();

        foreach (var p in participants)
        {
            rubBalances[p.Id] = 0m;
            usdBalances[p.Id] = 0m;
        }

        foreach (var expense in expenses)
        {
            var target = expense.Currency == Currency.RUB ? rubBalances : usdBalances;
            target[expense.PayerParticipantId] += expense.Amount;

            foreach (var share in expense.Shares)
            {
                target[share.ParticipantId] -= share.ShareAmount;
            }
        }

        var rubTransfers = CalculateCurrencyTransfers(
            rubBalances, participantsById, Currency.RUB, viewerParticipantId);
        var usdTransfers = CalculateCurrencyTransfers(
            usdBalances, participantsById, Currency.USD, viewerParticipantId);

        rubBalances.TryGetValue(viewerParticipantId, out var viewerRubBalance);
        usdBalances.TryGetValue(viewerParticipantId, out var viewerUsdBalance);

        return new SettlementSummary(
            viewerParticipantId,
            new CurrencySettlement(Currency.RUB, viewerRubBalance, rubBalances, rubTransfers),
            new CurrencySettlement(Currency.USD, viewerUsdBalance, usdBalances, usdTransfers));
    }

    private void ValidateInput(
        IReadOnlyList<Participant> participants,
        IReadOnlyList<Expense> expenses,
        string viewerParticipantId,
        out Dictionary<string, Participant> participantsById)
    {
        if (participants == null)
            throw new ArgumentNullException(nameof(participants));
        if (expenses == null)
            throw new ArgumentNullException(nameof(expenses));
        if (viewerParticipantId == null)
            throw new ArgumentNullException(nameof(viewerParticipantId));

        if (participants.Count == 0)
            throw new ArgumentException(
                "Список участников пуст или содержит повторяющиеся идентификаторы.");

        var seenIds = new HashSet<string>();
        participantsById = new Dictionary<string, Participant>(participants.Count);
        foreach (var p in participants)
        {
            if (!seenIds.Add(p.Id))
                throw new ArgumentException(
                    "Список участников пуст или содержит повторяющиеся идентификаторы.");
            participantsById[p.Id] = p;
        }

        var viewerFound = false;
        foreach (var id in seenIds)
        {
            if (id == viewerParticipantId)
            {
                viewerFound = true;
                break;
            }
        }
        if (!viewerFound)
            throw new ArgumentException(
                "Участник, запрашивающий расчёт сальдо, не найден в составе поездки.");

        var seenExpenseIds = new HashSet<string>();
        foreach (var e in expenses)
        {
            if (!seenExpenseIds.Add(e.Id))
                throw new ArgumentException(
                    "Список расходов содержит повторяющиеся идентификаторы.");
        }

        foreach (var expense in expenses)
        {
            if (expense.Amount <= 0m || expense.Amount != Math.Round(expense.Amount, 2))
                throw new ArgumentException(
                    "Сумма расхода должна быть больше 0 и иметь точность до 0.01.");

            if (!participantsById.TryGetValue(expense.PayerParticipantId, out var payer) ||
                payer.Kind == ParticipantKind.Virtual)
                throw new ArgumentException(
                    "Плательщиком расхода может быть только зарегистрированный участник поездки.");

            var shares = expense.Shares;
            if (shares == null || shares.Count == 0)
                throw new ArgumentException(
                    "Доли расхода содержат некорректного участника или недопустимую сумму.");

            decimal sharesSum = 0m;
            foreach (var share in shares)
            {
                if (share.ShareAmount < 0m || share.ShareAmount != Math.Round(share.ShareAmount, 2))
                    throw new ArgumentException(
                        "Доли расхода содержат некорректного участника или недопустимую сумму.");

                if (!participantsById.ContainsKey(share.ParticipantId))
                    throw new ArgumentException(
                        "Доли расхода содержат некорректного участника или недопустимую сумму.");

                sharesSum += share.ShareAmount;
            }

            if (sharesSum != expense.Amount)
                throw new ArgumentException(
                    "Сумма долей участников не совпадает с общей суммой расхода.");
        }

        foreach (var p in participants)
        {
            var profile = p.Profile;
            if (profile is not null &&
                profile.SettlementMode == SettlementMode.Sbp &&
                profile.ConsentGiven)
            {
                var phone = profile.PhoneE164;
                if (string.IsNullOrEmpty(phone) ||
                    phone.Length != 12 ||
                    phone[0] != '+' ||
                    phone[1] != '7')
                    throw new ArgumentException(
                        "Некорректные платёжные реквизиты СБП у участника.");

                for (var i = 2; i < phone.Length; i++)
                {
                    var c = phone[i];
                    if (c < '0' || c > '9')
                        throw new ArgumentException(
                            "Некорректные платёжные реквизиты СБП у участника.");
                }

                if (string.IsNullOrEmpty(profile.BankName))
                    throw new ArgumentException(
                        "Некорректные платёжные реквизиты СБП у участника.");
            }
        }
    }

    private IReadOnlyList<TransferItem> CalculateCurrencyTransfers(
        Dictionary<string, decimal> balances,
        Dictionary<string, Participant> participantsById,
        Currency currency,
        string viewerParticipantId)
    {
        var transfers = new List<TransferItem>();
        var mutable = new Dictionary<string, decimal>(balances);

        while (true)
        {
            var bestCreditor = PickBestCreditor(mutable, out var maxCredit);
            var bestDebtor = PickBestDebtor(mutable, out var maxDebt);

            if (bestCreditor is null || bestDebtor is null)
                break;

            var amount = Math.Round(Math.Min(maxCredit, maxDebt), 2);

            var debtor = participantsById[bestDebtor];
            var creditor = participantsById[bestCreditor];

            var mode = DetermineSettlementMode(debtor, creditor);
            string? phone = null;
            string? bank = null;

            if (mode == SettlementMode.Sbp && viewerParticipantId == bestDebtor)
            {
                var profile = creditor.Profile;
                if (profile is not null)
                {
                    phone = profile.PhoneE164;
                    bank = profile.BankName;
                }
            }

            transfers.Add(new TransferItem(
                bestDebtor, debtor.DisplayName,
                bestCreditor, creditor.DisplayName,
                amount, currency, mode, phone, bank));

            mutable[bestDebtor] = Math.Round(mutable[bestDebtor] + amount, 2);
            mutable[bestCreditor] = Math.Round(mutable[bestCreditor] - amount, 2);
        }

        return transfers;
    }

    private static string? PickBestCreditor(
        Dictionary<string, decimal> balances, out decimal maxCredit)
    {
        string? best = null;
        maxCredit = 0m;

        foreach (var kvp in balances)
        {
            var bal = kvp.Value;
            if (bal > 0m)
            {
                if (best is null ||
                    bal > maxCredit ||
                    (bal == maxCredit && string.Compare(kvp.Key, best, StringComparison.Ordinal) < 0))
                {
                    best = kvp.Key;
                    maxCredit = bal;
                }
            }
        }

        return best;
    }

    private static string? PickBestDebtor(
        Dictionary<string, decimal> balances, out decimal maxDebt)
    {
        string? best = null;
        maxDebt = 0m;

        foreach (var kvp in balances)
        {
            var bal = kvp.Value;
            if (bal < 0m)
            {
                var absDebt = -bal;
                if (best is null ||
                    absDebt > maxDebt ||
                    (absDebt == maxDebt && string.Compare(kvp.Key, best, StringComparison.Ordinal) < 0))
                {
                    best = kvp.Key;
                    maxDebt = absDebt;
                }
            }
        }

        return best;
    }

    private static SettlementMode DetermineSettlementMode(
        Participant debtor, Participant creditor)
    {
        // БП-4: виртуальный участник — только наличными
        if (debtor.Kind == ParticipantKind.Virtual)
            return SettlementMode.Cash;

        if (creditor.Kind == ParticipantKind.Virtual)
            return SettlementMode.Cash;

        var profile = creditor.Profile;
        if (profile is null)
            return SettlementMode.Cash;

        if (profile.SettlementMode == SettlementMode.Cash)
            return SettlementMode.Cash;

        if (profile.ConsentGiven == false)
            return SettlementMode.Cash;

        return SettlementMode.Sbp;
    }
}