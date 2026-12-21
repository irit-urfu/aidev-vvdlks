using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;

namespace GpsTraty.Domain.Tests;

public class TripServiceTests
{
    private readonly TripService _service = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Название поездки, которое содержит больше ста символов и не должно быть принято системой как корректное название поездки по утвержденным правилам")]
    public void CreateTrip_InvalidTitle_Throws(string title)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            _service.CreateTrip("trip-1", title, "p-admin", "Анна"));
    }

    [Fact]
    public void CreateTrip_TitleLength_Boundaries()
    {
        var title100 = new string('x', 100);
        var trip = _service.CreateTrip("trip-1", title100, "p-admin", "Анна");
        Assert.Equal(title100, trip.Title);

        Assert.Throws<ArgumentException>(() =>
            _service.CreateTrip("trip-2", new string('x', 101), "p-admin", "Анна"));
    }

    [Fact]
    public void CreateTrip_SetsAdministratorAndEmptyExpenses()
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");

        Assert.Equal("trip-1", trip.Id);
        Assert.Equal("Сочи 2026", trip.Title);
        Assert.Equal("p-admin", trip.AdministratorParticipantId);
        Assert.Single(trip.Participants);
        Assert.Equal("Анна", trip.Participants[0].DisplayName);
        Assert.Equal(ParticipantKind.Registered, trip.Participants[0].Kind);
        Assert.Empty(trip.Expenses);
    }

    [Fact]
    public void AddParticipant_RegisteredAndVirtual_AppliesKinds()
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");
        trip = _service.AddParticipant(trip, new Participant("p-registered", "Борис", ParticipantKind.Registered, null));
        trip = _service.AddParticipant(trip, new Participant("p-virtual", "Дарья", ParticipantKind.Virtual, null));

        Assert.Equal(ParticipantKind.Registered, trip.Participants.First(p => p.Id == "p-registered").Kind);
        Assert.Equal(ParticipantKind.Virtual, trip.Participants.First(p => p.Id == "p-virtual").Kind);
    }

    [Fact]
    public void AddParticipant_VirtualParticipant_DropsProfile()
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");
        var virtualParticipant = new Participant(
            "p-virtual",
            "Дарья",
            ParticipantKind.Virtual,
            new ParticipantProfile("p-virtual", SettlementMode.Sbp, "+79991112233", "Т-Банк", true));

        trip = _service.AddParticipant(trip, virtualParticipant);

        var saved = trip.Participants.Single(p => p.Id == "p-virtual");
        Assert.Equal(ParticipantKind.Virtual, saved.Kind);
        Assert.Null(saved.Profile);
    }

    [Fact]
    public void AddParticipant_DuplicateId_Throws()
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");

        Assert.Throws<ArgumentException>(() =>
            _service.AddParticipant(trip,
                new Participant("p-admin", "Другой участник", ParticipantKind.Registered, null)));
    }

    [Fact]
    public void SetProfile_Cash_SavesWithoutPhoneAndBank()
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");
        trip = _service.SetProfile(trip,
            new ParticipantProfile("p-admin", SettlementMode.Cash, null, null, false));

        Assert.Equal(SettlementMode.Cash, trip.Participants[0].Profile?.SettlementMode);
        Assert.Null(trip.Participants[0].Profile?.PhoneE164);
        Assert.Null(trip.Participants[0].Profile?.BankName);
    }

    [Fact]
    public void SetProfile_Sbp_WithValidData_Saves()
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");
        trip = _service.SetProfile(trip,
            new ParticipantProfile("p-admin", SettlementMode.Sbp, "+79991112233", "Т-Банк", true));

        var profile = trip.Participants[0].Profile;
        Assert.Equal(SettlementMode.Sbp, profile?.SettlementMode);
        Assert.Equal("+79991112233", profile?.PhoneE164);
        Assert.Equal("Т-Банк", profile?.BankName);
        Assert.True(profile?.ConsentGiven);
    }

    [Theory]
    [InlineData("89991112233", "Т-Банк", true)]
    [InlineData("+79991112233", "", true)]
    [InlineData("+79991112233", "Т-Банк", false)]
    public void SetProfile_Sbp_WithInvalidData_Throws(string phone, string bank, bool consent)
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");

        Assert.Throws<ArgumentException>(() =>
            _service.SetProfile(trip,
                new ParticipantProfile("p-admin", SettlementMode.Sbp, phone, bank, consent)));
    }

    [Fact]
    public void ValidateRegisteredPayer_VirtualParticipant_Throws()
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");
        trip = _service.AddParticipant(trip, new Participant("p-virtual", "Дарья", ParticipantKind.Virtual, null));

        Assert.Throws<ArgumentException>(() =>
            _service.ValidateRegisteredPayer(trip, "p-virtual"));
    }

    [Fact]
    public void RemoveParticipant_WithoutExpenseOrShare_RemovesParticipant()
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");
        trip = _service.AddParticipant(trip, new Participant("p-2", "Борис", ParticipantKind.Registered, null));

        trip = _service.RemoveParticipant(trip, "p-2");

        Assert.DoesNotContain(trip.Participants, p => p.Id == "p-2");
    }

    [Fact]
    public void RemoveParticipant_WithPayerOrShare_ThrowsWithRequiredMessage()
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");
        trip = _service.AddParticipant(trip, new Participant("p-2", "Борис", ParticipantKind.Registered, null));

        var expense = new Expense(
            "e-1",
            "p-2",
            "Такси",
            100m,
            Currency.RUB,
            DateOnly.FromDateTime(DateTime.UtcNow),
            new[] { new ExpenseShare("p-2", 50m), new ExpenseShare("p-admin", 50m) });
        trip = new Trip(trip.Id, trip.Title, trip.AdministratorParticipantId, trip.Participants,
            new[] { expense });

        var exception = Assert.Throws<ArgumentException>(() =>
            _service.RemoveParticipant(trip, "p-2"));

        Assert.Equal(
            "Нельзя удалить участника, пока по нему записаны расходы",
            exception.Message);
    }

    [Fact]
    public void RemoveParticipant_UnknownParticipant_Throws()
    {
        var trip = _service.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");

        Assert.Throws<ArgumentException>(() =>
            _service.RemoveParticipant(trip, "unknown"));
    }
}
