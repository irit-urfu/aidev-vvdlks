using GpsTraty.Web.State;

namespace GpsTraty.Web.Tests;

public sealed class TripCreationTests
{
    [Fact]
    public void CreateTrip_UsesEnteredTitleAndAdministrator()
    {
        var workspace = new TripWorkspaceState();

        workspace.CreateTrip("Казань 2026", "Мария");

        Assert.Equal("Казань 2026", workspace.Trip.Title);
        Assert.Equal("Мария", workspace.Trip.Participants.Single().DisplayName);
        Assert.Equal(workspace.Trip.AdministratorParticipantId, workspace.ViewerParticipantId);
    }

    [Fact]
    public void CreateTrip_RejectsInvalidTitle()
    {
        var workspace = new TripWorkspaceState();

        Assert.Throws<ArgumentException>(() => workspace.CreateTrip(" ", "Мария"));
    }
}
