using GpsTraty.Domain.Models;

namespace GpsTraty.Domain.Services;

public sealed class ExpenseService
{
    private readonly TripService _tripService = new();

    public Trip SaveEqualSplit(
        Trip trip,
        string expenseId,
        string payerParticipantId,
        string title,
        decimal amount,
        Currency currency,
        IReadOnlyList<string> participantIds,
        Participant? inlineParticipant = null)
        => SaveEqualSplit(
            trip,
            expenseId,
            payerParticipantId,
            title,
            amount,
            currency,
            DateOnly.FromDateTime(DateTime.Today),
            participantIds,
            inlineParticipant);

    public Trip SaveEqualSplit(
        Trip trip,
        string expenseId,
        string payerParticipantId,
        string title,
        decimal amount,
        Currency currency,
        DateOnly date,
        IReadOnlyList<string> participantIds,
        Participant? inlineParticipant = null)
    {
        ArgumentNullException.ThrowIfNull(trip);
        ArgumentNullException.ThrowIfNull(participantIds);

        ValidateExpenseDetails(trip, expenseId, payerParticipantId, title, amount, currency, date);
        _tripService.ValidateRegisteredPayer(trip, payerParticipantId);

        var ids = participantIds.ToArray();
        if (ids.Length == 0)
            throw new ArgumentException("Для расхода нужен хотя бы один участник.", nameof(participantIds));

        ValidateInlineParticipant(trip, inlineParticipant);
        ValidateUniqueParticipantIds(ids, nameof(participantIds));

        if (inlineParticipant is not null && !ids.Contains(inlineParticipant.Id, StringComparer.Ordinal))
            throw new ArgumentException(
                "Новый участник должен входить в список участников расхода.",
                nameof(inlineParticipant));

        foreach (var participantId in ids)
        {
            if (inlineParticipant?.Id == participantId)
                continue;

            if (!trip.Participants.Any(participant => participant.Id == participantId))
                throw new ArgumentException(
                    "В составе поездки не найден участник расхода.",
                    nameof(participantIds));
        }

        var shareAmount = decimal.Round(
            amount / ids.Length,
            2,
            MidpointRounding.ToZero);
        var remainingMinorUnits = (int)((amount - shareAmount * ids.Length) * 100m);
        var remainderRecipientIndex = Array.FindIndex(
            ids,
            participantId => participantId == payerParticipantId);
        if (remainderRecipientIndex < 0)
            remainderRecipientIndex = 0;

        var shares = ids.Select((participantId, index) =>
            new ExpenseShare(
                participantId,
                shareAmount + (index == remainderRecipientIndex ? remainingMinorUnits * 0.01m : 0m)))
            .ToArray();

        return AddExpense(trip, expenseId, payerParticipantId, title, amount, currency, date, shares, inlineParticipant);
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
        => SaveManualSplit(
            trip,
            expenseId,
            payerParticipantId,
            title,
            amount,
            currency,
            DateOnly.FromDateTime(DateTime.Today),
            shares,
            inlineParticipant);

    public Trip SaveManualSplit(
        Trip trip,
        string expenseId,
        string payerParticipantId,
        string title,
        decimal amount,
        Currency currency,
        DateOnly date,
        IReadOnlyList<ExpenseShare> shares,
        Participant? inlineParticipant = null)
    {
        ArgumentNullException.ThrowIfNull(trip);
        ArgumentNullException.ThrowIfNull(shares);

        ValidateExpenseDetails(trip, expenseId, payerParticipantId, title, amount, currency, date);
        _tripService.ValidateRegisteredPayer(trip, payerParticipantId);

        if (shares.Count == 0)
            throw new ArgumentException("Для расхода нужен хотя бы один участник.", nameof(shares));

        ValidateInlineParticipant(trip, inlineParticipant);
        var participantIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var share in shares)
        {
            if (share is null)
                throw new ArgumentException("Доля участника не может быть пустой.", nameof(shares));
            if (string.IsNullOrWhiteSpace(share.ParticipantId))
                throw new ArgumentException("Идентификатор участника не может быть пустым.", nameof(shares));
            if (!participantIds.Add(share.ParticipantId))
                throw new ArgumentException("Участник не может повторяться в долях.", nameof(shares));
            if (share.ShareAmount < 0 || decimal.Round(share.ShareAmount, 2) != share.ShareAmount)
                throw new ArgumentException(
                    "Доля должна быть неотрицательной и содержать не более двух знаков после запятой.",
                    nameof(shares));
            if (inlineParticipant?.Id != share.ParticipantId &&
                !trip.Participants.Any(participant => participant.Id == share.ParticipantId))
                throw new ArgumentException("В составе поездки не найден участник доли.", nameof(shares));
        }

        if (inlineParticipant is not null && !participantIds.Contains(inlineParticipant.Id))
            throw new ArgumentException(
                "Новый участник должен входить в доли расхода.",
                nameof(inlineParticipant));
        if (shares.Sum(share => share.ShareAmount) != amount)
            throw new ArgumentException("Сумма долей должна совпадать с суммой расхода.", nameof(shares));

        return AddExpense(trip, expenseId, payerParticipantId, title, amount, currency, date, shares, inlineParticipant);
    }

