using Newtonsoft.Json;

namespace Infrastructure.Persistence.Outbox;

/// <summary>
/// JSON contract for outbox payloads. Newtonsoft is used instead of
/// System.Text.Json because several domain value objects used inside events
/// expose only private constructors; Newtonsoft can materialise them through
/// those constructors, whereas System.Text.Json cannot without attributes on
/// every value object.
/// </summary>
internal static class OutboxSerializer
{
    private static readonly JsonSerializerSettings Settings = new()
    {
        ConstructorHandling = ConstructorHandling.AllowNonPublicDefaultConstructor,
        TypeNameHandling = TypeNameHandling.None,
        DateTimeZoneHandling = DateTimeZoneHandling.Utc,
        NullValueHandling = NullValueHandling.Include,
    };

    public static string Serialize(object value, Type type)
        => JsonConvert.SerializeObject(value, type, Settings);

    public static object? Deserialize(string content, Type type)
        => JsonConvert.DeserializeObject(content, type, Settings);
}
