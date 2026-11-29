using GpsTraty.Domain.Models;

namespace GpsTraty.Domain.Services;

public sealed class TripService
{
    public Trip CreateTrip(string tripId, string title, string administratorParticipantId, string administratorName)
    {
        throw new NotImplementedException();
    }

    public Trip AddParticipant(Trip trip, Participant participant)
    {
        throw new NotImplementedException();
    }

    public Trip SetProfile(Trip trip, ParticipantProfile profile)
    {
        throw new NotImplementedException();
    }

    public Trip RemoveParticipant(Trip trip, string participantId)
    {
        throw new NotImplementedException();
    }

    public void ValidateRegisteredPayer(Trip trip, string participantId)
    {
        throw new NotImplementedException();
    }
}
