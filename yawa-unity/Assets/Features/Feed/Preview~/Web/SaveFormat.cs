using System.Text.Json.Serialization;
using Yawa.Feed.Core;
using Yawa.Session;

/// <summary>Önizlemenin kaydı: oyun, sohbetler ve seçilen yüz.</summary>
internal sealed class FeedSave
{
    public GameSave Game { get; set; } = new();

    public InboxState Inbox { get; set; } = new();

    public int Face { get; set; }
}

/// <summary>Kaydın tarayıcı biçimi. Yayında yansıma kapalı olduğu için okuyup yazan kod derlemede üretilir.</summary>
[JsonSerializable(typeof(FeedSave))]
internal sealed partial class SaveFormat : JsonSerializerContext
{
}
