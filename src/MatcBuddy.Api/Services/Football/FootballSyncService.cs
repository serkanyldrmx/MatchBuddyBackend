using System.Globalization;
using System.Net;
using System.Text.Json;
using MatcBuddy.Core.Utilities;
using Microsoft.Extensions.Options;

namespace MatcBuddy.Api.Services.Football
{
    /// <summary>
    /// Süper Lig fikstür ve sonuçlarını TheSportsDB'nin ücretsiz anahtarıyla arka planda eşitler (docs/football-api.md).
    /// Ücretsiz plan takım bazlı uçlarda tek maç, tabloda ilk 5 sıra verdiği için fikstür hafta hafta (eventsround) çekilir,
    /// tablo bu maçlardan hesaplanır. Tamamlanmış haftalar bir daha istenmez; her turda yalnızca güncel ve sonraki haftalar
    /// yenilenir. Kullanıcı istekleri dış servise hiç gitmez, hep son eşitlenen veriyi okur.
    /// </summary>
    public sealed class FootballSyncService : BackgroundService
    {
        public const string HttpClientName = "football";
        private const int MaxRounds = 50;
        private const int RoundsAhead = 2;

        private readonly IHttpClientFactory _http;
        private readonly FootballStore _store;
        private readonly FootballOptions _options;
        private readonly ILogger<FootballSyncService> _logger;

        private string _season = string.Empty;
        private readonly Dictionary<int, List<FootballEvent>> _rounds = new();
        private readonly HashSet<int> _completedRounds = new();
        private Dictionary<string, (string? C1, string? C2)> _colours = new();
        private DateTime _coloursAt = DateTime.MinValue;
        // Bu turda hız sınırına takıldı: tur yarıda kesilir, çekilen haftalar saklanır, kalanlar bir sonraki turda istenir
        private bool _rateLimited;

        public FootballSyncService(IHttpClientFactory http, FootballStore store, IOptions<FootballOptions> options, ILogger<FootballSyncService> logger)
        {
            _http = http;
            _store = store;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_options.Enabled) return;
            try { await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken); } catch (OperationCanceledException) { return; }

