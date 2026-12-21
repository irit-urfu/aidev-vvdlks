using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;

namespace GpsTraty.Web.State;

public sealed class TripWorkspaceState
{
    private readonly List<Trip> _trips = new();
    private Trip? _currentTrip;

    public IReadOnlyList<Trip> Trips => _trips.AsReadOnly();
    public Trip? CurrentTrip => _currentTrip;
    public string? CurrentTripId { get; private set; }
    public string ViewerParticipantId { get; private set; } = string.Empty;

    // Back-compat properties для тестов
    public Trip Trip => CurrentTrip
        ?? throw new InvalidOperationException("Активная поездка не выбрана.");
    public void UpdateTrip(Trip trip) => AddTrip(trip);

    public TripWorkspaceState()
    {
        // Демо-поездка при инициализации
        var trips = new TripService();
        var trip = trips.CreateTrip("trip-demo", "Сочи 2026", "p1", "Анна");
        trip = trips.AddParticipant(trip, new Participant("p2", "Борис", ParticipantKind.Registered, null));
        trip = trips.AddParticipant(trip, new Participant("p3", "Виктор", ParticipantKind.Registered, null));
        trip = trips.AddParticipant(trip, new Participant("p4", "Дарья", ParticipantKind.Virtual, null));
        AddTrip(trip);
    }

    public void AddTrip(Trip trip)
    {
        ArgumentNullException.ThrowIfNull(trip);

        var existing = _trips.FirstOrDefault(t => t.Id == trip.Id);
        if (existing is null)
        {
            _trips.Add(trip);
        }
        else
        {
            var index = _trips.IndexOf(existing);
            _trips[index] = trip;
        }

        // Обновляем CurrentTrip если он совпадает по ID
        if (_currentTrip?.Id == trip.Id)
        {
            _currentTrip = trip;
        }

        // Автоматически выбираем первую поездку если ничего не выбрано
        if (_currentTrip is null)
        {
            SelectTrip(trip.Id);
        }
    }

    public void SelectTrip(string tripId)
    {
        var trip = _trips.FirstOrDefault(t => t.Id == tripId);
        if (trip is null) throw new ArgumentException($"Поездка {tripId} не найдена.", nameof(tripId));

        _currentTrip = trip;
        CurrentTripId = tripId;

        // Сбрасываем viewer на админа новой поездки
        ViewerParticipantId = trip.AdministratorParticipantId;
    }

    public void CreateTrip(string title, string administratorName)
    {
        var tripService = new TripService();
        var tripId = $"trip-{Guid.NewGuid():N}";
        var administratorId = $"participant-{Guid.NewGuid():N}";
        var trip = tripService.CreateTrip(tripId, title, administratorId, administratorName);
        AddTrip(trip);
        SelectTrip(tripId);
    }

    public void SetViewerParticipantId(string participantId)
    {
        ArgumentNullException.ThrowIfNull(participantId);
        var trip = CurrentTrip
            ?? throw new InvalidOperationException("Активная поездка не выбрана.");
        if (trip.Participants.All(participant => participant.Id != participantId))
        {
            throw new ArgumentException("Участник не найден в поездке.", nameof(participantId));
        }
        ViewerParticipantId = participantId;
    }
}
