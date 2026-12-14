using MatcBuddy.Entities.Entity;
using Xunit;

namespace MatcBuddy.Tests;

public class TournamentApprovalTests
{
    [Theory]
    [InlineData(StadiumApproval.NotRequired, true)]
    [InlineData(StadiumApproval.Approved, true)]
    [InlineData(StadiumApproval.Pending, false)]
    [InlineData(StadiumApproval.Rejected, false)]
    public void IsCleared_only_for_not_required_or_approved(byte value, bool expected)
    {
        Assert.Equal(expected, StadiumApproval.IsCleared(value));
    }

    [Fact]
    public void New_registration_defaults_to_approved()
    {
        // Eski kayıt akışını kullanan kod yolları (ve migration varsayılanı) onaylı satır üretmeli
        Assert.True(new TournamentTeam().IsApproved);
    }
}