    private static void ValidateExpenseDetails(
        Trip trip,
        string expenseId,
        string payerParticipantId,
        string title,
        decimal amount,
        Currency currency,
        DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(expenseId);
        ArgumentNullException.ThrowIfNull(payerParticipantId);
        ArgumentNullException.ThrowIfNull(title);

        if (string.IsNullOrWhiteSpace(expenseId))
            throw new ArgumentException("Идентификатор расхода не может быть пустым.", nameof(expenseId));
        if (trip.Expenses.Any(expense => expense.Id == expenseId))
            throw new ArgumentException("Расход с таким идентификатором уже существует.", nameof(expenseId));
        if (string.IsNullOrWhiteSpace(payerParticipantId))
            throw new ArgumentException(
                "Идентификатор плательщика не может быть пустым.",
                nameof(payerParticipantId));
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 100)
            throw new ArgumentException("Название расхода должно содержать от 1 до 100 символов.", nameof(title));
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
            throw new ArgumentException(
                "Сумма расхода должна быть положительной и содержать не более двух знаков после запятой.",
                nameof(amount));
        if (!Enum.IsDefined(currency))
            throw new ArgumentOutOfRangeException(nameof(currency), currency, "Неизвестная валюта.");
        if (date > DateOnly.FromDateTime(DateTime.Today))
            throw new ArgumentException("Дата расхода не может быть в будущем");
    }

    private static void ValidateInlineParticipant(Trip trip, Participant? inlineParticipant)
    {
        if (inlineParticipant is null)
            return;

        if (string.IsNullOrWhiteSpace(inlineParticipant.Id) ||
            string.IsNullOrWhiteSpace(inlineParticipant.DisplayName))
            throw new ArgumentException(
                "Идентификатор и имя нового участника обязательны.",
                nameof(inlineParticipant));
        if (inlineParticipant.Kind != ParticipantKind.Virtual)
            throw new ArgumentException(
                "Из формы расхода можно добавить только виртуального участника.",
                nameof(inlineParticipant));
        if (trip.Participants.Any(participant => participant.Id == inlineParticipant.Id))
            throw new ArgumentException(
                "Участник с таким идентификатором уже существует.",
                nameof(inlineParticipant));
    }

    private static void ValidateUniqueParticipantIds(IReadOnlyList<string> participantIds, string parameterName)
    {
        var uniqueIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var participantId in participantIds)
        {
            if (string.IsNullOrWhiteSpace(participantId))
                throw new ArgumentException("Идентификатор участника не может быть пустым.", parameterName);
            if (!uniqueIds.Add(participantId))
                throw new ArgumentException("Участник не может повторяться в расходе.", parameterName);
        }
    }

    private Trip AddExpense(
        Trip trip,
        string expenseId,
        string payerParticipantId,
        string title,
        decimal amount,
        Currency currency,
        DateOnly date,
        IReadOnlyList<ExpenseShare> shares,
        Participant? inlineParticipant)
    {
        var participants = inlineParticipant is null
            ? trip.Participants
            : _tripService.AddParticipant(
                trip,
                new Participant(
                    inlineParticipant.Id,
                    inlineParticipant.DisplayName.Trim(),
                    ParticipantKind.Virtual,
                    null)).Participants;
        var expense = new Expense(
            expenseId,
            payerParticipantId,
            title.Trim(),
            amount,
            currency,
            date,
            shares);

        return new Trip(
            trip.Id,
            trip.Title,
            trip.AdministratorParticipantId,
            participants,
            trip.Expenses.Append(expense).ToArray());
    }
}
