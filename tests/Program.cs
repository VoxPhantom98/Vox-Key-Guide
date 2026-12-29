using Vox.KeyGuide;
using System.Text.Json;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    Console.WriteLine("PASS: " + message);
}

var data = QuestKeyData.Load(args[0]);
var entry = data["60896e28e4a85c72ef3fa301"];
var rendered = QuestKeyData.Append("Original description", entry, k => k);
Check(rendered.StartsWith("Original description"), "Original quest description preserved");
Check(rendered.Split("Required: ").Length == 3, "Disease History shows two separate required keys");
Check(QuestKeyData.Append(rendered, entry, k => k) == rendered, "Refreshing a quest does not duplicate its key section");
Check(!QuestKeyData.Append("Original", null, k => k).Contains("No keys required"), "Unmapped quests are not presented as key-free");
var alternative = new QuestKeys { Groups = [new KeyGroup { Keys = ["a", "b"], Optional = true, Note = "<test>" }] };
var alternatives = QuestKeyData.Append("", alternative, k => k);
Check(alternatives.Contains("Optional: a OR b") && !alternatives.Contains("<test>"), "Alternative keys, optional keys, and rich text escaping");
Check(!QuestKeyData.Append(rendered, null, k => k).Contains("Required: "), "Switching quests removes old key requirements");
Check(!QuestKeyData.Append("", new QuestKeys { Coverage = "unavailable" }, k => k).Contains("No door keys"), "Unavailable quest coverage remains unknown");
Check(!QuestKeyData.Append("", new QuestKeys { Coverage = "partial" }, k => k).Contains("No door keys"), "Incomplete source matching remains unknown");
Check(data["5979eee086f774311955e614"].Groups.All(g => !g.Keys.Contains("5913611c86f77479e0084092")), "Golden Swag does not use outdated trailer-park cabin key");
Check(data["5967725e86f774601a446662"].Groups.Any(g => g.Optional && g.Keys.Contains("5780cf942459777df90dcb72")), "Shaking Up the Teller preserves optional room 214 key");
Check(data.Values.SelectMany(v => v.Groups).Any(g => g.Keys.Length > 1), "Database preserves alternative access keys");
Check(data.Values.SelectMany(v => v.Groups).Any(g => g.Purpose == "handover"), "Hand-over keys are labeled separately from access keys");
Check(data["5c51aac186f77432ea65c552"].Groups.Any(g => g.Purpose == "handover" && g.Keys.Contains("62a09ec84f842e1bd12da3f2")), "Collector includes the forklift key despite its non-key item category");
Check(data["5ae449d986f774453a54a7e1"].Groups.Count(g => g.Purpose == "stash") == 3,
    "SPT 5.0 Supervisor uses three stash-key requirements");
Check(!data["5ae449d986f774453a54a7e1"].Groups.Any(g => g.Purpose == "handover"),
    "Old Supervisor hand-in guidance does not override local quest conditions");
Check(data["68da33fe00868edcb6025ac4"].Groups.Any(g => g.Requirement == "route" && g.Keys.Length == 3),
    "The Ticket preserves alternative terminal-entry cards as a route group");
Check(data["6a88255e8636c03a2d09ba37"].Groups.Any(g => g.Keys.Length == 3),
    "The Other Side offers alternative Reserve marked-room keys");
var referenceText = QuestKeyData.Append("", new QuestKeys { Groups = [new KeyGroup { Keys = ["x"], Requirement = "reference" }] }, k => k);
Check(referenceText.Contains("Quest access:") && !referenceText.Contains("Required:"), "An index-only key link is not labeled mandatory");
var counted = QuestKeyData.Append("", new QuestKeys { Groups = [new KeyGroup { Keys = ["x"], Purpose = "handover", Count = 3 }] }, k => k);
Check(counted.Contains("Hand over x x3"), "Key hand-in quantities are displayed");
Check(data["6aba7df2bb9829de330494c7"].Groups.Any(g => g.Purpose == "extract" && g.Keys.Length == 2),
    "Halloween Lab extraction retains the car-key OR map choice");
foreach (string chapter in new[]{"68cbd33676fe74b1e80bfd91","68cbcdc4c964ab83cc0c928e","68da33fe00868edcb6025ac4","68da36cf7cff54fc6109874a","6900927ab7d28358f80b9421","68e784b7fa3f1fa3770094ba","6903d779fdfc4078740a4bd0","69052e18e680c2d3e3034d3a","68e3a35002661eb2d30ce387","69d38381cea4b428690ea1d9"})
    if (data[chapter].Coverage == "unavailable") throw new Exception("Missing reviewed chapter: " + chapter);
Console.WriteLine("PASS: All ten story chapter summaries have reviewed coverage");

if (args.Length > 1)
{
    using var quests = JsonDocument.Parse(File.ReadAllText(Path.Combine(args[1], "templates", "quests.json")));
    using var items = JsonDocument.Parse(File.ReadAllText(Path.Combine(args[1], "templates", "items.json")));
    using var locale = JsonDocument.Parse(File.ReadAllText(Path.Combine(args[1], "locales", "global", "en.json")));
    Check(data.Count == quests.RootElement.EnumerateObject().Count(), "Every local SPT quest record has a coverage entry");
    foreach (var (id, quest) in data)
    {
        if (!quests.RootElement.TryGetProperty(id, out _)) throw new Exception("Unknown SPT quest: " + id);
        foreach (var group in quest.Groups)
        foreach (var key in group.Keys)
        {
            if (!items.RootElement.TryGetProperty(key, out _)) throw new Exception("Unknown key: " + key);
            if (!locale.RootElement.TryGetProperty(key + " Name", out _)) throw new Exception("Missing key name: " + key);
        }
    }
}
Console.WriteLine($"Validated {data.Count} quest coverage entries and all referenced local key IDs/names. In-game UI testing is still required.");

Check(!QuestKeyData.ShouldShow(new QuestKeys { Coverage = "listed" }, false), "Keyless quest section can be hidden");
Check(QuestKeyData.ShouldShow(new QuestKeys { Coverage = "listed" }, true), "Keyless quest section can be shown");
Check(QuestKeyData.ShouldShow(new QuestKeys { Coverage = "partial" }, false), "Hiding keyless quests does not hide unknown requirements");
Check(QuestKeyData.ShouldShow(alternative, false), "Quests with keys remain visible");
Check(HintVisibility.ShouldShow(true, true, true, true, true, false, true), "Missing-item panel shows hints without interaction buttons");
Check(HintVisibility.ShouldShow(true, true, true, true, true, true, false), "Normal interaction menu shows hints");
Check(!HintVisibility.ShouldShow(true, true, true, true, true, false, false), "Hidden interaction panels do not show hints");
Check(!HintVisibility.ShouldShow(false, true, true, true, true, false, true), "Reader toggle also disables missing-item hints");
Check(!HintVisibility.ShouldShow(true, true, true, false, true, false, true), "Missing-item text is preserved when no key is known");
Check(!HintVisibility.ShouldShow(true, true, false, true, true, true, true), "Dead players do not show hints");
Check(!HintVisibility.ShouldShow(true, false, true, true, true, true, true), "Uninitialized panels do not show hints");
Check(!HintVisibility.ShouldShow(true, true, true, true, false, true, true), "Unkeyed targets do not show hints");