            while (!stoppingToken.IsCancellationRequested)
            {
                var ok = false;
                try
                {
                    ok = await RefreshAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Süper Lig verisi eşitlenemedi");
                }

                // Hiç veri yoksa kısa aralıkla yeniden dene
                var wait = ok || _store.Current.Ready
                    ? TimeSpan.FromMinutes(Math.Max(5, _options.RefreshMinutes))
                    : TimeSpan.FromMinutes(2);
                try { await Task.Delay(wait, stoppingToken); } catch (OperationCanceledException) { return; }
            }
        }

        private async Task<bool> RefreshAsync(CancellationToken ct)
        {
            _rateLimited = false;
            // 1) Sezon ve güncel hafta: ligin sıradaki maçı (yoksa son oynanan)
            var probe = await GetEventsAsync("eventsnextleague.php?id=" + _options.LeagueId, "events", ct);
            if (probe.Count == 0) probe = await GetEventsAsync("eventspastleague.php?id=" + _options.LeagueId, "events", ct);
            if (probe.Count == 0)
            {
                _logger.LogInformation("Süper Lig: sezon bilgisi alınamadı");
                return false;
            }
            var season = probe[0].Season;
            var currentRound = probe.Max(e => e.Round);
            if (string.IsNullOrEmpty(season) || currentRound <= 0) return false;

            if (season != _season)
            {
                _season = season;
                _rounds.Clear();
                _completedRounds.Clear();
            }

            // 2) Haftalar: tamamlanmamış her hafta + önümüzdeki iki hafta
            var now = TurkeyClock.Now;
            var lastRound = Math.Min(MaxRounds, currentRound + RoundsAhead);
            for (var r = 1; r <= lastRound; r++)
            {
                if (_completedRounds.Contains(r)) continue;
                var events = await GetEventsAsync($"eventsround.php?id={_options.LeagueId}&r={r}&s={Uri.EscapeDataString(season)}", "events", ct);
                if (_rateLimited) break;
                if (events.Count == 0)
                {
                    if (r > currentRound) break; // fikstür henüz açıklanmamış
                    continue;
                }
                _rounds[r] = events;
                // Bütün maçları oynanmış ve üzerinden bir gün geçmiş hafta bir daha istenmez
                if (events.All(e => e.IsFinished || IsCancelled(e)) && events.Max(e => e.Kickoff) < now.AddDays(-1))
                    _completedRounds.Add(r);
            }

            // Güncel haftaya kadar eksik hafta varsa yarım tablo yayınlanmaz; kısa süre sonra kalanlar çekilir
            var missing = Enumerable.Range(1, currentRound).Count(r => !_rounds.ContainsKey(r));
            if (_rateLimited && missing > 0)
            {
                _logger.LogInformation("Süper Lig: hız sınırı, {Missing} hafta sonraki turda çekilecek", missing);
                return false;
            }

            // 3) Kulüp renkleri (ücretsiz planda kısmi; haftada bir)
            if (!_rateLimited && _coloursAt < DateTime.UtcNow.AddDays(-7)) await LoadColoursAsync(ct);

            var all = _rounds.Values.SelectMany(x => x).GroupBy(e => e.Id).Select(g => g.First()).ToList();
            if (all.Count == 0) return false;

            var clubs = new Dictionary<string, FootballClub>();
            foreach (var e in all.OrderByDescending(e => e.Kickoff))
            {
                AddClub(clubs, e.HomeId, e.HomeName, e.HomeBadge);
                AddClub(clubs, e.AwayId, e.AwayName, e.AwayBadge);
            }

            _store.Set(new FootballSnapshot(season, all, clubs, TurkeyClock.Now));
            _logger.LogInformation("Süper Lig eşitlendi: sezon {Season}, {Count} maç, {Clubs} kulüp", season, all.Count, clubs.Count);
            return true;
        }

        private void AddClub(Dictionary<string, FootballClub> clubs, string id, string name, string? badge)
        {
            if (string.IsNullOrEmpty(id)) return;
            // Maçlar yeniden eskiye geziliyor: ilk görülen ad güncel; logo eksikse sonraki maçlardan tamamlanır
            if (clubs.TryGetValue(id, out var existing))
            {
                if (existing.Badge == null && badge != null) clubs[id] = existing with { Badge = badge };
                return;
            }
            _colours.TryGetValue(id, out var c);
            clubs[id] = new FootballClub(id, name, c.C1, c.C2, badge);
        }

        private static string? Badge(string? url) =>
            url != null && url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? url : null;

        private static bool IsCancelled(FootballEvent e) =>
            e.Status != null && (e.Status.Equals("CANC", StringComparison.OrdinalIgnoreCase) || e.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase));

        private async Task LoadColoursAsync(CancellationToken ct)
        {
            using var doc = await GetJsonAsync("search_all_teams.php?l=" + Uri.EscapeDataString(_options.LeagueName), ct);
            if (doc == null) return;
            var map = new Dictionary<string, (string?, string?)>();
            if (doc.RootElement.TryGetProperty("teams", out var teams) && teams.ValueKind == JsonValueKind.Array)
            {
                foreach (var t in teams.EnumerateArray())
                {
                    var id = Str(t, "idTeam");
                    if (id == null) continue;
                    map[id] = (Colour(Str(t, "strColour1")), Colour(Str(t, "strColour2")));
                }
            }
            _colours = map;
            _coloursAt = DateTime.UtcNow;
        }

        private static string? Colour(string? c) =>
            c != null && System.Text.RegularExpressions.Regex.IsMatch(c, "^#[0-9A-Fa-f]{6}$") ? c.ToUpperInvariant() : null;

        private async Task<List<FootballEvent>> GetEventsAsync(string path, string property, CancellationToken ct)
        {
            using var doc = await GetJsonAsync(path, ct);
            var list = new List<FootballEvent>();
            if (doc == null || !doc.RootElement.TryGetProperty(property, out var arr) || arr.ValueKind != JsonValueKind.Array) return list;
            foreach (var e in arr.EnumerateArray())
            {
                var parsed = Parse(e);
                if (parsed != null) list.Add(parsed);
            }
            return list;
        }

        /// <summary>Tek istek, istekler arası bekleme ile. Hız sınırına takılırsa (429 / 1015) turu durdurur.</summary>
        private async Task<JsonDocument?> GetJsonAsync(string path, CancellationToken ct)
        {
            if (_rateLimited) return null;
            var client = _http.CreateClient(HttpClientName);
            var url = _options.BaseUrl.TrimEnd('/') + "/" + _options.ApiKey + "/" + path;
            await Task.Delay(Math.Max(0, _options.RequestDelayMs), ct);
            using var res = await client.GetAsync(url, ct);
            var body = await res.Content.ReadAsStringAsync(ct);
            if (res.StatusCode == HttpStatusCode.TooManyRequests || body.StartsWith("error code: 1015", StringComparison.Ordinal))
            {
                _rateLimited = true;
                return null;
            }
            if (!res.IsSuccessStatusCode) return null;
            try { return JsonDocument.Parse(body); }
            catch (JsonException) { return null; }
        }

        internal static FootballEvent? Parse(JsonElement e)
        {
            var id = Str(e, "idEvent");
            var homeId = Str(e, "idHomeTeam");
            var awayId = Str(e, "idAwayTeam");
            if (id == null || homeId == null || awayId == null) return null;
            var kickoff = ParseKickoff(Str(e, "strTimestamp"), Str(e, "dateEvent"), Str(e, "strTime"));
            if (kickoff == null) return null;
            int.TryParse(Str(e, "intRound"), out var round);
            return new FootballEvent(id, round, Str(e, "strSeason") ?? string.Empty, kickoff.Value,
                homeId, Str(e, "strHomeTeam") ?? homeId, awayId, Str(e, "strAwayTeam") ?? awayId,
                Int(Str(e, "intHomeScore")), Int(Str(e, "intAwayScore")),
                Str(e, "strPostponed") == "yes" ? "PST" : Str(e, "strStatus"),
                Badge(Str(e, "strHomeTeamBadge")), Badge(Str(e, "strAwayTeamBadge")));
        }

        /// <summary>TheSportsDB saatleri UTC'dir; Türkiye saatine çevrilir.</summary>
        internal static DateTime? ParseKickoff(string? timestamp, string? date, string? time)
        {
            const DateTimeStyles utc = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;
            if (timestamp != null && DateTime.TryParse(timestamp, CultureInfo.InvariantCulture, utc, out var ts))
                return TurkeyClock.FromUtc(ts);
            if (date != null && DateTime.TryParse(date + "T" + (time ?? "00:00:00"), CultureInfo.InvariantCulture, utc, out var dt))
                return TurkeyClock.FromUtc(dt);
            return null;
        }

        private static string? Str(JsonElement e, string name)
        {
            if (!e.TryGetProperty(name, out var v)) return null;
            var s = v.ValueKind switch
            {
                JsonValueKind.String => v.GetString(),
                JsonValueKind.Number => v.GetRawText(),
                _ => null,
            };
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        private static int? Int(string? s) => int.TryParse(s, out var i) ? i : null;
    }
}
