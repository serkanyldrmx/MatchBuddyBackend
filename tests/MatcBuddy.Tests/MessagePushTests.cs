using MatcBuddy.Api.Services.Push;

namespace MatcBuddy.Tests;

/// <summary>Mesaj bildiriminde görünen kısa metin.</summary>
public class MessagePushTests
{
    [Theory]
    [InlineData("Selam, akşam var mısın?", false, "Selam, akşam var mısın?")]
    [InlineData("  satır\nsonu  ", false, "satır sonu")]
    [InlineData("", true, "📷 Fotoğraf")]
    [InlineData(null, true, "📷 Fotoğraf")]
    [InlineData("bak", true, "📷 bak")]
    [InlineData("   ", false, "Yeni mesaj")]
    public void Preview_formats_text_and_images(string? text, bool hasImage, string expected)
    {
        Assert.Equal(expected, MessagePushService.Preview(text, hasImage));
    }

    [Fact]
    public void Preview_truncates_long_messages()
    {
        var preview = MessagePushService.Preview(new string('a', 500), false);
        Assert.Equal(MessagePushService.PreviewLength, preview.Length);
        Assert.EndsWith("…", preview);
    }
}
