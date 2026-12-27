using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Outbreak.Api.Controllers;
using Outbreak.Api.DTOs.Matches;
using Outbreak.Api.Services;

namespace Outbreak.Api.Tests;

public class Report5BackendApiTests
{
    private sealed class StubAuthenticator(string? uid) : IRequestAuthenticator
    {
        public Task<string?> AuthenticateAsync(HttpRequest request) => Task.FromResult(uid);
    }

    private sealed class StubMatchService : IMatchHistoryService
    {
        public SubmitMatchRequest? Submitted;
        public string? SubmittedBy;
        public int? RequestedLimit;
        public Exception? Throw;

        public Task<SubmitMatchResponse> SubmitMatchAsync(string submittedByUid, SubmitMatchRequest request)
        {
            if (Throw is not null) throw Throw;
            Submitted = request;
            SubmittedBy = submittedByUid;
            return Task.FromResult(new SubmitMatchResponse(true, false, request.MatchId, 1, "Match saved."));
        }

        public Task<PlayerMatchHistoryResponse> GetPlayerMatchesAsync(string uid, int limit) =>
            Task.FromResult(new PlayerMatchHistoryResponse(1000, 0, 0, new()));

        public Task<List<AdminMatchSummaryDto>> GetAdminMatchesAsync(int limit)
        {
            RequestedLimit = limit;
            return Task.FromResult(new List<AdminMatchSummaryDto>
            {
                new("m1", "Map_1", "Map One", "Standard", "Survivor", "VaccineDelivered", 485, 4, 2, 1, 0.67, null, null, null)
            });
        }
    }

    private static DefaultHttpContext HttpWith(string? authorization = null, string? uid = null, string? session = null)
    {
        var ctx = new DefaultHttpContext();
        if (authorization is not null) ctx.Request.Headers.Authorization = authorization;
        if (uid is not null) ctx.Request.Headers["X-User-Uid"] = uid;
        if (session is not null) ctx.Request.Headers["X-Session-Id"] = session;
        return ctx;
    }

