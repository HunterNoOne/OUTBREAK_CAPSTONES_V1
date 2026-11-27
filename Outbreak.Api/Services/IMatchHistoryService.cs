using Outbreak.Api.DTOs.Matches;

namespace Outbreak.Api.Services;

public interface IMatchHistoryService
{
    Task<SubmitMatchResponse> SubmitMatchAsync(string submittedByUid, SubmitMatchRequest request);

    Task<PlayerMatchHistoryResponse> GetPlayerMatchesAsync(string uid, int limit);

    Task<List<AdminMatchSummaryDto>> GetAdminMatchesAsync(int limit);
}
