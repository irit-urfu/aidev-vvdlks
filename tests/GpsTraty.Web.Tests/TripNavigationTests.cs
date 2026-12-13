using Bunit;
using GpsTraty.Web.Components.Layout;
using GpsTraty.Web.State;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace GpsTraty.Web.Tests;

public sealed class TripNavigationTests : BunitContext
{
    public TripNavigationTests()
    {
        Services.AddScoped<TripWorkspaceState>();
    }

    [Fact]
    public void MainLayoutShowsGlobalAndSelectedTripNavigationTogether()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/home");

        var cut = Render<MainLayout>(parameters => parameters.Add(
            layout => layout.Body,
            builder => builder.AddMarkupContent(0, "<p>Trip content</p>")));

        Assert.Contains("Поездки", cut.Markup);
        Assert.Contains("Профиль", cut.Markup);
        Assert.Contains("Расходы", cut.Markup);
        Assert.Contains("Группа", cut.Markup);
        Assert.Contains("Баланс", cut.Markup);
    }
}
