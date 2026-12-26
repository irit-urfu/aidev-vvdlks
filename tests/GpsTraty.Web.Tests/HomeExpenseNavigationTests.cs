using Bunit;
using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;
using GpsTraty.Web.Components.Pages;
using GpsTraty.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace GpsTraty.Web.Tests;

public sealed class HomeExpenseNavigationTests : BunitContext
{
    private readonly TripWorkspaceState _workspace = new();

    public HomeExpenseNavigationTests()
    {
        Services.AddSingleton(_workspace);
    }

    [Fact]
    public void EmptyExpenseFeedPlacesAddActionBeforeEmptyState()
    {
        var cut = Render<Home>();

        AssertAddActionIsAtFeedStart(cut);
    }

    [Fact]
    public void PopulatedExpenseFeedKeepsAddActionBeforeExpenseList()
    {
        var trip = new ExpenseService().SaveEqualSplit(
            _workspace.Trip,
            "e1",
            "p1",
            "Обед",
            10m,
            Currency.RUB,
            new[] { "p1", "p2" });
        _workspace.UpdateTrip(trip);

        var cut = Render<Home>();

        AssertAddActionIsAtFeedStart(cut);
    }

    private static void AssertAddActionIsAtFeedStart(IRenderedComponent<Home> cut)
    {
        var actions = cut.FindAll(".expense-feed .btn-add");
        Assert.Single(actions);
        Assert.Equal("/expenses/new", actions[0].GetAttribute("href"));

        var actionPosition = cut.Markup.IndexOf("class=\"btn-add\"", StringComparison.Ordinal);
        var contentPosition = cut.Markup.IndexOf("class=\"empty-state\"", StringComparison.Ordinal);
        if (contentPosition < 0)
        {
            contentPosition = cut.Markup.IndexOf("class=\"currency-sections\"", StringComparison.Ordinal);
        }

        Assert.True(actionPosition >= 0 && actionPosition < contentPosition,
            "The add-expense action should stay before the empty state or expense list.");
    }
}
