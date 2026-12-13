using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;

namespace GpsTraty.Domain.Tests;

public class ExpenseServiceTests
{
    private readonly ExpenseService _service = new();
    private readonly TripService _tripService = new();

    [Fact]
    public void SaveEqualSplit_AddsExpenseAndInlineVirtualParticipant()
    {
        var trip = CreateTripWithParticipants();
        var inlineParticipant = new Participant("p-virtual", "Дарья", ParticipantKind.Virtual, null);

        var updatedTrip = _service.SaveEqualSplit(
            trip,
            "e-1",
            "p-admin",
            "Такси",
            10.01m,
            Currency.RUB,
            new[] { "p-admin", "p-2", "p-virtual" },
            inlineParticipant);

        var expense = Assert.Single(updatedTrip.Expenses);
        Assert.Equal("e-1", expense.Id);
        Assert.Equal("Такси", expense.Title);
        Assert.Equal(10.01m, expense.Amount);
        Assert.Equal(Currency.RUB, expense.Currency);
        Assert.Equal(10.01m, expense.Shares.Sum(share => share.ShareAmount));
        Assert.Equal(
            new[] { "p-admin", "p-2", "p-virtual" },
            expense.Shares.Select(share => share.ParticipantId));
        Assert.Contains(updatedTrip.Participants, participant =>
            participant.Id == "p-virtual" && participant.Kind == ParticipantKind.Virtual);
        Assert.DoesNotContain(trip.Participants, participant => participant.Id == "p-virtual");
    }

    [Fact]
    public void SaveEqualSplit_AssignsRemainderToPayerWhenPayerIsIncluded()
    {
        var trip = CreateTripWithParticipants();
        trip = _tripService.AddParticipant(
            trip,
            new Participant("p-3", "Виктор", ParticipantKind.Registered, null));

        var updatedTrip = _service.SaveEqualSplit(
            trip,
            "e-1",
            "p-2",
            "Такси",
            10.01m,
            Currency.RUB,
            new[] { "p-admin", "p-2" });

        var shares = Assert.Single(updatedTrip.Expenses).Shares;
        Assert.Equal(5.00m, shares.Single(share => share.ParticipantId == "p-admin").ShareAmount);
        Assert.Equal(5.01m, shares.Single(share => share.ParticipantId == "p-2").ShareAmount);
    }

    [Fact]
    public void SaveEqualSplit_OneThousandAndOneCentAcrossThreeAssignsRemainderToPayer()
    {
        var trip = CreateTripWithParticipants();
        trip = _tripService.AddParticipant(
            trip,
            new Participant("p-3", "Виктор", ParticipantKind.Registered, null));

        var updatedTrip = _service.SaveEqualSplit(
            trip,
            "e-1",
            "p-2",
            "Такси",
            1000.01m,
            Currency.RUB,
            new[] { "p-admin", "p-2", "p-3" });

        var shares = Assert.Single(updatedTrip.Expenses).Shares;
        Assert.Equal(333.33m, shares.Single(share => share.ParticipantId == "p-admin").ShareAmount);
        Assert.Equal(333.35m, shares.Single(share => share.ParticipantId == "p-2").ShareAmount);
        Assert.Equal(333.33m, shares.Single(share => share.ParticipantId == "p-3").ShareAmount);
    }

    [Fact]
    public void SaveEqualSplit_AssignsRemainderToFirstSelectedWhenPayerIsExcluded()
    {
        var trip = CreateTripWithParticipants();
        trip = _tripService.AddParticipant(
            trip,
            new Participant("p-3", "Виктор", ParticipantKind.Registered, null));

        var updatedTrip = _service.SaveEqualSplit(
            trip,
            "e-1",
            "p-admin",
            "Такси",
            10.01m,
            Currency.RUB,
            new[] { "p-2", "p-3" });

        var shares = Assert.Single(updatedTrip.Expenses).Shares;
        Assert.Equal(5.01m, shares.Single(share => share.ParticipantId == "p-2").ShareAmount);
        Assert.Equal(5.00m, shares.Single(share => share.ParticipantId == "p-3").ShareAmount);
    }

    [Fact]
    public void SaveManualSplit_RejectsSharesThatDoNotEqualExpenseAmount()
    {
        var trip = CreateTripWithParticipants();

        Assert.Throws<ArgumentException>(() => _service.SaveManualSplit(
            trip,
            "e-1",
            "p-admin",
            "Обед",
            10m,
            Currency.USD,
            new[] { new ExpenseShare("p-admin", 4m), new ExpenseShare("p-2", 5m) }));

        Assert.Empty(trip.Expenses);
    }

    [Fact]
    public void SaveManualSplit_RejectsRepeatedParticipantShares()
    {
        var trip = CreateTripWithParticipants();

        Assert.Throws<ArgumentException>(() => _service.SaveManualSplit(
            trip,
            "e-1",
            "p-admin",
            "Обед",
            10m,
            Currency.RUB,
            new[] { new ExpenseShare("p-admin", 5m), new ExpenseShare("p-admin", 5m) }));

        Assert.Empty(trip.Expenses);
    }

    [Fact]
    public void SaveEqualSplit_RejectsUnknownParticipantWithoutChangingTrip()
    {
        var trip = CreateTripWithParticipants();

        Assert.Throws<ArgumentException>(() => _service.SaveEqualSplit(
            trip,
            "e-1",
            "p-admin",
            "Такси",
            10m,
            Currency.RUB,
            new[] { "p-admin", "unknown" }));

        Assert.Empty(trip.Expenses);
        Assert.Equal(2, trip.Participants.Count);
    }

