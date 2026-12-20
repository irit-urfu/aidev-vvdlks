using Bunit;
using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;
using GpsTraty.Web.Components.Pages;
using GpsTraty.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace GpsTraty.Web.Tests;

public sealed class HomeExpenseSearchTests : BunitContext
{
    private readonly TripWorkspaceState _workspace = new();

    public HomeExpenseSearchTests() => Services.AddSingleton(_workspace);

    [Fact]
    public void SearchByPartialTitleKeepsCurrencyGroupsAndTripTotals()
    {
        AddExpenses();
        var cut = Render<Home>();
        var totals = cut.FindAll(".currency-total").Select(element => element.TextContent).ToArray();

        cut.Find("#expense-search").Input("такси");

        Assert.Equal(new[] { "Такси до аэропорта", "Такси до отеля" }, Titles(cut));
        Assert.Equal(2, cut.FindAll(".currency-section").Count);
        Assert.Equal(totals, cut.FindAll(".currency-total").Select(element => element.TextContent).ToArray());
        Assert.Equal("/expenses/new", cut.Find(".expense-feed .btn-add").GetAttribute("href"));
        Assert.Equal(3, _workspace.Trip.Expenses.Count);
    }

    [Fact]
    public void SearchIgnoresCaseAndSpacesAndClearingRestoresCards()
    {
        AddExpenses();
        var cut = Render<Home>();

        cut.Find("#expense-search").Input("  ТАКСИ  ");
        Assert.Equal(new[] { "Такси до аэропорта", "Такси до отеля" }, Titles(cut));

        cut.Find("#expense-search").Input("   ");
        Assert.Equal(new[] { "Такси до аэропорта", "Музей", "Такси до отеля" }, Titles(cut));

        cut.Find("#expense-search").Input("музей");
        Assert.Equal(new[] { "Музей" }, Titles(cut));
        cut.Find("#expense-search").Input("");
        Assert.Equal(3, Titles(cut).Length);
    }

    [Fact]
    public void UnmatchedQueryShowsMessageAndAllowsAnotherSearch()
    {
        AddExpenses();
        var cut = Render<Home>();

        cut.Find("#expense-search").Input("бензин");
        Assert.Empty(Titles(cut));
        Assert.Contains("Расходы не найдены", cut.Markup);
        Assert.Equal("/expenses/new", cut.Find(".expense-feed .btn-add").GetAttribute("href"));

        cut.Find("#expense-search").Input("музей");
        Assert.Equal(new[] { "Музей" }, Titles(cut));
        Assert.DoesNotContain("Расходы не найдены", cut.Markup);
    }

    [Fact]
    public void EmptyTripKeepsItsOriginalMessage()
    {
        var cut = Render<Home>();

        Assert.Contains("В этой поездке пока нет расходов", cut.Markup);
        Assert.DoesNotContain("Расходы не найдены", cut.Markup);
    }

    private void AddExpenses()
    {
        var service = new ExpenseService();
        var participants = new[] { "p1", "p2" };
        var trip = service.SaveEqualSplit(_workspace.Trip, "e1", "p1", "Такси до аэропорта", 900m, Currency.RUB, participants);
        trip = service.SaveEqualSplit(trip, "e2", "p1", "Музей", 500m, Currency.RUB, participants);
        trip = service.SaveEqualSplit(trip, "e3", "p1", "Такси до отеля", 12m, Currency.USD, participants);
        _workspace.UpdateTrip(trip);
    }

    private static string[] Titles(IRenderedComponent<Home> cut) =>
        cut.FindAll(".expense-title").Select(element => element.TextContent).ToArray();
}
