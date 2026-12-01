using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Outbreak.Api.Controllers;
using Outbreak.Api.DTOs.Matches;
using Outbreak.Api.Services;

namespace Outbreak.Api.Tests;

/// <summary>Report 5 backend/AdminWeb cases: TC-11.1, TC-11.2, TC-11.3, TC-12.2.</summary>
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

    // ── TC-11.1 JWT Bearer Token Security ───────────────────────────────────

    private static FirebaseRequestAuthenticator RealAuthenticator() =>
        new(null!, NullLogger<FirebaseRequestAuthenticator>.Instance);

    [Fact] // TC-11.1 step 1: no Authorization header -> no identity
    public async Task TC11_1_MissingAuthorizationHeader_YieldsNoUid() =>
        Assert.Null(await RealAuthenticator().AuthenticateAsync(HttpWith().Request));

    [Theory] // TC-11.1 step 2: forged / malformed bearer token -> no identity
    [InlineData("Bearer forged.jwt.token")]
    [InlineData("Bearer ")]
    [InlineData("Basic dXNlcjpwYXNz")]
    public async Task TC11_1_ForgedOrMalformedBearer_YieldsNoUid(string header) =>
        Assert.Null(await RealAuthenticator().AuthenticateAsync(HttpWith(header).Request));

    [Fact] // TC-11.1: unauthenticated -> HTTP 401 on submit
    public async Task TC11_1_SubmitMatch_Unauthenticated_Returns401()
    {
        var svc = new StubMatchService();
        var result = await MatchesWith(null, svc).SubmitMatch(SampleMatch());

        Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.Null(svc.Submitted);
    }

    [Fact] // TC-11.1: unauthenticated -> HTTP 401 on history read
    public async Task TC11_1_GetMyMatches_Unauthenticated_Returns401() =>
        Assert.IsType<UnauthorizedObjectResult>(await MatchesWith(null, new StubMatchService()).GetMyMatches());

    [Fact] // TC-11.1 step 3: valid credentials -> HTTP 200
    public async Task TC11_1_GetMyMatches_ValidIdentity_Returns200()
    {
        var result = await MatchesWith("u1", new StubMatchService()).GetMyMatches();

        Assert.Equal(StatusCodes.Status200OK, Assert.IsType<OkObjectResult>(result).StatusCode);
    }

    [Fact] // TC-11.1: AdminWeb API requires an admin/manager role at class level
    public void TC11_1_AdminController_RequiresAdminOrManagerRole()
    {
        var attr = typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attr);
        Assert.Contains("admin", attr.Roles!, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("player", attr.Roles!, StringComparison.OrdinalIgnoreCase);
    }

    // ── TC-11.2 Dynamic Loot Table & Item Config ────────────────────────────

    [Fact] // TC-11.2: Unity loot config endpoint is a GET, reachable with or without token
    public void TC11_2_GameItemsEndpoint_IsGetAndAnonymous()
    {
        var method = typeof(AdminController).GetMethod(nameof(AdminController.GetGameItems))!;

        Assert.NotNull(method.GetCustomAttribute<HttpGetAttribute>());
        Assert.Equal("game/items", method.GetCustomAttribute<HttpGetAttribute>()!.Template);
        Assert.NotNull(method.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact] // TC-11.2: full item catalogue (with spawnRate) is NOT anonymous
    public void TC11_2_ItemCatalogue_InheritsAdminAuthorization()
    {
        var method = typeof(AdminController).GetMethod(nameof(AdminController.GetItems))!;

        Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.NotNull(typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>());
    }

    [Theory] // TC-11.2: item config write models carry the spawnRate (drop rate) the schema requires
    [InlineData(typeof(CreateItemRequest))]
    [InlineData(typeof(UpdateItemRequest))]
    public void TC11_2_ItemRequestModels_ExposeSpawnRateAndMaxCount(Type model)
    {
        Assert.Equal(typeof(double), model.GetProperty("SpawnRate")!.PropertyType);
        Assert.Equal(typeof(int), model.GetProperty("MaxCount")!.PropertyType);
    }

    // Report 5 specifies GET /api/items/spawn-config returning a normalized probability distribution.
    // Neither exists in Outbreak.Api (see GetGameItems: raw per-item spawnRate, no normalization).
    [Fact(Skip = "TC-11.2 gap: GET /api/items/spawn-config not implemented; loot rates are not normalized.")]
    public void TC11_2_SpawnConfigEndpoint_ReturnsNormalizedDistribution() { }

    // ── TC-11.3 Match History Telemetry Logging Integrity ───────────────────

    [Fact] // TC-11.3: authenticated host submission is forwarded intact under the caller's uid
    public async Task TC11_3_SubmitMatch_ForwardsTelemetryUnderAuthenticatedUid()
    {
        var svc = new StubMatchService();
        var request = SampleMatch();

        var result = await MatchesWith("host-uid", svc).SubmitMatch(request);

        // NOTE: Report 5 expects HTTP 201 Created; the controller returns 200 OK (reported to coordinator).
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.True(Assert.IsType<SubmitMatchResponse>(ok.Value).Success);
        Assert.Equal("host-uid", svc.SubmittedBy);
        Assert.Same(request, svc.Submitted);
    }

    [Fact] // TC-11.3: invalid telemetry is rejected with 400, never persisted
    public async Task TC11_3_SubmitMatch_ValidationFailure_Returns400()
    {
        var svc = new StubMatchService { Throw = new MatchValidationException("bad") };

        Assert.IsType<BadRequestObjectResult>(await MatchesWith("host-uid", svc).SubmitMatch(SampleMatch()));
    }

    [Fact] // TC-11.3: storage failure surfaces as 500
    public async Task TC11_3_SubmitMatch_StorageFailure_Returns500()
    {
        var svc = new StubMatchService { Throw = new InvalidOperationException("firestore down") };

        var result = await MatchesWith("host-uid", svc).SubmitMatch(SampleMatch());

        Assert.Equal(StatusCodes.Status500InternalServerError, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact] // TC-11.3: persisted document stores duration, winner and participant roles
    public void TC11_3_BuildPlayerDocument_PersistsRolesAndOutcome()
    {
        var player = new SubmitMatchPlayerDto { Uid = "u1", StartingRole = "Survivor", FinalRole = "Infected", Outcome = "Won" };

        var doc = MatchHistoryDocumentMapper.BuildPlayerDocument(player, "Won", 10);

        Assert.Equal("Survivor", doc["startingRole"]);
        Assert.Equal("Infected", doc["finalRole"]);
        Assert.Equal("Won", doc["outcome"]);
        Assert.Equal(10, doc["coinsAwarded"]);
    }

    // ── TC-12.2 Admin Web Live Match Telemetry (data API) ───────────────────

    [Fact] // TC-12.2: GET api/admin/matches is guarded by the admin-only class policy
    public void TC12_2_AdminMatches_IsGetAndNotAnonymous()
    {
        var method = typeof(AdminController).GetMethod(nameof(AdminController.GetMatches))!;

        Assert.Equal("matches", method.GetCustomAttribute<HttpGetAttribute>()!.Template);
        Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact] // TC-12.2: returns match count, player count, duration, winner for the dashboard
    public async Task TC12_2_GetMatches_ReturnsTelemetrySummaries()
    {
        var svc = new StubMatchService();
        var controller = new AdminController(null!, null!, svc, NullLogger<AdminController>.Instance);

        var ok = Assert.IsType<OkObjectResult>(await controller.GetMatches(50));

        var item = Assert.Single(Assert.IsType<List<AdminMatchSummaryDto>>(ok.Value));
        Assert.Equal(50, svc.RequestedLimit);
        Assert.Equal(4, item.PlayerCount);
        Assert.Equal(485, item.DurationSeconds);
        Assert.Equal("Survivor", item.WinningFaction);
    }

    // Report 5 expects real-time server health and per-player latency; the API only serves finished matches.
    [Fact(Skip = "TC-12.2 gap: no live/active-match, server-health or latency endpoint in Outbreak.Api.")]
    public void TC12_2_ActiveMatches_ExposeLiveHealthAndLatency() { }
}
