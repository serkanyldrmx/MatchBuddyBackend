using MatcBuddy.Api.Model;
using MatcBuddy.Business.Abstract;
using MatcBuddy.Api.Security;
using Microsoft.AspNetCore.Authorization;
using MatcBuddy.Entities.DTOs;
using MatcBuddy.Entities.Entity;
using Microsoft.AspNetCore.Mvc;

namespace MatcBuddy.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TeamController : ControllerBase
    {
        ITeamService _teamService;
        IPlayerTeamService _playerTeamService;
        ISocialService _socialService;
        IInviteService _inviteService;

        public TeamController(ITeamService teamService, IPlayerTeamService playerTeamService, ISocialService socialService, IInviteService inviteService)
        {
            _inviteService = inviteService;
            _teamService = teamService;
            _playerTeamService = playerTeamService;
            _socialService = socialService;
        }

        private const string OwnerNotAllowed = ErrorCodes.Team.OwnerNotAllowed;

        [HttpPost("SaveTeam")]
        public IActionResult SaveTeam(TeamModel teamModel)
        {
            // İşletme hesabı takım kuramaz, takıma eklenemez (docs/venues-api.md)
            if (User.IsOwner())
                return this.ForbiddenError(ErrorCodes.Team.OwnerCannotCreate);
            if (teamModel.PlayerId != null && _socialService.OwnerIds(teamModel.PlayerId).Count > 0)
                return this.BadRequestError(OwnerNotAllowed);

            var team = new Team
            {
                TeamName = teamModel.TeamName,
            };
            var me = User.GetPlayerId();
            var result = _teamService.Add(team, me);
            if (result.Success)
            {
                // Kurucu takıma doğrudan girer; seçilen diğer oyunculara takım daveti gider (kabul edenler katılır)
                var creatorRow = _playerTeamService.Add(new PlayerTeam { PlayerId = me, TeamId = team.TeamId });
                if (!creatorRow.Success) return this.ToHttp(creatorRow);

                var others = (teamModel.PlayerId ?? new List<int>()).Where(id => id != me).Distinct().ToList();
                var invited = 0;
                if (others.Count > 0)
                {
                    var invite = _inviteService.InviteToTeam(me, team.TeamId, others);
                    if (invite.Success) invited = invite.Data?.Invited ?? 0;
                }
                return Ok(new { success = true, message = result.Message, teamId = team.TeamId, invited });
            }
            return this.ToHttp(result);
        }

        [HttpPost("SaveTeamByPlayerId")]
        public IActionResult SaveTeamByPlayerId(TeamPlayerIdModel playerIdModel)
        {
            if (playerIdModel.PlayerIds != null && playerIdModel.TeamId > 0)
            {
                // Takım kadrosunu düzenleme: kurucu (kurucusu bilinmeyen eski takımlarda her üye) veya admin
                if (!User.IsAdmin() && !_teamService.CanManage(playerIdModel.TeamId, User.GetPlayerId()))
                {
                    return this.ForbiddenError(ErrorCodes.Team.CreatorOnly);
                }
                if (_socialService.OwnerIds(playerIdModel.PlayerIds).Count > 0)
                {
                    return this.BadRequestError(OwnerNotAllowed);
                }

                var requested = playerIdModel.PlayerIds.Distinct().ToList();
                if (User.IsAdmin())
                {
                    // Admin kadroyu doğrudan düzenleyebilir
                    var direct = _teamService.AddPlayerById(requested, playerIdModel.TeamId);
                    if (!direct.Success) return this.ToHttp(direct);
                    return Ok(new { success = true, invited = 0 });
                }

                // Listeden çıkarılan üyeler takımdan çıkar; listedeki yeni oyunculara davet gider (rızaları olmadan eklenmez)
                var members = requested.Where(id => _teamService.IsPlayerInTeam(playerIdModel.TeamId, id)).ToList();
                var newcomers = requested.Except(members).ToList();
                var result1 = _teamService.AddPlayerById(members, playerIdModel.TeamId);
                if (!result1.Success)
                {
                    return this.ToHttp(result1);
                }

                var invited = 0;
                if (newcomers.Count > 0)
                {
                    var invite = _inviteService.InviteToTeam(User.GetPlayerId(), playerIdModel.TeamId, newcomers);
                    if (invite.Success) invited = invite.Data?.Invited ?? 0;
                }
                return Ok(new { success = true, invited });
            }
            else
            {
                return this.BadRequestError(ErrorCodes.Team.PlayerIdsOrTeamIdRequired);
            }
        }


        //Maç silmek için
        [HttpPost("DeleteTeam")]
        public IActionResult DeleteTeam(int teamId)
        {
            // Takım silme: kurucu (kurucusu bilinmeyen eski takımlarda her üye) veya admin
            if (!User.IsAdmin() && !_teamService.CanManage(teamId, User.GetPlayerId()))
            {
                return this.ForbiddenError(ErrorCodes.Team.CreatorOnly);
            }

            var team = new Team()
            {
                TeamId = teamId,
            };
            var result = _teamService.Delete(team);
            if (result.Success)
            {
                return Ok(result);
            }
            return this.ToHttp(result);
        }

        // Takımdan ayrıl: kurucu ayrılırsa kuruculuk takımdaki en eski oyuncuya geçer
        [HttpPost("LeaveTeam")]
        public IActionResult LeaveTeam(int teamId)
        {
            var result = _teamService.Leave(teamId, User.GetPlayerId());
            return result.Success ? Ok(result) : this.ToHttp(result);
        }

        [HttpGet("GetTeamList")]
        public List<GetTeamAndPlayer> GetTeamList()
        {
            var result = _teamService.GetTeamAndPlayer();
            return result.Data;
        }
    }
}
