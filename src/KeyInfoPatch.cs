using EFT.UI;
using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppInterop.Runtime;

namespace Vox.KeyGuide;

// Use the inspect window's existing description scroll area and text styling.
[HarmonyPatch(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.Update))]
internal static class KeyInfoPatch
{
    private sealed record DescriptionState(string ItemId, bool Enabled, string Text);
    private static readonly Dictionary<int, DescriptionState> Descriptions = [];
    internal static void Forget(ItemSpecificationPanel panel) => Descriptions.Remove(panel.GetInstanceID());

    [HarmonyPostfix]
    private static void Postfix(ItemSpecificationPanel __instance)
    {
        try
        {
            var labels = __instance._itemLabels;
            var description = labels?._description;
            if (description == null || __instance._item == null) return;
            int panelId = __instance.GetInstanceID();
            string id = __instance._item.StringTemplateId;
            bool enabled = Plugin.KeyInfoMenu.Value && Plugin.InlineKeyInfo.Value && Plugin.KeyLocations.ContainsKey(id);
            string current = description.text ?? "";
            if (Descriptions.TryGetValue(panelId, out var state) && state.ItemId == id &&
                state.Enabled == enabled && state.Text == current) return;

            string text = KeyInfoData.StripDescription(current);
            if (enabled)
            {
                Plugin.KeyLocations.TryGetValue(id, out var info);
                var quests = Plugin.Quests.Values.Where(q => q.Groups.Any(g => g.Keys.Contains(id)));
                text = KeyInfoData.AppendDescription(text, info, quests);
            }
            if (text != current) labels!.SetDescriptionText(text);
            Descriptions[panelId] = new DescriptionState(id, enabled, text);
        }
        catch (Exception ex)
        {
            Forget(__instance);
            Plugin.Instance.Log.LogWarning($"Key inspect information: {ex.Message}");
        }
    }
}

[HarmonyPatch(typeof(ItemUiContext), nameof(ItemUiContext.GetItemContextInteractions))]
internal static class KeyInfoButtonPatch
{
    private const string InteractionId = "VoxKeyGuide.KeyInfo";

    [HarmonyPostfix]
    private static void Postfix(ItemUiContext __instance, ItemContext itemContext,
        ContextInteractions<EItemInfoButton> __result)
    {
        if (__result == null) return;
        try
        {
            __result._dynamicInteractions.Remove(InteractionId);
            if (!Plugin.KeyInfoMenu.Value || Plugin.InlineKeyInfo.Value || itemContext?.Item == null) return;
            string id = itemContext.Item.StringTemplateId;
            if (!Plugin.KeyLocations.ContainsKey(id)) return;
            __result._dynamicInteractions[InteractionId] = new DynamicContextInteraction(
                InteractionId, "Key info", DelegateSupport.ConvertDelegate<Il2CppSystem.Action>((Action)(() =>
                {
                    if (!Plugin.KeyInfoMenu.Value || Plugin.InlineKeyInfo.Value || __instance == null) return;
                    try
                    {
                        __instance._contextMenu?.Close();
                        Plugin.KeyLocations.TryGetValue(id, out var info);
                        var quests = Plugin.Quests.Values.Where(q => q.Groups.Any(g => g.Keys.Contains(id)));
                        string text = KeyInfoData.Render(Plugin.KeyName(id), info, quests);
                        __instance.ShowScrolledMessageWindow(text, (Action)(() => { }), (Action)(() => { }), "Key info", 0f, false, false);
                        KeyInfoPopupRestorePatch.Style(__instance._scrolledMessageWindow);
                    }
                    catch (Exception ex) { Plugin.Instance.Log.LogWarning($"Key info toggle: {ex.Message}"); }
                })), null, null, null);
        }
        catch (Exception ex) { Plugin.Instance.Log.LogWarning($"Key info button: {ex.Message}"); }
    }
}

// Restore the shared game window before it is reused for a normal confirmation.
[HarmonyPatch]
internal static class KeyInfoPopupRestorePatch
{
    private sealed record ButtonState(DefaultUIButton Accept, DefaultUIButton Cancel,
        string Text, int Size, bool RawText, bool CancelActive);
    private static readonly Dictionary<int, ButtonState> Windows = [];

    internal static void Style(MessageWindow window)
    {
        var accept = window.AcceptButton;
        var cancel = window.CancelButton;
        Windows[window.GetInstanceID()] = new ButtonState(accept, cancel, accept.HeaderText,
            accept.HeaderSize, accept._rawText, cancel.gameObject.activeSelf);
        accept.SetRawText("Close", accept.HeaderSize);
        cancel.gameObject.SetActive(false);
    }

    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(MessageWindow), nameof(MessageWindow.Show));
        foreach (var method in typeof(DialogWindow<DialogWindowContext>).GetMethods(
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
            if (method.Name == "Close") yield return method;
    }

    [HarmonyPrefix]
    private static void Prefix(DialogWindow<DialogWindowContext> __instance)
    {
        if (!Windows.Remove(__instance.GetInstanceID(), out var state)) return;
        if (state.Accept != null)
        {
            if (state.RawText) state.Accept.SetRawText(state.Text, state.Size);
            else state.Accept.SetHeaderText(state.Text, state.Size);
        }
        if (state.Cancel != null) state.Cancel.gameObject.SetActive(state.CancelActive);
    }
}

[HarmonyPatch(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.Close))]
internal static class KeyInfoClosePatch
{
    [HarmonyPostfix]
    private static void Postfix(ItemSpecificationPanel __instance) => KeyInfoPatch.Forget(__instance);
}
