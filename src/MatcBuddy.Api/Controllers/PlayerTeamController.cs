using MatcBuddy.Api.Model;
using MatcBuddy.Business.Abstract;
using MatcBuddy.Entities.Entity;
using MatcBuddy.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MatcBuddy.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PlayerTeamController : ControllerBase
    {
        private readonly IPlayerTeamService _playerTeamService;
        private readonly ITeamService _teamService;
        private readonly ISocialService _socialService;
        private readonly IInviteService _inviteService;
        public PlayerTeamController(IPlayerTeamService playerTeamService, ITeamService teamService, ISocialService socialService, IInviteService inviteService)
        {
            _inviteService = inviteService;
            _playerTeamService = playerTeamService;
            _teamService = teamService;
            _socialService = socialService;
        }

        [HttpPost("SavePLayerTeam")]
        public IActionResult SavePLayerTeam(PlayerTeamModel playerTeamModel)
        {
            // Takıma kimse rızası olmadan eklenmez: admin dışında bu uç davet gönderir (InviteToTeam kuralları:
            // davet eden takım üyesi olmalı; kişi kendini davet edemez, takıma katılmak için davet almalıdır).
            var me = User.GetPlayerId();
            if (!User.IsAdmin())
            {
                var invite = _inviteService.InviteToTeam(me, playerTeamModel.TeamId, new List<int> { playerTeamModel.PlayerId });
                return this.ToHttp(invite, invite.Success
                    ? new { Success = true, invite.Message, invite.Data.Invited, invite.Data.Skipped }
                    : null);
            }
            // İşletme hesapları takıma eklenemez
            if (_socialService.OwnerIds(new[] { playerTeamModel.PlayerId }).Count > 0)
            {
                return this.BadRequestError(ErrorCodes.Team.OwnerNotAllowed);
            }
            if (_teamService.IsPlayerInTeam(playerTeamModel.TeamId, playerTeamModel.PlayerId))
            {
                return this.BadRequestError(ErrorCodes.Team.PlayerAlreadyInTeam);
            }

            var playerTeam = new PlayerTeam()
            {
                PlayerId = playerTeamModel.PlayerId,
                TeamId = playerTeamModel.TeamId,
            };
            var result = _playerTeamService.Add(playerTeam);
            if (result.Success)
            {
                return Ok(result);
            }
            return this.ToHttp(result);
        }
    }
}
