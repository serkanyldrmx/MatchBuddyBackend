using MatcBuddy.Core.Utilities.Results;
using MatcBuddy.Entities.DTOs;

namespace MatcBuddy.Business.Abstract
{
    /// <summary>Turnuvalar / ligler (docs/tournaments-api.md).</summary>
    public interface ITournamentService
    {
        List<TournamentSummaryDto> List(int me, int? status);
        OperationResult<TournamentDetailDto> Detail(int me, bool isAdmin, int tournamentId);
        OperationResult<int> Create(int me, TournamentCreateInput input);
        OperationResult<bool> RegisterTeam(int me, int tournamentId, int teamId);
        OperationResult<bool> WithdrawTeam(int me, bool isAdmin, int tournamentId, int teamId);
        OperationResult<bool> Start(int me, bool isAdmin, int tournamentId);
        OperationResult<bool> SubmitResult(int me, bool isAdmin, int fixtureId, int? homeScore, int? awayScore, int? winnerTeamId);
        OperationResult<bool> UpdateFixtureDate(int me, bool isAdmin, int fixtureId, DateTime? matchDate);
        OperationResult<bool> Delete(int me, bool isAdmin, int tournamentId);
        OperationResult<bool> RespondTeam(int me, bool isAdmin, int tournamentId, int teamId, bool approve);
        OperationResult<bool> ChangeStadium(int me, bool isAdmin, int tournamentId, int? stadiumId);
        List<TournamentStadiumRequestDto> StadiumRequests(int me, int? approval);
        OperationResult<bool> RespondStadium(int me, int tournamentId, bool approve, string? reason);
    }
}
