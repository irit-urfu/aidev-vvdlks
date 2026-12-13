using Bunit;
using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;
using GpsTraty.Web.Components.Pages;
using GpsTraty.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace GpsTraty.Web.Tests;

public sealed class MvpFlowTests : BunitContext
{
    private readonly TripWorkspaceState _workspace = new();

    public MvpFlowTests()
    {
        Services.AddScoped(_ => _workspace);
        Services.AddScoped<ExpenseService>();
        Services.AddScoped<TripService>();
        Services.AddScoped<SettlementService>();
    }

    [Fact]
    public void Home_AddExpenseLinkUsesExistingExpenseRoute()
    {
        var cut = Render<Home>();

        Assert.Equal("/expenses/new", cut.Find(".btn-add").GetAttribute("href"));
    }

    [Fact]
    public void Home_AddExpenseLinkRemainsAvailableWhenExpensesExist()
    {
        _workspace.UpdateTrip(AddExpense(_workspace.Trip, "e-1", "p1", "p1", "p2"));

        var cut = Render<Home>();

        Assert.Equal("/expenses/new", cut.Find(".btn-add").GetAttribute("href"));
    }

    [Fact]
    public void SettlementDashboard_CalculatesForDefaultViewerOnFirstRender()
    {
        var cut = Render<SettlementDashboard>();

        Assert.Contains("Ваш итог", cut.Markup);
    }

    [Fact]
    public void GroupTab_ConfirmDeleteRemovesUnlinkedParticipant()
    {
        var cut = Render<GroupTab>();
        cut.FindAll(".btn-delete")[1].Click();
        cut.Find(".btn-confirm-delete").Click();

        Assert.DoesNotContain(_workspace.Trip.Participants, participant => participant.Id == "p2");
    }

    [Fact]
    public void GroupTab_AddsVirtualParticipant()
    {
        var cut = Render<GroupTab>();
        cut.Find(".btn-add").Click();
        cut.Find("#participant-name").Input("Virtual guest");
        cut.Find("#participant-kind").Change(ParticipantKind.Virtual.ToString());
        cut.Find(".btn-confirm-delete").Click();

        Assert.Contains(_workspace.Trip.Participants, participant =>
            participant.DisplayName == "Virtual guest" &&
            participant.Kind == ParticipantKind.Virtual);
    }

    [Fact]
    public void GroupTab_ShowsReasonWhenDeletingParticipantWithExpense()
    {
        _workspace.UpdateTrip(AddExpense(_workspace.Trip, "e-1", "p1", "p1", "p2"));
        var cut = Render<GroupTab>();
        cut.FindAll(".btn-delete-disabled")[1].Click();

        Assert.Contains("Нельзя удалить участника, пока по нему записаны расходы", cut.Markup);
        Assert.Contains(_workspace.Trip.Participants, participant => participant.Id == "p2");
    }

    [Fact]
    public void ProfileTab_SavePersistsSbpProfile()
    {
        var cut = Render<ProfileTab>();
        cut.FindAll(".toggle-btn")[0].Click();
        cut.Find("#phone-input").Input("+79991112233");
        cut.Find("#bank-input").Input("Т-Банк");
        cut.Find("input[type=checkbox]").Change(true);

        cut.Find(".btn-save").Click();

        var profile = _workspace.Trip.Participants
            .Single(participant => participant.Id == "p1")
            .Profile;
        Assert.NotNull(profile);
        Assert.Equal(SettlementMode.Sbp, profile.SettlementMode);
        Assert.Equal("+79991112233", profile.PhoneE164);
        Assert.Equal("Т-Банк", profile.BankName);
        Assert.True(profile.ConsentGiven);
    }

    [Fact]
    public void SettlementDashboard_FormatsPhoneInReadableGroups()
    {
        var trip = new TripService().SetProfile(
            _workspace.Trip,
            new ParticipantProfile("p1", SettlementMode.Sbp, "+79991112233", "Test Bank", true));
        _workspace.UpdateTrip(new ExpenseService().SaveEqualSplit(
            trip,
            "e-1",
            "p1",
            "Lunch",
            10m,
            Currency.RUB,
            new[] { "p1", "p2" }));
        _workspace.SetViewerParticipantId("p2");

        var cut = Render<SettlementDashboard>();
        cut.Find(".transfer-header").Click();

        Assert.Contains("+7 (999) 111-22-33", cut.Markup);
    }

    private static Trip AddExpense(Trip trip, string expenseId, string payerId, params string[] participants)
    {
        return new ExpenseService().SaveEqualSplit(
            trip,
            expenseId,
            payerId,
            "Test expense",
            10m,
            Currency.RUB,
            participants);
    }
}
