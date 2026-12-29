using System.Text;
using System.Text.Json;

namespace Vox.KeyGuide;

public sealed class KeyGroup
{
    public string[] Keys { get; set; } = [];
    public bool Optional { get; set; }
    public string Note { get; set; } = "";
    public string Purpose { get; set; } = "access";
    public string Requirement { get; set; } = "required";
    public int Count { get; set; } = 1;
}

public sealed class QuestKeys
{
    public string Name { get; set; } = "";
    public string Coverage { get; set; } = "mapped";
    public string Source { get; set; } = "";
    public KeyGroup[] Groups { get; set; } = [];
}

public static class QuestKeyData
{
    public const string Marker = "\n\n<size=110%><b><color=#E6C779>VOX KEY GUIDE - QUEST KEYS</color></b></size>";
    public static Dictionary<string, QuestKeys> Load(string path)
    {
        var result = JsonSerializer.Deserialize<Dictionary<string, QuestKeys>>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Quest key database is empty.");
        foreach (var (id, entry) in result)
        {
            if (!IsId(id) || entry == null || entry.Groups == null)
                throw new InvalidDataException($"Invalid quest entry: {id}");
            foreach (var group in entry.Groups)
                if (group == null || group.Keys == null || group.Keys.Length == 0 || group.Keys.Any(k => !IsId(k)) || group.Count < 1)
                    throw new InvalidDataException($"Invalid key group for {id}");
        }
        return result;
    }

    private static bool IsId(string? id) => id is { Length: 24 } && id.All(Uri.IsHexDigit);
    public static string Escape(string value) => value.Replace("<", "\u2039").Replace(">", "\u203a");

    public static bool ShouldShow(QuestKeys? entry, bool showKeyless) =>
        showKeyless || entry == null || entry.Groups.Length > 0 || entry.Coverage is "unavailable" or "partial";

    public static string Append(string original, QuestKeys? entry, Func<string, string> keyName)
    {
        int previous = original.IndexOf(Marker, StringComparison.Ordinal);
        if (previous >= 0) original = original[..previous];
        var text = new StringBuilder(original).Append(Marker).Append('\n');
        if (entry == null)
            return text.Append("Key requirements have not been mapped for this quest yet.").ToString();
        if (entry.Groups.Length == 0)
            return text.Append(entry.Coverage is "unavailable" or "partial"
                ? "Key information is not available for this quest."
                : entry.Coverage == "local-nonaccess" ? "No key item or named locked area is specified by these objectives."
                : "No door keys listed for this quest.").ToString();
        foreach (var group in entry.Groups)
        {
            text.Append(group.Optional ? "Optional: " : group.Requirement switch
            {
                "route" => "Chapter route: ",
                "reference" => "Quest access: ",
                "entry" => "Map entry option: ",
                "extraction" => "Extraction option: ",
                _ => "Required: "
            });
            if (group.Purpose == "obtain") text.Append("Find ");
            if (group.Purpose == "handover") text.Append("Hand over ");
            if (group.Purpose == "stash") text.Append("Stash ");
            text.AppendJoin(" OR ", group.Keys.Select(k => Escape(keyName(k))));
            if (group.Count > 1) text.Append(" x").Append(group.Count);
            if (!string.IsNullOrWhiteSpace(group.Note)) text.Append(" - ").Append(Escape(group.Note));
            text.Append('\n');
        }
        if (entry.Coverage == "partial")
            text.Append("Additional key requirements have not been verified.\n");
        return text.ToString().TrimEnd();
    }
}

