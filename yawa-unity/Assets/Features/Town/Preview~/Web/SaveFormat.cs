using System.Text.Json.Serialization;
using Yawa.Session;

/// <summary>Kaydın tarayıcı biçimi. Yayında yansıma kapalı olduğu için okuyup yazan kod derlemede üretilir.</summary>
[JsonSerializable(typeof(GameSave))]
internal sealed partial class SaveFormat : JsonSerializerContext
{
}
