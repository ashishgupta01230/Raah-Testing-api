using Binsera.Application.Routes.Services;
using Binsera.Core.Routes.Models.Raah;

namespace Binsera.Routes.Tests;

public class PointMatchServiceTests
{
    private readonly PointMatchService _service = new();

    [Theory]
    [InlineData("Nehru Place", "nehru place", 70, true)]
    [InlineData("Govindpuri", "Govindpure", 70, true)]
    [InlineData("Govindpuri", "Govindpuri Metro", 70, false)]
    public void AreSamePlace_FollowsThresholdAndNumbers(string a, string b, int threshold, bool expected)
    {
        Assert.Equal(expected, _service.AreSamePlace(a, b, threshold));
    }

    [Fact]
    public void AreSamePlace_RequiresExactNumbers()
    {
        Assert.False(_service.AreSamePlace("Sector 62", "Sector 63", 50));
        Assert.True(_service.AreSamePlace("Sector 62", "Sector 62", 100));
    }
}

public class RouteServiceTests
{
    private static SaveRouteRequest ValidDraft() => new()
    {
        StartCityId = 1,
        EndCityId = 2,
        Going = new RouteLegInput
        {
            Points = new[] { "Delhi", "Mathura", "Agra" },
            Days = new[] { "Mon", "Wed" },
            DepartureTime = "09:30"
        },
        SaveAsDraft = true
    };

    [Fact]
    public async Task DraftLifecycle_Activate_Deactivate_Works()
    {
        var fixture = new RouteServiceFixture();
        var service = fixture.CreateService();

        var created = await service.CreateDraftAsync(1, "Tester");
        Assert.True(created.Success);
        Assert.Equal(201, created.StatusCode);
        var routeId = created.Data.RouteId;

        var saved = await service.SaveAsync(1, "Tester", routeId, ValidDraft());
        Assert.True(saved.Success);
        Assert.Equal("Draft", saved.Data.Status);
        Assert.Equal(3, saved.Data.Going.Points.Count);
        Assert.Equal("09:30", saved.Data.Going.DepartureTime);

        var activated = await service.ActivateAsync(1, "Tester", routeId);
        Assert.True(activated.Success);
        Assert.Equal("Active", activated.Data.Status);
        Assert.True(activated.Data.MatchingQueued);
        Assert.True(fixture.Matching.Called);

        var deactivated = await service.DeactivateAsync(1, "Tester", routeId, new DeactivateRouteRequest { Confirm = true });
        Assert.True(deactivated.Success);
        Assert.Equal("Inactive", deactivated.Data.Status);
        Assert.True(deactivated.Data.ConnectionsKept);

        var history = await service.GetHistoryAsync(1, null, 20);
        Assert.True(history.Success);
        Assert.Single(history.Data.Routes);
        Assert.Single(history.Data.Routes[0].Versions);
    }

    [Fact]
    public async Task CreateDraft_ReturnsExistingDraft()
    {
        var service = new RouteServiceFixture().CreateService();

        var first = await service.CreateDraftAsync(1, "Tester");
        var second = await service.CreateDraftAsync(1, "Tester");

        Assert.True(second.Success);
        Assert.Equal(200, second.StatusCode);
        Assert.Equal(first.Data.RouteId, second.Data.RouteId);
    }

    [Fact]
    public async Task CreateDraft_RejectsInactiveMember()
    {
        var fixture = new RouteServiceFixture();
        fixture.MemberStatus.Status = "Inactive";
        var service = fixture.CreateService();

        var result = await service.CreateDraftAsync(1, "Tester");

        Assert.False(result.Success);
        Assert.Equal("MEMBER_NOT_ACTIVE", result.ErrorCode);
    }

    [Fact]
    public async Task Save_RejectsTooFewPoints()
    {
        var service = new RouteServiceFixture().CreateService();
        var routeId = (await service.CreateDraftAsync(1, "Tester")).Data.RouteId;

        var request = ValidDraft();
        request.Going.Points = new[] { "Delhi" };

        var result = await service.SaveAsync(1, "Tester", routeId, request);

        Assert.False(result.Success);
        Assert.Equal("ROUTE_POINT_COUNT", result.ErrorCode);
    }

    [Fact]
    public async Task Save_RejectsDuplicatePlaces()
    {
        var service = new RouteServiceFixture().CreateService();
        var routeId = (await service.CreateDraftAsync(1, "Tester")).Data.RouteId;

        var request = ValidDraft();
        request.Going.Points = new[] { "Govindpuri", "Govindpure", "Agra" };

        var result = await service.SaveAsync(1, "Tester", routeId, request);

        Assert.False(result.Success);
        Assert.Equal("ROUTE_DUPLICATE_POINT", result.ErrorCode);
    }

    [Fact]
    public async Task Save_RejectsLinksAndPhoneNumbers()
    {
        var service = new RouteServiceFixture().CreateService();
        var routeId = (await service.CreateDraftAsync(1, "Tester")).Data.RouteId;

        var linkRequest = ValidDraft();
        linkRequest.Going.Points = new[] { "Delhi", "https://example.com" };
        var linkResult = await service.SaveAsync(1, "Tester", routeId, linkRequest);
        Assert.Equal("ROUTE_POINT_PHONE_OR_LINK", linkResult.ErrorCode);

        var phoneRequest = ValidDraft();
        phoneRequest.Going.Points = new[] { "Delhi", "9876543210" };
        var phoneResult = await service.SaveAsync(1, "Tester", routeId, phoneRequest);
        Assert.Equal("ROUTE_POINT_PHONE_OR_LINK", phoneResult.ErrorCode);
    }

    [Fact]
    public async Task Save_RequiresAtLeastOneDay()
    {
        var service = new RouteServiceFixture().CreateService();
        var routeId = (await service.CreateDraftAsync(1, "Tester")).Data.RouteId;

        var request = ValidDraft();
        request.Going.Days = Array.Empty<string>();

        var result = await service.SaveAsync(1, "Tester", routeId, request);

        Assert.False(result.Success);
        Assert.Equal("ROUTE_DAYS_REQUIRED", result.ErrorCode);
    }

    [Fact]
    public async Task Activate_RejectsRaahiWithoutVehicle()
    {
        var fixture = new RouteServiceFixture();
        fixture.Profile.Value = new Binsera.Core.Routes.Contracts.Gateways.MemberRoleAndVehicle
        {
            JourneyRole = Binsera.Core.Members.Enums.JourneyRole.Raahi,
            VehicleType = null
        };
        var service = fixture.CreateService();
        var routeId = (await service.CreateDraftAsync(1, "Tester")).Data.RouteId;
        await service.SaveAsync(1, "Tester", routeId, ValidDraft());

        var result = await service.ActivateAsync(1, "Tester", routeId);

        Assert.False(result.Success);
        Assert.Equal("ROUTE_INCOMPLETE", result.ErrorCode);
    }

    [Fact]
    public async Task ActiveEdit_CreatesNewVersion()
    {
        var fixture = new RouteServiceFixture();
        var service = fixture.CreateService();
        var routeId = (await service.CreateDraftAsync(1, "Tester")).Data.RouteId;
        await service.SaveAsync(1, "Tester", routeId, ValidDraft());
        await service.ActivateAsync(1, "Tester", routeId);

        var edit = ValidDraft();
        edit.Going.Points = new[] { "Delhi", "Agra" };
        var result = await service.SaveAsync(1, "Tester", routeId, edit);

        Assert.True(result.Success);
        Assert.Equal(2, result.Data.VersionNo);
        Assert.Equal("Active", result.Data.Status);
    }
}
