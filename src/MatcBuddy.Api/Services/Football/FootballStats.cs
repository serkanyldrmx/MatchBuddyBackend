using MatcBuddy.Api.Model;

namespace MatcBuddy.Api.Services.Football
{
    /// <summary>
    /// Maç listesinden puan tablosu ve takım özeti üretir. Ücretsiz veri planı tam tabloyu vermediği için tablo
    /// oynanmış maçlardan hesaplanır: puan, averaj, atılan gol, ad sırası (ikili averaj uygulanmaz).
    /// </summary>
    public static class FootballStats
    {
        private static readonly StringComparer TrName = StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true);

        public static List<FootballStandingDto> Table(IEnumerable<FootballEvent> events, IReadOnlyDictionary<string, FootballClub>? clubs = null)
        {
            var rows = new Dictionary<string, FootballStandingDto>();
            FootballStandingDto Row(string id, string name)
            {
                if (!rows.TryGetValue(id, out var r))
                {
                    FootballClub? c = null;
                    clubs?.TryGetValue(id, out c);
                    rows[id] = r = new FootballStandingDto { ClubId = id, Name = c?.Name ?? name, Badge = c?.Badge };
                }
                return r;
            }

            var list = events.ToList();
            // Henüz maç oynamamış takımlar da tabloda görünsün
            foreach (var e in list) { Row(e.HomeId, e.HomeName); Row(e.AwayId, e.AwayName); }

            foreach (var e in list.Where(e => e.IsFinished).OrderBy(e => e.Kickoff))
            {
                var h = Row(e.HomeId, e.HomeName);
                var a = Row(e.AwayId, e.AwayName);
                int hs = e.HomeScore!.Value, aw = e.AwayScore!.Value;
                h.Played++; a.Played++;
                h.GoalsFor += hs; h.GoalsAgainst += aw;
                a.GoalsFor += aw; a.GoalsAgainst += hs;
                if (hs > aw) { h.Win++; a.Loss++; h.Points += 3; AddForm(h, "W"); AddForm(a, "L"); }
                else if (hs < aw) { a.Win++; h.Loss++; a.Points += 3; AddForm(h, "L"); AddForm(a, "W"); }
                else { h.Draw++; a.Draw++; h.Points++; a.Points++; AddForm(h, "D"); AddForm(a, "D"); }
            }

            var ordered = rows.Values
                .OrderByDescending(r => r.Points)
                .ThenByDescending(r => r.GoalDifference)
                .ThenByDescending(r => r.GoalsFor)
                .ThenBy(r => r.Name, TrName)
                .ToList();
            for (var i = 0; i < ordered.Count; i++) ordered[i].Rank = i + 1;
            return ordered;
        }

        private static void AddForm(FootballStandingDto row, string result)
        {
            row.Form.Add(result);
            if (row.Form.Count > 5) row.Form.RemoveAt(0);
        }

        public static FootballMatchDto ToMatch(FootballEvent e, string clubId)
        {
            var isHome = e.HomeId == clubId;
            string? result = null;
            if (e.IsFinished)
            {
                int mine = isHome ? e.HomeScore!.Value : e.AwayScore!.Value;
                int theirs = isHome ? e.AwayScore!.Value : e.HomeScore!.Value;
                result = mine > theirs ? "W" : mine < theirs ? "L" : "D";
            }
            return new FootballMatchDto
            {
                Id = e.Id, Round = e.Round, Kickoff = e.Kickoff,
                HomeId = e.HomeId, HomeName = e.HomeName, AwayId = e.AwayId, AwayName = e.AwayName,
                HomeBadge = e.HomeBadge, AwayBadge = e.AwayBadge,
                HomeScore = e.HomeScore, AwayScore = e.AwayScore, IsHome = isHome, IsLive = e.IsLive, Result = result,
            };
        }

        /// <summary>Takım özeti: son <paramref name="lastCount"/> oynanmış maç (yeniden eskiye), sıradaki maçlar ve tablo.</summary>
        public static MyClubDto ForClub(FootballSnapshot snapshot, FootballClub club, DateTime now, int lastCount = 5, int nextCount = 3)
        {
            var dto = new MyClubDto
            {
                Club = new FootballClubDto { Id = club.Id, Name = club.Name, Colour1 = club.Colour1, Colour2 = club.Colour2, Badge = club.Badge },
                Ready = snapshot.Ready,
                Season = snapshot.Ready ? snapshot.Season : null,
                UpdatedAt = snapshot.Ready ? snapshot.UpdatedAt : null,
            };
            if (!snapshot.Ready) return dto;

            var mine = snapshot.Events.Where(e => e.Involves(club.Id)).ToList();
            dto.Last = mine.Where(e => e.IsFinished).OrderByDescending(e => e.Kickoff).Take(lastCount)
                .Select(e => ToMatch(e, club.Id)).ToList();
            // Sıradaki: oynanmamış ve başlama saati geçmemiş (ya da şu an oynanan) maçlar
            dto.Next = mine.Where(e => !e.IsFinished && (e.IsLive || e.Kickoff >= now.AddHours(-3)))
                .OrderBy(e => e.Kickoff).Take(nextCount)
                .Select(e => ToMatch(e, club.Id)).ToList();
            dto.Table = Table(snapshot.Events, snapshot.Clubs);
            dto.Standing = dto.Table.FirstOrDefault(r => r.ClubId == club.Id);
            return dto;
        }
    }
}
