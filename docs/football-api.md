# Tuttuğum takım (Süper Lig) API

Oyuncu Süper Lig'de tuttuğu gerçek kulübü seçer. Ana sayfada o kulübün son maçları, sıradaki maçları ve puan durumu görünür. Tamamen ücretsizdir.

## Veri kaynağı

- **Kaynak:** [TheSportsDB](https://www.thesportsdb.com) v1, herkese açık ücretsiz anahtar `123`. Lig: `4339` (Turkish Super Lig).
- **Arka planda eşitleme:** `FootballSyncService` veriyi sunucu açıldıktan ~5 sn sonra, ardından `RefreshMinutes` (30 dk) aralıkla çeker. Kullanıcı istekleri dış servise gitmez; hep son eşitlenen veriyi (bellek) okur.
- **Ücretsiz plan sınırları:**
  - Takım bazlı uçlar tek maç döndürür, puan tablosu ise ilk 5 sırayı. Bu yüzden fikstür haftalara bölünerek çekilir (`eventsround.php`) ve tablo oynanmış maçlardan hesaplanır: puan, averaj, atılan gol. İkili averaj uygulanmadığı için resmi sıralamadan farklı olabilir.
  - Hız sınırı sıkıdır: art arda ~10 istekte 429 / `error code: 1015` döner. İstekler arası `RequestDelayMs` (6 sn) beklenir. Sınıra takılınca tur durur; çekilen haftalar saklanır, kalanlar 2 dk sonraki turda istenir. Güncel haftaya kadar eksik hafta varken tablo yayınlanmaz.
  - Kaynak canlı skor vermez; sonuçlar maçtan bir süre sonra gelir.
- **İstek sayısı:** Tamamlanmış haftalar bir daha istenmez. Her turda yalnızca bitmemiş haftalar ve önümüzdeki 2 hafta yenilenir. İlk açılışta sezon başından itibaren hafta başına bir istek atılır.
- **Saatler:** Kaynaktaki saatler UTC'dir; Türkiye saatine çevrilir.
- **Kulüp renkleri:** `search_all_teams.php` uçundan haftada bir alınır (ücretsiz planda kısmi). Logo kullanılmaz (tescilli marka).

## Ayarlar (`appsettings` → `Football`)

| Alan | Varsayılan |
| --- | --- |
| `Enabled` | `true` |
| `BaseUrl` | `https://www.thesportsdb.com/api/v1/json/` |
| `ApiKey` | `123` |
| `LeagueId` | `4339` |
| `LeagueName` | `Turkish Super Lig` |
| `RefreshMinutes` | `30` |
| `RequestDelayMs` | `6000` |

## Uçlar (giriş gerekli)

- **`GET /api/Football/Clubs`** (girişsiz de açık; kayıt ekranında kullanılır): Bu sezon ligde oynayan kulüpleri döndürür: `{ ready, season, clubs: [{ id, name, colour1, colour2 }] }`.
- **`GET /api/Football/MyClub`:** `{ club, ready, season, updatedAt, standing, last[], next[], table[] }` döndürür.
  - `club: null` ise oyuncu henüz takım seçmemiştir.
  - `last`: son 5 oynanmış maç, yeniden eskiye.
  - `next`: sıradaki en fazla 3 maç.
  - Maç alanları: `kickoff` (Türkiye saati), `isHome`, `isLive`, `result` (`W` / `D` / `L`).
  - `standing.form`: son 5 sonuç, eskiden yeniye.
- **`GET /api/Football/Club?id=`:** Herhangi bir kulübün özeti, `MyClub` ile aynı biçimde (puan durumunda takıma tıklanınca açılır). Kulüp yoksa `FOOTBALL_CLUB_NOT_FOUND` (404).
- **`PUT /api/Football/MyClub`:** Gövde `{ clubId }` ile takımı seçer, `clubId: null` takımı kaldırır. Yanıt `MyClub` ile aynıdır. Hatalar:
  - `FOOTBALL_CLUB_NOT_FOUND` (400): kulüp listede yok.
  - `FOOTBALL_NOT_READY` (503): lig verisi henüz yüklenmedi.

Kayıtta da seçilebilir: `POST /api/Players/SavePlayer` gövdesindeki `playerModel.favoriteClubId` isteğe bağlıdır; listede olmayan kimlik yok sayılır.

Seçim `Players.FavoriteClubId` / `FavoriteClubName` sütunlarında tutulur. Hesap silinince temizlenir.
