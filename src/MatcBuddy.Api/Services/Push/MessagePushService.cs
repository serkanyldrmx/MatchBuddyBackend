using System.Net;
using System.Text.Json;
using MatcBuddy.DataAccess;
using Microsoft.EntityFrameworkCore;
using WebPush;

namespace MatcBuddy.Api.Services.Push
{
    /// <summary>
    /// Yeni mesajı alıcıların telefonuna Web Push olarak gönderir (docs/push-api.md).
    /// Mesajlar bildirim listesine yazılmaz (PlayerNotification yok), bu yüzden PushDispatchService
    /// kuyruğundan geçmez; burada doğrudan gönderilir. Aynı konuşmanın bildirimleri tag ile birleşir.
    /// </summary>
    public sealed class MessagePushService
    {
        public const int PreviewLength = 120;

        private readonly VapidKeys _keys;
        private readonly ILogger<MessagePushService> _logger;
        private readonly WebPushClient _client = new();

        public MessagePushService(VapidKeys keys, ILogger<MessagePushService> logger)
        {
            _keys = keys;
            _logger = logger;
        }

        /// <summary>Birebir mesaj: alıcıya gönderenin adıyla bildirim.</summary>
        public Task DirectAsync(int senderId, int recipientId, string? text, bool hasImage) =>
            Safe(async () =>
            {
                if (recipientId <= 0 || recipientId == senderId) return;
                using var context = new MatcBuddyContext();
                var sender = await SenderName(context, senderId);
                await SendAsync(context, new[] { recipientId }, sender, Preview(text, hasImage), $"dm-{senderId}");
            });

        /// <summary>Grup mesajı: gönderen dışındaki tüm üyelere "Gönderen: mesaj" bildirimi.</summary>
        public Task GroupAsync(int groupId, int senderId, string? text, bool hasImage) =>
            Safe(async () =>
            {
                using var context = new MatcBuddyContext();
                var members = await context.GroupPlayers.AsNoTracking()
                    .Where(g => g.GroupId == groupId && g.PlayerId != senderId)
                    .Select(g => g.PlayerId)
                    .Distinct()
                    .ToListAsync();
                if (members.Count == 0) return;
                var groupName = await context.Groups.AsNoTracking()
                    .Where(g => g.GroupId == groupId).Select(g => g.GroupName).FirstOrDefaultAsync();
                var sender = await SenderName(context, senderId);
                var title = string.IsNullOrWhiteSpace(groupName) ? sender : groupName.Trim();
                var body = string.IsNullOrWhiteSpace(groupName) ? Preview(text, hasImage) : $"{sender}: {Preview(text, hasImage)}";
                await SendAsync(context, members, title, body, $"group-{groupId}");
            });

        public static string Preview(string? text, bool hasImage)
        {
            var t = (text ?? string.Empty).Trim().Replace('\n', ' ');
            if (t.Length == 0) return hasImage ? "📷 Fotoğraf" : "Yeni mesaj";
            if (t.Length > PreviewLength) t = t[..(PreviewLength - 1)].TrimEnd() + "…";
            return hasImage ? $"📷 {t}" : t;
        }

        private static async Task<string> SenderName(MatcBuddyContext context, int senderId)
        {
            var p = await context.Players.AsNoTracking()
                .Where(x => x.PlayerId == senderId)
                .Select(x => new { x.PlayerName, x.PlayerSurname, x.UserName })
                .FirstOrDefaultAsync();
            var name = $"{p?.PlayerName} {p?.PlayerSurname}".Trim();
            return name.Length > 0 ? name : (p?.UserName ?? "MatcBuddy");
        }

        private async Task SendAsync(MatcBuddyContext context, IReadOnlyCollection<int> playerIds, string title, string body, string tag)
        {
            // Silinmiş hesaplara gönderilmez
            var active = await context.Players.AsNoTracking()
                .Where(p => playerIds.Contains(p.PlayerId) && !p.IsDeleted)
                .Select(p => p.PlayerId)
                .ToListAsync();
            if (active.Count == 0) return;

            var subscriptions = await context.PushSubscriptions.AsNoTracking()
                .Where(s => active.Contains(s.PlayerId))
                .ToListAsync();
            if (subscriptions.Count == 0) return;

            var payload = JsonSerializer.Serialize(new { title, body, url = "/home?messages=1", tag });
            var vapid = new VapidDetails(_keys.Subject, _keys.PublicKey, _keys.PrivateKey);
            var dead = new List<int>();
            foreach (var sub in subscriptions)
            {
                try
                {
                    await _client.SendNotificationAsync(new WebPush.PushSubscription(sub.Endpoint, sub.P256dh, sub.Auth), payload, vapid);
                }
                catch (WebPushException ex) when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
                {
                    dead.Add(sub.PushSubscriptionId); // cihaz aboneliği bıraktı
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Mesaj bildirimi gönderilemedi (abonelik {Id}).", sub.PushSubscriptionId);
                }
            }
            if (dead.Count > 0)
            {
                await context.PushSubscriptions.Where(s => dead.Contains(s.PushSubscriptionId)).ExecuteDeleteAsync();
            }
        }

        private async Task Safe(Func<Task> work)
        {
            try { await work(); }
            catch (Exception ex) { _logger.LogWarning(ex, "Mesaj bildirimi hazırlanamadı."); }
        }
    }
}
