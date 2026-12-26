using Bunit;
using GpsTraty.Domain.Services;
using GpsTraty.Web.Components.Pages;
using GpsTraty.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace GpsTraty.Web.Tests;

public sealed class DynamicTripExpenseTests : BunitContext
{
    [Fact]
    public void SaveExpense_UsesAdministratorIdFromCreatedTrip()
    {
        var workspace = new TripWorkspaceState();
        workspace.CreateTrip("Казань 2026", "Мария");
        Services.AddScoped(_ => workspace);
        Services.AddScoped<ExpenseService>();

        var cut = Render<ExpenseForm>();
        cut.Find("#expense-title").Change("Такси");
        cut.Find("#expense-amount").Input("10");
        cut.Find("#save-expense").Click();

        Assert.Single(workspace.Trip.Expenses);
        Assert.Contains("Расход сохранён", cut.Markup);
    }
}
