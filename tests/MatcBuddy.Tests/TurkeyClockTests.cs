using System;
using MatcBuddy.Core.Utilities;
using Xunit;

namespace MatcBuddy.Tests
{
    public class TurkeyClockTests
    {
        [Fact]
        public void Now_IsUtcPlusThree_AndUnspecified()
        {
            var utc = DateTime.UtcNow;
            var now = TurkeyClock.Now;
            Assert.Equal(DateTimeKind.Unspecified, now.Kind);
            var diff = now - utc;
            Assert.InRange(diff.TotalMinutes, 179, 181);
        }

        [Fact]
        public void Today_IsMidnightOfNow()
        {
            Assert.Equal(TurkeyClock.Now.Date, TurkeyClock.Today);
            Assert.Equal(TimeSpan.Zero, TurkeyClock.Today.TimeOfDay);
        }

        [Theory]
        [InlineData(2026, 1, 15, 21, 30)]   // kış
        [InlineData(2026, 7, 15, 21, 30)]   // yaz: Türkiye 2016'dan beri yaz saati uygulamıyor
        public void FromUtc_AddsThreeHours_AllYear(int y, int mo, int d, int h, int mi)
        {
            var utc = new DateTime(y, mo, d, h, mi, 0, DateTimeKind.Utc);
            Assert.Equal(utc.AddHours(3), DateTime.SpecifyKind(TurkeyClock.FromUtc(utc), DateTimeKind.Utc));
        }

        [Fact]
        public void ToUtc_RoundTrips()
        {
            var wall = new DateTime(2026, 12, 14, 20, 0, 0);
            var utc = TurkeyClock.ToUtc(wall);
            Assert.Equal(new DateTime(2026, 12, 14, 17, 0, 0), utc);
            Assert.Equal(wall, TurkeyClock.FromUtc(utc));
        }
    }
}
