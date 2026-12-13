using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;

namespace GpsTraty.Web.State;

public sealed class TripWorkspaceState
{
    public Trip Trip { get; private set; }
    public string ViewerParticipantId { get; private set; }

    public TripWorkspaceState()
    {
        var trips = new TripService();
        var trip = trips.CreateTrip("trip-demo", "Сочи 2026", "p1", "Анна");
        trip = trips.AddParticipant(trip, new Participant("p2", "Борис", ParticipantKind.Registered, null));
        trip = trips.AddParticipant(trip, new Participant("p3", "Виктор", ParticipantKind.Registered, null));
        Trip = trips.AddParticipant(trip, new Participant("p4", "Дарья", ParticipantKind.Virtual, null));
        ViewerParticipantId = Trip.AdministratorParticipantId;
    }

    public void UpdateTrip(Trip trip)
    {
        Trip = trip ?? throw new ArgumentNullException(nameof(trip));
        if (!Trip.Participants.Any(participant => participant.Id == ViewerParticipantId))
        {
            ViewerParticipantId = Trip.Participants
                .FirstOrDefault(participant => participant.Id == Trip.AdministratorParticipantId)?.Id
                ?? Trip.Participants.FirstOrDefault()?.Id
                ?? string.Empty;
        }
    }

    public void SetViewerParticipantId(string participantId)
    {
        ArgumentNullException.ThrowIfNull(participantId);
        if (!Trip.Participants.Any(participant => participant.Id == participantId))
        {
            throw new ArgumentException("Участник не найден в поездке.", nameof(participantId));
        }

        ViewerParticipantId = participantId;
    }

    public void CreateTrip(string title, string administratorName)
    {
        var tripService = new TripService();
        var tripId = $"trip-{Guid.NewGuid():N}";
        var administratorId = $"participant-{Guid.NewGuid():N}";
        var trip = tripService.CreateTrip(
            tripId,
            title,
            administratorId,
            administratorName);
        UpdateTrip(trip);
    }
}
