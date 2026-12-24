using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;

namespace GpsTraty.Domain.Tests;

public sealed class ExpenseDateTests
{
    private readonly ExpenseService _service = new();
    private readonly TripService _tripService = new();

    [Fact]
    public void SaveEqualSplit_TodaysDateIsStored()
    {
        var date = DateOnly.FromDateTime(DateTime.Today);
        var trip = CreateTrip();

        var updatedTrip = GetSaveEqualSplitWithDate()(
            trip,
            "expense-today",
            "p1",
            "Такси",
            10m,
            Currency.RUB,
            date,
            new[] { "p1", "p2" },
            null);

        Assert.Equal(date, Assert.Single(updatedTrip.Expenses).Date);
    }

    [Fact]
    public void SaveEqualSplit_PastDateIsStored()
    {
        var date = DateOnly.FromDateTime(DateTime.Today).AddDays(-2);
        var trip = CreateTrip();

        var updatedTrip = GetSaveEqualSplitWithDate()(
            trip,
            "expense-past",
            "p1",
            "Такси",
            10m,
            Currency.RUB,
            date,
            new[] { "p1", "p2" },
            null);

        Assert.Equal(date, Assert.Single(updatedTrip.Expenses).Date);
    }

    [Fact]
    public void SaveEqualSplit_FutureDateIsRejected()
    {
        var date = DateOnly.FromDateTime(DateTime.Today).AddDays(1);
        var trip = CreateTrip();
        var saveEqualSplit = GetSaveEqualSplitWithDate();

        var exception = Assert.Throws<ArgumentException>(() =>
            saveEqualSplit(
                trip,
                "expense-future",
                "p1",
                "Такси",
                10m,
                Currency.RUB,
                date,
                new[] { "p1", "p2" },
                null));

        Assert.Equal("Дата расхода не может быть в будущем", exception.Message);
        Assert.Empty(trip.Expenses);
    }

    [Fact]
    public void SaveManualSplit_StoresProvidedDate()
    {
        var date = DateOnly.FromDateTime(DateTime.Today).AddDays(-2);
        var trip = CreateTrip();

        var updatedTrip = GetSaveManualSplitWithDate()(
            trip,
            "expense-manual",
            "p1",
            "Обед",
            10m,
            Currency.USD,
            date,
            new[] { new ExpenseShare("p1", 6m), new ExpenseShare("p2", 4m) },
            null);

        Assert.Equal(date, Assert.Single(updatedTrip.Expenses).Date);
    }

    private Trip CreateTrip()
    {
        var trip = _tripService.CreateTrip("trip-1", "Сочи 2026", "p1", "Анна");
        return _tripService.AddParticipant(
            trip,
            new Participant("p2", "Борис", ParticipantKind.Registered, null));
    }

    private SaveEqualSplitWithDateDelegate GetSaveEqualSplitWithDate()
    {
        var method = typeof(ExpenseService).GetMethod(
            nameof(ExpenseService.SaveEqualSplit),
            new[]
            {
                typeof(Trip),
                typeof(string),
                typeof(string),
                typeof(string),
                typeof(decimal),
                typeof(Currency),
                typeof(DateOnly),
                typeof(IReadOnlyList<string>),
                typeof(Participant)
            });

        if (method is null)
        {
            throw new Xunit.Sdk.XunitException(
                "SaveEqualSplit does not expose the contract overload that accepts DateOnly.");
        }

        return (SaveEqualSplitWithDateDelegate)method.CreateDelegate(
            typeof(SaveEqualSplitWithDateDelegate),
            _service);
    }

    private SaveManualSplitWithDateDelegate GetSaveManualSplitWithDate()
    {
        var method = typeof(ExpenseService).GetMethod(
            nameof(ExpenseService.SaveManualSplit),
            new[]
            {
                typeof(Trip),
                typeof(string),
                typeof(string),
                typeof(string),
                typeof(decimal),
                typeof(Currency),
                typeof(DateOnly),
                typeof(IReadOnlyList<ExpenseShare>),
                typeof(Participant)
            });

        if (method is null)
        {
            throw new Xunit.Sdk.XunitException(
                "SaveManualSplit does not expose the contract overload that accepts DateOnly.");
        }

        return (SaveManualSplitWithDateDelegate)method.CreateDelegate(
            typeof(SaveManualSplitWithDateDelegate),
            _service);
    }

    private delegate Trip SaveEqualSplitWithDateDelegate(
        Trip trip,
        string expenseId,
        string payerParticipantId,
        string title,
        decimal amount,
        Currency currency,
        DateOnly date,
        IReadOnlyList<string> participantIds,
        Participant? inlineParticipant);

    private delegate Trip SaveManualSplitWithDateDelegate(
        Trip trip,
        string expenseId,
        string payerParticipantId,
        string title,
        decimal amount,
        Currency currency,
        DateOnly date,
        IReadOnlyList<ExpenseShare> shares,
        Participant? inlineParticipant);
}
