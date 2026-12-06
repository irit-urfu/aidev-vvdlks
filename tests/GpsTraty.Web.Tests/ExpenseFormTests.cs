using Bunit;
using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;
using GpsTraty.Web.Components.Pages;
using GpsTraty.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace GpsTraty.Web.Tests;

public sealed class ExpenseFormTests : BunitContext
{
    private readonly TripWorkspaceState _workspace = new();

    public ExpenseFormTests()
    {
        Services.AddScoped(_ => _workspace);
        Services.AddScoped<ExpenseService>();
    }

    [Fact]
    public void RendersDemoTripAndExpenseForm()
    {
        var cut = Render<ExpenseForm>();

        Assert.Contains("Сочи 2026", cut.Markup);
        Assert.NotEmpty(cut.FindAll("#expense-title"));
        Assert.NotEmpty(cut.FindAll("#expense-amount"));
        Assert.NotEmpty(cut.FindAll("#expense-payer"));
    }

    [Fact]
    public void SaveEqualSplit_PersistsExpenseInSelectedCurrency()
    {
        var cut = Render<ExpenseForm>();
        cut.Find("#expense-title").Change("Такси");
        cut.Find("#expense-amount").Change("10.01");
        cut.Find("#expense-currency").Change("USD");

        cut.Find("#save-expense").Click();

        var expense = Assert.Single(_workspace.Trip.Expenses);
        Assert.Equal("Такси", expense.Title);
        Assert.Equal(10.01m, expense.Amount);
        Assert.Equal(Currency.USD, expense.Currency);
        Assert.Equal(10.01m, expense.Shares.Sum(share => share.ShareAmount));
        Assert.Contains("Расход сохранён", cut.Markup);
    }

    [Fact]
    public void InlineParticipant_IsPersistedOnlyAfterExpenseSave()
    {
        var cut = Render<ExpenseForm>();
        cut.Find("#expense-title").Change("Ужин");
        cut.Find("#expense-amount").Change("20");
        cut.Find("#inline-name").Change("Егор");

        cut.Find("#add-inline-participant").Click();

        Assert.Equal(4, _workspace.Trip.Participants.Count);
        Assert.Empty(_workspace.Trip.Expenses);

        cut.Find("#save-expense").Click();

        Assert.Equal(5, _workspace.Trip.Participants.Count);
        var participant = Assert.Single(_workspace.Trip.Participants, item => item.Id == "p5");
        Assert.Equal(ParticipantKind.Virtual, participant.Kind);
        Assert.Contains(Assert.Single(_workspace.Trip.Expenses).Shares, share =>
            share.ParticipantId == "p5");
    }

    [Fact]
    public void InvalidInlineParticipant_PreservesExpenseDraft()
    {
        var cut = Render<ExpenseForm>();
        cut.Find("#expense-title").Change("Кафе");
        cut.Find("#expense-amount").Change("12.50");
        cut.Find("#inline-name").Change(" ");

        cut.Find("#add-inline-participant").Click();

        Assert.Equal("Кафе", cut.Find("#expense-title").GetAttribute("value"));
        Assert.Equal("12.50", cut.Find("#expense-amount").GetAttribute("value"));
        Assert.Contains("имя", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(_workspace.Trip.Expenses);
    }

    [Fact]
    public void SaveManualSplit_UsesEnteredAmounts()
    {
        var cut = Render<ExpenseForm>();
        cut.Find("#expense-title").Change("Обед");
        cut.Find("#expense-amount").Change("10");
        cut.Find("#split-manual").Change(true);
        cut.Find("[data-participant-id='p3']").Change(false);
        cut.Find("[data-participant-id='p4']").Change(false);
        cut.Find("#share-p1").Change("6");
        cut.Find("#share-p2").Change("4");

        cut.Find("#save-expense").Click();

        var expense = Assert.Single(_workspace.Trip.Expenses);
        Assert.Equal(
            new[] { new ExpenseShare("p1", 6m), new ExpenseShare("p2", 4m) },
            expense.Shares);
    }

    [Fact]
    public void ManualSplit_ShowsUnallocatedAmountAndDisablesSave()
    {
        var cut = Render<ExpenseForm>();
        cut.Find("#expense-amount").Change("5000");
        cut.Find("#split-manual").Change(true);
        cut.Find("#share-p1").Change("4800");

        Assert.Contains("Не распределено: 200.00 ₽", cut.Markup);
        Assert.True(cut.Find("#save-expense").HasAttribute("disabled"));
    }
}
