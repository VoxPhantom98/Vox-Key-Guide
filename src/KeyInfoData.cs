using System.Text;
using System.Text.Json;

namespace Vox.KeyGuide;

public sealed class KeyInfo
{
    public string[] Maps { get; set; } = [];
    public string Location { get; set; } = "";
}

public static class KeyInfoData
{
    public const string DescriptionMarker = "\n\n<b><color=#E6C779>KEY INFO</color></b>\n";

    public static string StripDescription(string text)
    {
        int marker = text.IndexOf(DescriptionMarker, StringComparison.Ordinal);
        return marker < 0 ? text : text[..marker];
    }

    public static string AppendDescription(string original, KeyInfo? info, IEnumerable<QuestKeys> quests)
    {
        string maps = info?.Maps.Length > 0
            ? string.Join(", ", info.Maps.Select(QuestKeyData.Escape)) : "Not mapped yet";
        string location = !string.IsNullOrWhiteSpace(info?.Location) ? QuestKeyData.Escape(info.Location) : "Not mapped yet";
        var names = quests.Select(q => q.Name).Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase);
        string questNames = string.Join(", ", names.Select(QuestKeyData.Escape));
        return StripDescription(original) + DescriptionMarker + "<b>Map:</b> " + maps +
            "\n<b>Location / use:</b> " + location + "\n<b>Related quests:</b> " +
            (questNames.Length > 0 ? questNames : "None listed");
    }

    public static Dictionary<string, KeyInfo> Load(string path)
    {
        var entries = JsonSerializer.Deserialize<Dictionary<string, KeyInfo>>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Key location database is empty.");
        foreach (var (id, info) in entries)
            if (id.Length != 24 || !id.All(Uri.IsHexDigit) || info == null || info.Maps == null ||
                info.Maps.Any(string.IsNullOrWhiteSpace) || info.Location == null)
                throw new InvalidDataException($"Invalid key location: {id}");
        return entries;
    }

    public static string Render(string name, KeyInfo? info, IEnumerable<QuestKeys> quests)
    {
        var text = new StringBuilder().Append("<b>").Append(QuestKeyData.Escape(name)).Append("</b>\n\n");
        text.Append("<b>Map:</b> ").Append(info?.Maps.Length > 0
            ? string.Join(", ", info.Maps.Select(QuestKeyData.Escape)) : "Not mapped yet");
        text.Append("\n<b>Location / use:</b> ").Append(!string.IsNullOrWhiteSpace(info?.Location)
            ? QuestKeyData.Escape(info.Location) : "Not mapped yet");
        text.Append("\n\n<b>Related quests:</b>\n");
        var names = quests.Select(q => q.Name).Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();
        if (names.Length == 0) text.Append("None listed in the quest database.");
        else foreach (var quest in names) text.Append(" ").Append(QuestKeyData.Escape(quest)).Append('\n');
        text.Append("\n\nQuest links can include optional access, finding, or handing over a key. Location data may be incomplete.");
        return text.ToString();
    }
}
