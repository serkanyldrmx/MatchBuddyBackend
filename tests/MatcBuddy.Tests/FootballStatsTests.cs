using System;
using System.Collections.Generic;
using System.Linq;
using MatcBuddy.Api.Services.Football;
using Xunit;

namespace MatcBuddy.Tests
{
    public class FootballStatsTests
    {
        private static readonly DateTime Now = new(2026, 12, 14, 20, 0, 0);

        private static FootballEvent Ev(string id, int round, int daysFromNow, string home, string away, int? hs, int? aws, string? status = null) =>
            new(id, round, "2026-2027", Now.AddDays(daysFromNow), home, home.ToUpperInvariant(), away, away.ToUpperInvariant(),
                hs, aws, status ?? (hs.HasValue ? "FT" : "NS"));

        private static FootballSnapshot Snapshot(params FootballEvent[] events)
        {
            var clubs = events.SelectMany(e => new[] { (e.HomeId, e.HomeName), (e.AwayId, e.AwayName) })
                .DistinctBy(x => x.Item1).ToDictionary(x => x.Item1, x => new FootballClub(x.Item1, x.Item2, null, null));
            return new FootballSnapshot("2026-2027", events, clubs, Now);
        }

        [Fact]
        public void Table_CountsPointsAndOrdersByPointsThenGoalDifference()
        {
            var table = FootballStats.Table(new[]
            {
                Ev("1", 1, -14, "a", "b", 2, 0),  // a W, b L
                Ev("2", 1, -14, "c", "d", 1, 1),  // c D, d D
                Ev("3", 2, -7, "b", "c", 3, 0),   // b W, c L
                Ev("4", 2, -7, "d", "a", 0, 0),   // d D, a D
                Ev("5", 3, 7, "a", "c", null, null), // oynanmadı
            });

            Assert.Equal(new[] { "a", "b", "d", "c" }, table.Select(r => r.ClubId));
            var a = table[0];
            Assert.Equal((2, 1, 1, 0, 4, 2, 0), (a.Played, a.Win, a.Draw, a.Loss, a.Points, a.GoalsFor, a.GoalsAgainst));
            Assert.Equal(new[] { "W", "D" }, a.Form);
            // b: 3 puan, averaj +1 — d: 2 puan
            Assert.Equal(3, table[1].Points);
            Assert.Equal(1, table[1].GoalDifference);
            Assert.Equal(Enumerable.Range(1, 4), table.Select(r => r.Rank));
        }

        [Fact]
        public void Table_IgnoresPostponedAndLiveMatches()
        {
            var table = FootballStats.Table(new[]
            {
                Ev("1", 1, -3, "a", "b", 1, 0, "PST"),
                Ev("2", 1, 0, "c", "d", 1, 0, "2H"),
            });
            Assert.All(table, r => Assert.Equal(0, r.Played));
        }

        [Fact]
        public void ForClub_ReturnsLastFiveNewestFirst_AndNextUpcoming()
        {
            var events = new List<FootballEvent>();
            for (var i = 1; i <= 7; i++) events.Add(Ev("p" + i, i, -7 * (8 - i), i % 2 == 0 ? "x" : "y", i % 2 == 0 ? "y" : "x", i, 0));
            events.Add(Ev("n1", 8, 3, "x", "z", null, null));
            events.Add(Ev("n2", 9, 10, "z", "x", null, null));
            var snap = Snapshot(events.ToArray());

            var dto = FootballStats.ForClub(snap, snap.Clubs["x"], Now);

            Assert.True(dto.Ready);
            Assert.Equal(new[] { "p7", "p6", "p5", "p4", "p3" }, dto.Last.Select(m => m.Id));
            // p7: y (ev) 7-0 x → x kaybetti; p6: x (ev) 6-0 → kazandı
            Assert.Equal("L", dto.Last[0].Result);
            Assert.False(dto.Last[0].IsHome);
            Assert.Equal("W", dto.Last[1].Result);
            Assert.Equal(new[] { "n1", "n2" }, dto.Next.Select(m => m.Id));
            Assert.Null(dto.Next[0].Result);
            Assert.NotNull(dto.Standing);
            Assert.Equal("x", dto.Standing!.ClubId);
        }

        [Fact]
        public void ForClub_WhenNoData_IsNotReady()
        {
            var dto = FootballStats.ForClub(FootballSnapshot.Empty, new FootballClub("x", "X", null, null), Now);
            Assert.False(dto.Ready);
            Assert.Empty(dto.Last);
            Assert.Equal("x", dto.Club!.Id);
        }
    }
}
