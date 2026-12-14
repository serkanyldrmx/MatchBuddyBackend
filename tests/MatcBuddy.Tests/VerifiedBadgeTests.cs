using MatcBuddy.DataAccess.Concrete.EntityFramework;
using Xunit;

namespace MatcBuddy.Tests
{
    /// <summary>Doğrulanmış oyuncu rozeti koşulları (varsayılan parametrelerle: e-posta, 5 maç, 90 puan, gelmeme yok).</summary>
    public class VerifiedBadgeTests
    {
        private static bool Verified(int score, int matches, bool email, int noShows) =>
            ReliabilityCore.Verification(new ReliabilityBadge(score, "good", matches), email, noShows).TrueForAll(s => s.Met);

        [Fact]
        public void All_conditions_met_is_verified() => Assert.True(Verified(95, 5, true, 0));

        [Theory]
        [InlineData(95, 4, true, 0)]   // az maç
        [InlineData(89, 10, true, 0)]  // düşük puan
        [InlineData(100, 10, false, 0)] // e-posta doğrulanmamış
        [InlineData(100, 10, true, 1)]  // son maçlarda gelmeme
        public void Missing_condition_is_not_verified(int score, int matches, bool email, int noShows) =>
            Assert.False(Verified(score, matches, email, noShows));

        [Fact]
        public void Steps_report_progress()
        {
            var steps = ReliabilityCore.Verification(new ReliabilityBadge(80, "medium", 2), true, 0);
            var m = steps.Find(s => s.Key == "matches")!;
            Assert.Equal(2, m.Current);
            Assert.Equal(5, m.Target);
            Assert.Equal(new[] { "email", "matches", "score", "noShow" }, steps.ConvertAll(s => s.Key));
        }
    }
}
