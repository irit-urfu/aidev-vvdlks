using System.Globalization;
using Bunit;
using GpsTraty.Domain.Services;
using GpsTraty.Web.Components.Pages;
using GpsTraty.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace GpsTraty.Web.Tests;

public sealed class ExpenseFormDateTests : BunitContext
{
    private readonly TripWorkspaceState _workspace = new();

    public ExpenseFormDateTests()
    {
        Services.AddScoped(_ => _workspace);
        Services.AddScoped<ExpenseService>();
    }

    [Fact]
    public void ExpenseDateFieldDefaultsToToday()
    {
        var cut = Render<ExpenseForm>();
        var dateField = cut.Find("#expense-date");

        Assert.Equal("date", dateField.GetAttribute("type"));
        Assert.Equal(
            DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            dateField.GetAttribute("value"));
    }

    [Fact]
    public void FutureExpenseDateDisablesSaveAndShowsValidationError()
    {
        var cut = Render<ExpenseForm>();
        var futureDate = DateOnly.FromDateTime(DateTime.Today).AddDays(1);

        cut.Find("#expense-title").Change("Такси");
        cut.Find("#expense-amount").Input("10");
        cut.Find("#expense-date").Input(
            futureDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        var saveButton = cut.Find("#save-expense");
        Assert.Contains("Сохранить расход", saveButton.TextContent);
        Assert.True(saveButton.HasAttribute("disabled"));
        Assert.Contains("Дата расхода не может быть в будущем", cut.Markup);
        Assert.Empty(_workspace.Trip.Expenses);
    }
}
