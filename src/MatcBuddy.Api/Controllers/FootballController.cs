using MatcBuddy.Api.Infrastructure;
using MatcBuddy.Api.Model;
using MatcBuddy.Api.Security;
using MatcBuddy.Api.Services.Football;
using MatcBuddy.Core.Errors;
using MatcBuddy.Core.Utilities;
using MatcBuddy.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MatcBuddy.Api.Controllers
{
    /// <summary>Tuttuğum takım: Süper Lig fikstürü, sonuçları ve puan tablosu (docs/football-api.md). Ücretsiz veri.</summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class FootballController : ControllerBase
    {
        private static readonly StringComparer TrName = StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true);
        private readonly FootballStore _store;

        public FootballController(FootballStore store)
        {
            _store = store;
        }

        /// <summary>Seçilebilecek kulüpler (bu sezon Süper Lig'de oynayanlar).</summary>
        [AllowAnonymous] // kayıt ekranında da seçilebilir
        [HttpGet("Clubs")]
        public ActionResult<FootballClubsDto> Clubs()
        {
            var s = _store.Current;
            return new FootballClubsDto
            {
                Ready = s.Ready,
                Season = s.Ready ? s.Season : null,
                Clubs = s.Clubs.Values.OrderBy(c => c.Name, TrName).Select(ToDto).ToList(),
            };
        }

        /// <summary>Oyuncunun tuttuğu takımın özeti. Takım seçilmemişse club: null.</summary>
        [HttpGet("MyClub")]
        public async Task<ActionResult<MyClubDto>> MyClub(CancellationToken ct)
        {
            var me = User.GetPlayerId();
            using var context = new MatcBuddyContext();
            var fav = await context.Players.AsNoTracking().Where(p => p.PlayerId == me)
                .Select(p => new { p.FavoriteClubId, p.FavoriteClubName }).FirstOrDefaultAsync(ct);
            if (fav == null) return this.NotFoundError(ErrorCodes.Player.NotFound);

            var s = _store.Current;
            if (string.IsNullOrEmpty(fav.FavoriteClubId))
                return new MyClubDto { Ready = s.Ready, Season = s.Ready ? s.Season : null };

            var club = s.Clubs.TryGetValue(fav.FavoriteClubId, out var c)
                ? c
                : new FootballClub(fav.FavoriteClubId, fav.FavoriteClubName ?? string.Empty, null, null);
            return FootballStats.ForClub(s, club, TurkeyClock.Now);
        }

        /// <summary>Herhangi bir kulübün özeti (puan durumundan açılır): son maçlar, fikstür, tablo.</summary>
        [HttpGet("Club")]
        public ActionResult<MyClubDto> Club([FromQuery] string? id)
        {
            var s = _store.Current;
            if (!s.Ready) return this.Error(StatusCodes.Status503ServiceUnavailable, ErrorCodes.Football.NotReady,
                MatcBuddy.Core.Localization.Msg.Get(ErrorCodes.Football.NotReady));
            if (string.IsNullOrWhiteSpace(id) || !s.Clubs.TryGetValue(id.Trim(), out var club))
                return this.NotFoundError(ErrorCodes.Football.ClubNotFound);
            return FootballStats.ForClub(s, club, TurkeyClock.Now);
        }

        /// <summary>Tuttuğu takımı seç / kaldır (clubId: null).</summary>
        [HttpPut("MyClub")]
        public async Task<ActionResult<MyClubDto>> SetMyClub([FromBody] SetMyClubRequest request, CancellationToken ct)
        {
            var me = User.GetPlayerId();
            var clubId = request?.ClubId?.Trim();
            FootballClub? club = null;
            if (!string.IsNullOrEmpty(clubId))
            {
                var s = _store.Current;
                if (!s.Ready) return this.Error(StatusCodes.Status503ServiceUnavailable, ErrorCodes.Football.NotReady,
                    MatcBuddy.Core.Localization.Msg.Get(ErrorCodes.Football.NotReady));
                if (!s.Clubs.TryGetValue(clubId, out club)) return this.BadRequestError(ErrorCodes.Football.ClubNotFound);
            }

            using (var context = new MatcBuddyContext())
            {
                var player = await context.Players.FirstOrDefaultAsync(p => p.PlayerId == me, ct);
                if (player == null) return this.NotFoundError(ErrorCodes.Player.NotFound);
                player.FavoriteClubId = club?.Id;
                player.FavoriteClubName = club?.Name;
                await context.SaveChangesAsync(ct);
            }
            return await MyClub(ct);
        }

        private static FootballClubDto ToDto(FootballClub c) => new() { Id = c.Id, Name = c.Name, Colour1 = c.Colour1, Colour2 = c.Colour2, Badge = c.Badge };
    }
}
