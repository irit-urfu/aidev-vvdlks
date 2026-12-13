using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;

namespace GpsTraty.Web.State;

public sealed class TripWorkspaceState
{
    public Trip Trip { get; private set; }

    public TripWorkspaceState()
    {
        var trips = new TripService();
        var trip = trips.CreateTrip("trip-demo", "Сочи 2026", "p1", "Анна");
        trip = trips.AddParticipant(trip, new Participant("p2", "Борис", ParticipantKind.Registered, null));
        trip = trips.AddParticipant(trip, new Participant("p3", "Виктор", ParticipantKind.Registered, null));
        Trip = trips.AddParticipant(trip, new Participant("p4", "Дарья", ParticipantKind.Virtual, null));
    }

    public void UpdateTrip(Trip trip)
    {
        Trip = trip ?? throw new ArgumentNullException(nameof(trip));
    }
}
