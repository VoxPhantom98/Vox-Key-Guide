using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using EFT;
using HarmonyLib;

namespace Vox.KeyGuide;

[BepInPlugin("com.vox.keyguide", "Vox-KeyGuide", "0.3.4")]
public sealed class Plugin : BasePlugin
{
    internal static Plugin Instance = null!;
    internal static ConfigEntry<bool> DoorHints = null!;
    internal static ConfigEntry<bool> QuestHints = null!;
    internal static ConfigEntry<bool> KeycardHints = null!;
    internal static ConfigEntry<bool> ShowKeylessQuests = null!;
    internal static ConfigEntry<int> DoorTextSize = null!;
    internal static Dictionary<string, QuestKeys> Quests = [];

    public override void Load()
    {
        Instance = this;
        DoorHints = Config.Bind("Display", "Door hints", true, "Show the key for the locked door you are targeting.");
        KeycardHints = Config.Bind("Display", "Keycard reader hints", true, "Show required cards at keycard doors and linked readers. Independent of door hints.");
        ShowKeylessQuests = Config.Bind("Display", "Show quests without keys", false, "Show the key section when a quest has no listed keys. Unverified quests remain marked as unknown. Reopen the quest after changing.");
        DoorTextSize = Config.Bind("Display", "Door key text size", 24,
            new ConfigDescription("Size of the key name in the Open/Breach/Unlock box. Applies immediately.", new AcceptableValueRange<int>(12, 48)));
        QuestHints = Config.Bind("Display", "Quest key section", true, "Show keys beneath quest objectives in trader details and the Tasks tab. Reopen the quest after changing.");
        string path = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location)!, "quest-keys.json");
        try { Quests = QuestKeyData.Load(path); }
        catch (Exception ex) { Log.LogError($"Quest mapping could not load: {ex.Message}. Door hints still work."); }
        AddComponent<QuestSectionTracker>();
        var harmony = new Harmony("com.vox.keyguide");
        Enable(harmony, typeof(DoorHintPatch));
        Enable(harmony, typeof(TraderQuestKeysPatch));
        Enable(harmony, typeof(TaskQuestKeysPatch));
        Enable(harmony, typeof(TraderClosePatch));
        Enable(harmony, typeof(TasksClosePatch));
        Enable(harmony, typeof(StoryChapterKeysPatch));
        Log.LogInfo($"Vox Key Guide loaded ({Quests.Count} quest entries).");
    }

    private void Enable(Harmony harmony, Type patch)
    {
        try { harmony.CreateClassProcessor(patch).Patch(); }
        catch (Exception ex) { Log.LogError($"Could not enable {patch.Name}: {ex}"); }
    }

    internal static string KeyName(string id)
    {
        string token = id + " Name";
        string translated = LocalizationExtensions.Localized(token, "");
        return string.IsNullOrWhiteSpace(translated) || translated == token ? $"Unrecognized key ({id})" : translated;
    }
}