    [Fact]
    public void SaveManualSplit_StoresDefensiveReadOnlyShareSnapshot()
    {
        var trip = CreateTripWithParticipants();
        var shares = new[]
        {
            new ExpenseShare("p-admin", 6m),
            new ExpenseShare("p-2", 4m)
        };

        var updatedTrip = _service.SaveManualSplit(
            trip,
            "e-1",
            "p-admin",
            "Обед",
            10m,
            Currency.USD,
            shares);

        shares[0] = new ExpenseShare("p-admin", 1m);
        var storedShares = Assert.Single(updatedTrip.Expenses).Shares;
        Assert.Equal(Currency.USD, Assert.Single(updatedTrip.Expenses).Currency);
        Assert.Equal(6m, storedShares[0].ShareAmount);
        Assert.True(Assert.IsAssignableFrom<IList<ExpenseShare>>(storedShares).IsReadOnly);
    }

    [Fact]
    public void SaveEqualSplit_RejectsAmountBelowOneMinorUnit()
    {
        var trip = CreateTripWithParticipants();

        Assert.Throws<ArgumentException>(() => _service.SaveEqualSplit(
            trip,
            "e-1",
            "p-admin",
            "Такси",
            0.001m,
            Currency.RUB,
            new[] { "p-admin" }));
    }

    [Fact]
    public void SaveEqualSplit_OneMinorUnitAcrossThreeParticipantsPreservesTotal()
    {
        var trip = CreateTripWithParticipants();

        var updatedTrip = _service.SaveEqualSplit(
            trip,
            "e-1",
            "p-admin",
            "Такси",
            0.01m,
            Currency.RUB,
            new[] { "p-admin", "p-2", "p-virtual" },
            new Participant("p-virtual", "Дарья", ParticipantKind.Virtual, null));

        var shares = Assert.Single(updatedTrip.Expenses).Shares;
        Assert.Equal(3, shares.Count);
        Assert.Equal(0.01m, shares.Sum(share => share.ShareAmount));
        Assert.All(shares, share => Assert.True(share.ShareAmount >= 0m));
    }

    [Fact]
    public void SaveEqualSplit_RejectsRegisteredInlineParticipant()
    {
        var trip = CreateTripWithParticipants();

        Assert.Throws<ArgumentException>(() => _service.SaveEqualSplit(
            trip,
            "e-1",
            "p-admin",
            "Такси",
            10m,
            Currency.RUB,
            new[] { "p-admin", "p-2", "p-new" },
            new Participant("p-new", "Дарья", ParticipantKind.Registered, null)));

        Assert.Empty(trip.Expenses);
        Assert.Equal(2, trip.Participants.Count);
    }

    [Theory]
    [InlineData(" ", "Дарья", " ")]
    [InlineData("p-new", " ", "p-new")]
    public void SaveEqualSplit_RejectsBlankInlineParticipantFields(
        string participantId,
        string displayName,
        string splitParticipantId)
    {
        var trip = CreateTripWithParticipants();

        Assert.Throws<ArgumentException>(() => _service.SaveEqualSplit(
            trip,
            "e-1",
            "p-admin",
            "Такси",
            10m,
            Currency.RUB,
            new[] { "p-admin", "p-2", splitParticipantId },
            new Participant(participantId, displayName, ParticipantKind.Virtual, null)));
    }

    [Fact]
    public void SaveEqualSplit_RejectsInlineParticipantWithExistingId()
    {
        var trip = CreateTripWithParticipants();

        Assert.Throws<ArgumentException>(() => _service.SaveEqualSplit(
            trip,
            "e-1",
            "p-admin",
            "Такси",
            10m,
            Currency.RUB,
            new[] { "p-admin", "p-2" },
            new Participant("p-2", "Новый участник", ParticipantKind.Virtual, null)));
    }

    [Fact]
    public void SaveManualSplit_RejectsInlineParticipantNotIncludedInShares()
    {
        var trip = CreateTripWithParticipants();

        Assert.Throws<ArgumentException>(() => _service.SaveManualSplit(
            trip,
            "e-1",
            "p-admin",
            "Обед",
            10m,
            Currency.RUB,
            new[] { new ExpenseShare("p-admin", 10m) },
            new Participant("p-virtual", "Дарья", ParticipantKind.Virtual, null)));

        Assert.Empty(trip.Expenses);
        Assert.Equal(2, trip.Participants.Count);
    }

    [Fact]
    public void SaveEqualSplit_NullTripThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _service.SaveEqualSplit(
            null!,
            "e-1",
            "p-admin",
            "Такси",
            10m,
            Currency.RUB,
            new[] { "p-admin" }));
    }

    [Fact]
    public void SaveManualSplit_NullSharesThrowsArgumentNullException()
    {
        var trip = CreateTripWithParticipants();

        Assert.Throws<ArgumentNullException>(() => _service.SaveManualSplit(
            trip,
            "e-1",
            "p-admin",
            "Обед",
            10m,
            Currency.RUB,
            null!));
    }

    private Trip CreateTripWithParticipants()
    {
        var trip = _tripService.CreateTrip("trip-1", "Сочи 2026", "p-admin", "Анна");
        return _tripService.AddParticipant(
            trip,
            new Participant("p-2", "Борис", ParticipantKind.Registered, null));
    }
}
