namespace MatcBuddy.Api.Services.Football
{
    /// <summary>Lig verisi ayarları (appsettings "Football"). Varsayılan: TheSportsDB ücretsiz anahtarı, Süper Lig.</summary>
    public sealed class FootballOptions
    {
        public const string SectionName = "Football";
        public bool Enabled { get; set; } = true;
        public string BaseUrl { get; set; } = "https://www.thesportsdb.com/api/v1/json/";
        /// <summary>TheSportsDB ücretsiz (herkese açık) anahtar.</summary>
        public string ApiKey { get; set; } = "123";
        public string LeagueId { get; set; } = "4339";
        public string LeagueName { get; set; } = "Turkish Super Lig";
        public int RefreshMinutes { get; set; } = 30;
        /// <summary>Ücretsiz planın hız sınırı sıkı (art arda ~10 istekte 429); istekler arası bekleme.</summary>
        public int RequestDelayMs { get; set; } = 6000;
    }

    /// <summary>Lig maçı. Kickoff Türkiye saatidir.</summary>
    public sealed record FootballEvent(
        string Id, int Round, string Season, DateTime Kickoff,
        string HomeId, string HomeName, string AwayId, string AwayName,
        int? HomeScore, int? AwayScore, string? Status,
        string? HomeBadge = null, string? AwayBadge = null)
    {
        private static readonly HashSet<string> NotPlayed = new(StringComparer.OrdinalIgnoreCase)
        {
            "NS", "TBD", "PST", "CANC", "ABD", "SUSP", "INT", "Not Started", "Postponed", "Cancelled", "Match Postponed",
        };
        private static readonly HashSet<string> Live = new(StringComparer.OrdinalIgnoreCase)
        {
            "1H", "HT", "2H", "ET", "BT", "P", "LIVE",
        };

        public bool IsLive => Status != null && Live.Contains(Status);

        /// <summary>Skoru belli ve oynanmış (canlı ya da ertelenmiş değil) maç.</summary>
        public bool IsFinished => HomeScore.HasValue && AwayScore.HasValue && !IsLive
                                  && (Status == null || !NotPlayed.Contains(Status));

        public bool Involves(string clubId) => HomeId == clubId || AwayId == clubId;
    }

    /// <summary>Badge: kulüp logosu adresi (TheSportsDB; "/tiny" ve "/small" ekleriyle küçük boyutlar alınır).</summary>
    public sealed record FootballClub(string Id, string Name, string? Colour1, string? Colour2, string? Badge = null);

    /// <summary>Arka plan eşitlemesinin son hali. Ready değilse henüz hiç veri çekilemedi.</summary>
    public sealed record FootballSnapshot(string Season, IReadOnlyList<FootballEvent> Events,
        IReadOnlyDictionary<string, FootballClub> Clubs, DateTime UpdatedAt)
    {
        public static readonly FootballSnapshot Empty = new(string.Empty, Array.Empty<FootballEvent>(),
            new Dictionary<string, FootballClub>(), DateTime.MinValue);

        public bool Ready => Events.Count > 0;
    }

    /// <summary>Son eşitlenen veriyi tutar (tekil).</summary>
    public sealed class FootballStore
    {
        private volatile FootballSnapshot _current = FootballSnapshot.Empty;
        public FootballSnapshot Current => _current;
        public void Set(FootballSnapshot snapshot) => _current = snapshot;
    }
}