    private static MatchesController MatchesWith(string? authedUid, StubMatchService svc) =>
        new(svc, new StubAuthenticator(authedUid), NullLogger<MatchesController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

    private static SubmitMatchRequest SampleMatch() => new()
    {
        MatchId = "match_1",
        WinningFaction = "Survivor",
        DurationSeconds = 300,
        Players = new() { new() { Uid = "u1", StartingRole = "Survivor", Outcome = "Won" } }
    };

    private static FirebaseRequestAuthenticator RealAuthenticator() =>
        new(null!, null!, NullLogger<FirebaseRequestAuthenticator>.Instance);

    [Fact]
    public async Task TC11_1_MissingAuthorizationHeader_YieldsNoUid() =>
        Assert.Null(await RealAuthenticator().AuthenticateAsync(HttpWith().Request));

    [Theory]
    [InlineData("Bearer forged.jwt.token")]
    [InlineData("Bearer ")]
    [InlineData("Basic dXNlcjpwYXNz")]
    public async Task TC11_1_ForgedOrMalformedBearer_YieldsNoUid(string header) =>
        Assert.Null(await RealAuthenticator().AuthenticateAsync(HttpWith(header).Request));

    [Fact]
    public async Task TC11_1_SubmitMatch_Unauthenticated_Returns401()
    {
        var svc = new StubMatchService();
        var result = await MatchesWith(null, svc).SubmitMatch(SampleMatch());

        Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.Null(svc.Submitted);
    }

    [Fact]
    public async Task TC11_1_GetMyMatches_Unauthenticated_Returns401() =>
        Assert.IsType<UnauthorizedObjectResult>(await MatchesWith(null, new StubMatchService()).GetMyMatches());

    [Fact]
    public async Task TC11_1_GetMyMatches_ValidIdentity_Returns200()
    {
        var result = await MatchesWith("u1", new StubMatchService()).GetMyMatches();

        Assert.Equal(StatusCodes.Status200OK, Assert.IsType<OkObjectResult>(result).StatusCode);
    }

    [Fact]
    public void TC11_1_AdminController_RequiresAdminOrManagerRole()
    {
        var attr = typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attr);
        Assert.Contains("admin", attr.Roles!, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("player", attr.Roles!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TC11_2_GameItemsEndpoint_IsGetAndAnonymous()
    {
        var method = typeof(AdminController).GetMethod(nameof(AdminController.GetGameItems))!;

        Assert.NotNull(method.GetCustomAttribute<HttpGetAttribute>());
        Assert.Equal("game/items", method.GetCustomAttribute<HttpGetAttribute>()!.Template);
        Assert.NotNull(method.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact]
    public void TC11_2_ItemCatalogue_InheritsAdminAuthorization()
    {
        var method = typeof(AdminController).GetMethod(nameof(AdminController.GetItems))!;

        Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.NotNull(typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>());
    }

    [Theory]
    [InlineData(typeof(CreateItemRequest))]
    [InlineData(typeof(UpdateItemRequest))]
    public void TC11_2_ItemRequestModels_ExposeSpawnRateAndMaxCount(Type model)
    {
        Assert.Equal(typeof(double), model.GetProperty("SpawnRate")!.PropertyType);
        Assert.Equal(typeof(int), model.GetProperty("MaxCount")!.PropertyType);
    }

    [Fact]
    public void TC11_2_GameItemsEndpoint_AcceptsOptionalMapIdFilter()
    {
        var method = typeof(AdminController).GetMethod(nameof(AdminController.GetGameItems))!;
        var mapIdParam = Assert.Single(method.GetParameters());

        Assert.Equal("mapId", mapIdParam.Name);
        Assert.Equal(typeof(string), mapIdParam.ParameterType);
        Assert.NotNull(mapIdParam.GetCustomAttribute<FromQueryAttribute>());
    }

    [Fact]
    public async Task TC11_3_SubmitMatch_ForwardsTelemetryUnderAuthenticatedUid()
    {
        var svc = new StubMatchService();
        var request = SampleMatch();

        var result = await MatchesWith("host-uid", svc).SubmitMatch(request);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.True(Assert.IsType<SubmitMatchResponse>(ok.Value).Success);
        Assert.Equal("host-uid", svc.SubmittedBy);
        Assert.Same(request, svc.Submitted);
    }

    [Fact]
    public async Task TC11_3_SubmitMatch_ValidationFailure_Returns400()
    {
        var svc = new StubMatchService { Throw = new MatchValidationException("bad") };

        Assert.IsType<BadRequestObjectResult>(await MatchesWith("host-uid", svc).SubmitMatch(SampleMatch()));
    }

    [Fact]
    public async Task TC11_3_SubmitMatch_StorageFailure_Returns500()
    {
        var svc = new StubMatchService { Throw = new InvalidOperationException("firestore down") };

        var result = await MatchesWith("host-uid", svc).SubmitMatch(SampleMatch());

        Assert.Equal(StatusCodes.Status500InternalServerError, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public void TC11_3_BuildPlayerDocument_PersistsRolesAndOutcome()
    {
        var player = new SubmitMatchPlayerDto { Uid = "u1", StartingRole = "Survivor", FinalRole = "Infected", Outcome = "Won" };

        var doc = MatchHistoryDocumentMapper.BuildPlayerDocument(player, "Won", 10);

        Assert.Equal("Survivor", doc["startingRole"]);
        Assert.Equal("Infected", doc["finalRole"]);
        Assert.Equal("Won", doc["outcome"]);
        Assert.Equal(10, doc["coinsAwarded"]);
    }

    [Fact]
    public void TC12_2_AdminMatches_IsGetAndNotAnonymous()
    {
        var method = typeof(AdminController).GetMethod(nameof(AdminController.GetMatches))!;

        Assert.Equal("matches", method.GetCustomAttribute<HttpGetAttribute>()!.Template);
        Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact]
    public async Task TC12_2_GetMatches_ReturnsTelemetrySummaries()
    {
        var svc = new StubMatchService();
        var controller = new AdminController(null!, null!, svc, null!, null!, null!, NullLogger<AdminController>.Instance);

        var ok = Assert.IsType<OkObjectResult>(await controller.GetMatches(50));

        var item = Assert.Single(Assert.IsType<List<AdminMatchSummaryDto>>(ok.Value));
        Assert.Equal(50, svc.RequestedLimit);
        Assert.Equal(4, item.PlayerCount);
        Assert.Equal(485, item.DurationSeconds);
        Assert.Equal("Survivor", item.WinningFaction);
    }

    [Fact]
    public async Task TC12_2_GetMatches_UsesDefaultLimitWhenOmitted()
    {
        var svc = new StubMatchService();
        var controller = new AdminController(null!, null!, svc, null!, null!, null!, NullLogger<AdminController>.Instance);

        var ok = Assert.IsType<OkObjectResult>(await controller.GetMatches());

        Assert.Equal(20, svc.RequestedLimit);
        Assert.Single(Assert.IsType<List<AdminMatchSummaryDto>>(ok.Value));
    }
}
