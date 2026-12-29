using EFT.Interactive;
using EFT.UI;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Vox.KeyGuide;

// Use the native interaction panel's heading, alongside Open/Breach/Unlock.
// The game's current InteractableObject already respects targeting and reach.
[HarmonyPatch(typeof(ActionPanel), nameof(ActionPanel.Update))]
internal static class DoorHintPatch
{
    private static int panelId;
    private static TextMeshProUGUI? activeLabel;
    private static GameObject? activeItemPanel;
    private static string? originalName;
    private static string? hint;
    private static bool originalPanelActive;
    private static float originalFontSize;
    private static bool originalAutoSize;
    private static bool styled;
    private static TextOverflowModes originalOverflow;
    private static string? lastKey;
    private static string? lastKeyName;
    private static float nextError;
    private static bool observedUpdate;
    private static bool observedDoor;
    private static int lastReaderId;

    [HarmonyPostfix]
    private static void Postfix(ActionPanel __instance)
    {
        try
        {
            if (!observedUpdate)
            {
                observedUpdate = true;
                Plugin.Instance.Log.LogInfo("Door hints: native interaction panel update hook is running.");
            }
            bool missingItems = __instance._errorPanel != null && __instance._errorPanel.activeInHierarchy;
            var label = missingItems ? __instance._errorText : __instance._itemName;
            if (activeLabel != null && activeLabel != label) Restore();
            if (label == null) return;
            int id = __instance.GetInstanceID();
            if (panelId != id)
            {
                Restore();
                panelId = id;
            }

            var player = __instance._owner?.Player;
            var target = player?.InteractableObject;
            var door = target?.TryCast<WorldInteractiveObject>();
            var proxy = target?.TryCast<InteractiveProxy>();
            if (proxy != null) door = proxy.Link;
            var readerSwitch = door?.TryCast<Switch>();
            if (readerSwitch?.Door != null) door = readerSwitch.Door;
            var cardReader = door?.TryCast<CardReader>();
            var cardDoor = door?.TryCast<KeycardDoor>();
            bool isReader = cardReader != null || cardDoor != null || player?.InteractableObjectIsProxy == true;
            bool enabled = isReader ? Plugin.KeycardHints.Value : Plugin.DoorHints.Value;
            string keyIds = door?.KeyId ?? "";
            if (cardDoor?._additionalKeys != null)
            {
                var keys = new List<string>();
                if (!string.IsNullOrWhiteSpace(keyIds)) keys.Add(keyIds);
                foreach (var key in cardDoor._additionalKeys)
                    if (!string.IsNullOrWhiteSpace(key) && !keys.Contains(key)) keys.Add(key);
                keyIds = string.Join("|", keys);
            }
            if (cardReader?._keyMap != null)
            {
                // Readers can accept several cards, including entries that trigger denial.
                // Only list cards explicitly marked as successful.
                var acceptedCards = new List<string>();
                foreach (var pair in cardReader._keyMap)
                    if (pair != null && pair.Success && !string.IsNullOrWhiteSpace(pair.KeyId)
                        && !acceptedCards.Contains(pair.KeyId))
                        acceptedCards.Add(pair.KeyId);
                keyIds = string.Join("|", acceptedCards);
            }
            if (cardReader != null && lastReaderId != cardReader.GetInstanceID())
            {
                lastReaderId = cardReader.GetInstanceID();
                Plugin.Instance.Log.LogInfo($"Card reader {cardReader.Id}: accepted cards [{keyIds}], state {cardReader.DoorState}.");
            }
            bool buttonsVisible = __instance._interactionButtonsContainer != null &&
                __instance._interactionButtonsContainer.gameObject.activeInHierarchy;
            bool eligibleTarget = door != null &&
                (cardReader != null || (door.DoorState & EDoorState.Locked) != 0 ||
                (isReader && (door.DoorState & EDoorState.Shut) != 0));
            bool visible = HintVisibility.ShouldShow(enabled, __instance._isInit,
                player != null && player.HealthController.IsAlive,
                !string.IsNullOrWhiteSpace(keyIds), eligibleTarget, buttonsVisible, missingItems);

            if (!visible)
            {
                Restore();
                return;
            }

            activeLabel = label;
            activeItemPanel = missingItems ? null : __instance._itemPanel;
            if (!observedDoor)
            {
                observedDoor = true;
                Plugin.Instance.Log.LogInfo($"Door hints: found keyed interaction {door!.Id} ({door.KeyId}).");
            }
            if (hint == null || label.text != hint)
            {
                originalName = label.text;
                originalPanelActive = __instance._itemPanel != null && __instance._itemPanel.activeSelf;
            }
            if (lastKey != keyIds)
            {
                lastKey = keyIds;
                lastKeyName = string.Join(" OR ", keyIds.Split('|').Select(Plugin.KeyName));
            }
            hint = QuestKeyData.Escape(lastKeyName ?? lastKey!);
            if (!styled)
            {
                originalFontSize = label.fontSize;
                originalAutoSize = label.enableAutoSizing;
                originalOverflow = label.overflowMode;
                styled = true;
            }
            label.enableAutoSizing = false;
            if (label.fontSize != Plugin.DoorTextSize.Value)
            {
                label.fontSize = Plugin.DoorTextSize.Value;
                LayoutRebuilder.MarkLayoutForRebuild(label.rectTransform);
            }
            label.overflowMode = TextOverflowModes.Overflow;
            label.text = hint;
            if (!missingItems && __instance._itemPanel != null) __instance._itemPanel.SetActive(true);
        }
        catch (Exception ex)
        {
            if (Time.unscaledTime >= nextError)
            {
                nextError = Time.unscaledTime + 30;
                Plugin.Instance.Log.LogWarning($"Native door hint: {ex}");
            }
        }
    }
    private static void Restore()
    {
        if (activeLabel != null)
        {
            if (styled)
            {
                activeLabel.fontSize = originalFontSize;
                activeLabel.enableAutoSizing = originalAutoSize;
                activeLabel.overflowMode = originalOverflow;
            }
            if (hint != null && activeLabel.text == hint)
            {
                activeLabel.text = originalName ?? "";
                if (activeItemPanel != null) activeItemPanel.SetActive(originalPanelActive);
            }
        }
        activeLabel = null;
        activeItemPanel = null;
        hint = null;
        styled = false;
    }
}

