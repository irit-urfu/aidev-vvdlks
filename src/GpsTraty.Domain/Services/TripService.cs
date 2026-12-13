using System.Text.RegularExpressions;
using GpsTraty.Domain.Models;

namespace GpsTraty.Domain.Services;

public sealed class TripService
{
    public Trip CreateTrip(string tripId, string title, string administratorParticipantId, string administratorName)
    {
        if (tripId == null)
            throw new ArgumentNullException(nameof(tripId));
        if (administratorParticipantId == null)
            throw new ArgumentNullException(nameof(administratorParticipantId));
        if (title == null)
            throw new ArgumentNullException(nameof(title));
        if (administratorName == null)
            throw new ArgumentNullException(nameof(administratorName));

        if (string.IsNullOrWhiteSpace(tripId))
            throw new ArgumentException("Идентификатор поездки не может быть пустым.", nameof(tripId));
        if (title.Trim().Length is < 1 or > 100)
            throw new ArgumentException(
                "Название поездки должно содержать от 1 до 100 символов.",
                nameof(title));
        if (string.IsNullOrWhiteSpace(administratorParticipantId))
            throw new ArgumentException(
                "Идентификатор администратора не может быть пустым.",
                nameof(administratorParticipantId));
        if (string.IsNullOrWhiteSpace(administratorName))
            throw new ArgumentException(
                "Имя администратора не может быть пустым.",
                nameof(administratorName));

        var administrator = new Participant(
            administratorParticipantId,
            administratorName.Trim(),
            ParticipantKind.Registered,
            null);

        return new Trip(
            tripId,
            title.Trim(),
            administratorParticipantId,
            new[] { administrator },
            Array.Empty<Expense>());
    }

    public Trip AddParticipant(Trip trip, Participant participant)
    {
        ArgumentNullException.ThrowIfNull(trip);
        ArgumentNullException.ThrowIfNull(participant);

        if (string.IsNullOrWhiteSpace(participant.Id))
            throw new ArgumentException("Идентификатор участника не может быть пустым.", nameof(participant));
        if (string.IsNullOrWhiteSpace(participant.DisplayName))
            throw new ArgumentException("Имя участника не может быть пустым.", nameof(participant));
        if (trip.Participants.Any(p => p.Id == participant.Id))
            throw new ArgumentException(
                "Список участников пуст или содержит повторяющиеся идентификаторы.");

        var normalizedParticipant = participant.Kind == ParticipantKind.Virtual
            ? new Participant(
                participant.Id,
                participant.DisplayName,
                ParticipantKind.Virtual,
                null)
            : participant;

        var participants = trip.Participants.Append(normalizedParticipant).ToArray();
        return new Trip(
            trip.Id,
            trip.Title,
            trip.AdministratorParticipantId,
            participants,
            trip.Expenses);
    }

    public Trip SetProfile(Trip trip, ParticipantProfile profile)
    {
        ArgumentNullException.ThrowIfNull(trip);
        ArgumentNullException.ThrowIfNull(profile);

        var participantIndex = FindParticipantIndex(trip, profile.ParticipantId);
        var participant = trip.Participants[participantIndex];

        if (participant.Kind == ParticipantKind.Virtual)
            throw new ArgumentException(
                "Профиль реквизитов можно настроить только для зарегистрированного участника.",
                nameof(profile));

        if (profile.SettlementMode == SettlementMode.Sbp)
            ValidateSbpProfile(profile);

        var updatedParticipant = new Participant(
            participant.Id,
            participant.DisplayName,
            participant.Kind,
            profile);
        var participants = trip.Participants.ToArray();
        participants[participantIndex] = updatedParticipant;

        return new Trip(
            trip.Id,
            trip.Title,
            trip.AdministratorParticipantId,
            participants,
            trip.Expenses);
    }

    public Trip RemoveParticipant(Trip trip, string participantId)
    {
        ArgumentNullException.ThrowIfNull(trip);
        if (participantId == null)
            throw new ArgumentNullException(nameof(participantId));

        if (string.IsNullOrWhiteSpace(participantId))
            throw new ArgumentException(
                "Идентификатор участника не может быть пустым.",
                nameof(participantId));
        if (!trip.Participants.Any(p => p.Id == participantId))
            throw new ArgumentException(
                "Участник, запрашивающий операцию, не найден в составе поездки.");

        var isLinked = trip.Expenses.Any(expense =>
            expense.PayerParticipantId == participantId ||
            expense.Shares.Any(share => share.ParticipantId == participantId));

        if (isLinked)
            throw new ArgumentException(
                "Нельзя удалить участника, пока по нему записаны расходы");

        var participants = trip.Participants
            .Where(p => p.Id != participantId)
            .ToArray();

        return new Trip(
            trip.Id,
            trip.Title,
            trip.AdministratorParticipantId,
            participants,
            trip.Expenses);
    }

    public void ValidateRegisteredPayer(Trip trip, string participantId)
    {
        ArgumentNullException.ThrowIfNull(trip);
        if (participantId == null)
            throw new ArgumentNullException(nameof(participantId));

        var participantIndex = FindParticipantIndex(trip, participantId);
        if (trip.Participants[participantIndex].Kind != ParticipantKind.Registered)
            throw new ArgumentException(
                "Плательщиком расхода может быть только зарегистрированный участник.");
    }

    private static int FindParticipantIndex(Trip trip, string participantId)
    {
        for (var i = 0; i < trip.Participants.Count; i++)
        {
            if (trip.Participants[i].Id == participantId)
                return i;
        }

        throw new ArgumentException(
            "Участник, запрашивающий операцию, не найден в составе поездки.");
    }

    private static void ValidateSbpProfile(ParticipantProfile profile)
    {
        if (!Regex.IsMatch(profile.PhoneE164 ?? string.Empty, @"^\+7\d{10}$"))
            throw new ArgumentException(
                "Некорректные платёжные реквизиты СБП у участника.");
        if (string.IsNullOrWhiteSpace(profile.BankName))
            throw new ArgumentException(
                "Некорректные платёжные реквизиты СБП у участника.");
        if (!profile.ConsentGiven)
            throw new ArgumentException(
                "Некорректные платёжные реквизиты СБП у участника.");
    }
}
