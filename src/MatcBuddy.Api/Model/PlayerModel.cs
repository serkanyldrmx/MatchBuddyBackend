using MatcBuddy.Entities.Entity;

namespace MatcBuddy.Api.Model
{
    public class PlayerModel
    {
        public int PlayerId { get; set; }
        public string? PlayerName { get; set; }
        public string? PlayerSurname { get; set; }
        public string? UserName { get; set; }
        public string? Password { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public int Size { get; set; }
        public int Weight { get; set; }
        public int Age { get; set; }
        public byte MatchNotificationPermission { get; set; }
        public int UserScore { get; set; }
        // Kayıtta zorunlu (KVKK): güncel kullanım koşulları/aydınlatma metni sürümü (legal.termsVersion)
        public string? TermsVersion { get; set; }
        public bool MarketingConsent { get; set; }
        // Kayıtta isteğe bağlı: tuttuğu Süper Lig kulübü (GET /api/Football/Clubs kimliği). Listede yoksa yok sayılır.
        public string? FavoriteClubId { get; set; }
    }
}
