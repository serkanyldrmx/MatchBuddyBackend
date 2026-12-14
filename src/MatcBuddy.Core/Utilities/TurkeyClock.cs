using System;

namespace MatcBuddy.Core.Utilities
{
    /// <summary>
    /// Uygulamanın tek saat kaynağı. Maç, rezervasyon, hatırlatma gibi tüm "duvar saati" değerleri
    /// sunucunun saat diliminden bağımsız olarak her zaman Türkiye saatiyle (Europe/Istanbul, UTC+3) üretilir.
    /// DateTime.Now / DateTime.Today yerine bunu kullanın. Oturum, token gibi UTC tutulan değerler DateTime.UtcNow ile kalır.
    /// </summary>
    public static class TurkeyClock
    {
        public static readonly TimeZoneInfo Zone = ResolveZone();

        /// <summary>Türkiye'de şu anki saat (Kind = Unspecified, duvar saati).</summary>
        public static DateTime Now => FromUtc(DateTime.UtcNow);

        /// <summary>Türkiye'de bugünün başlangıcı (00:00).</summary>
        public static DateTime Today => Now.Date;

        /// <summary>UTC bir anı Türkiye duvar saatine çevirir.</summary>
        public static DateTime FromUtc(DateTime utc)
        {
            if (utc.Kind == DateTimeKind.Local) utc = utc.ToUniversalTime();
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
            return DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        }

        /// <summary>Türkiye duvar saatini UTC'ye çevirir.</summary>
        public static DateTime ToUtc(DateTime turkeyWallClock) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(turkeyWallClock, DateTimeKind.Unspecified), Zone);

        private static TimeZoneInfo ResolveZone()
        {
            foreach (var id in new[] { "Europe/Istanbul", "Turkey Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            // Türkiye 2016'dan beri yaz/kış saati uygulamıyor: sabit UTC+3.
            return TimeZoneInfo.CreateCustomTimeZone("Turkey", TimeSpan.FromHours(3), "Türkiye", "Türkiye");
        }
    }
}
