using EFT.Quests;
using EFT.UI;
using EFT.UI.Quests;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vox.KeyGuide;

internal static class QuestSection
{
    private const string NodeName = "VoxKeyGuide.RequiredKeys";
    private static readonly List<TextMeshProUGUI> Labels = [];

    internal static void Tick()
    {
        for (int i = Labels.Count - 1; i >= 0; i--)
        {
            var label = Labels[i];
            if (label == null) { Labels.RemoveAt(i); continue; }
            if (!Plugin.QuestHints.Value) { label.gameObject.SetActive(false); continue; }
            if (!label.gameObject.activeInHierarchy) continue;
            var parent = label.transform.parent;
            // Quest rows are also populated asynchronously. Stay below later rows.
            if (parent != null && label.transform.GetSiblingIndex() != parent.childCount - 1)
            {
                label.transform.SetAsLastSibling();
                LayoutRebuilder.MarkLayoutForRebuild(parent.TryCast<RectTransform>());
            }
        }
    }

    internal static void Show(QuestObjectivesView? objectives, TMP_Text? styleSource, Quest? quest)
    {
        ShowInContainer(objectives?._container, styleSource, quest?.Template.Id);
    }

    internal static void ShowInContainer(RectTransform? container, TMP_Text? styleSource, string? questId)
    {
        if (container == null) return;
        var existing = container.Find(NodeName);
        if (!Plugin.QuestHints.Value || string.IsNullOrEmpty(questId))
        {
            if (existing != null) existing.gameObject.SetActive(false);
            return;
        }
        try
        {
            TextMeshProUGUI label;
            if (existing == null)
            {
                var node = new GameObject(NodeName);
                node.AddComponent<RectTransform>();
                node.transform.SetParent(container, false);
                label = node.AddComponent<TextMeshProUGUI>();
                Labels.Add(label);
                if (styleSource != null)
                {
                    label.font = styleSource.font;
                    label.fontSharedMaterial = styleSource.fontSharedMaterial;
                    label.fontSize = styleSource.fontSize;
                    label.color = styleSource.color;
                }
                else label.fontSize = 18;
                label.enableAutoSizing = false;
                label.richText = true;
                label.raycastTarget = false;
                label.alignment = TextAlignmentOptions.TopLeft;
                label.textWrappingMode = TextWrappingModes.Normal;
                label.overflowMode = TextOverflowModes.Overflow;
                label.margin = new Vector4(0, 12, 0, 10);
                var layout = node.AddComponent<LayoutElement>();
                layout.flexibleWidth = 1;
                var fitter = node.AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var rect = label.rectTransform;
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = new Vector2(1, 1);
                rect.pivot = new Vector2(0.5f, 1);
                rect.sizeDelta = new Vector2(0, 80);
            }
            else label = existing.GetComponent<TextMeshProUGUI>();

            Plugin.Quests.TryGetValue(questId, out var keys);
            if (!QuestKeyData.ShouldShow(keys, Plugin.ShowKeylessQuests.Value))
            {
                label.gameObject.SetActive(false);
                return;
            }
            label.text = QuestKeyData.Append("", keys, Plugin.KeyName).TrimStart();
            label.transform.SetAsLastSibling();
            label.gameObject.SetActive(true);
            LayoutRebuilder.MarkLayoutForRebuild(container);
        }
        catch (Exception ex) { Plugin.Instance.Log.LogWarning($"Quest key section: {ex}"); }
    }

    internal static void Hide(QuestObjectivesView? objectives)
    {
        var node = objectives?._container?.Find(NodeName);
        if (node != null) node.gameObject.SetActive(false);
    }
}

[HarmonyPatch(typeof(MainQuestTabView), nameof(MainQuestTabView.SelectChapter))]
internal static class StoryChapterKeysPatch
{
    [HarmonyPostfix]
    private static void Postfix(MainQuestTabView __instance, QuestChapter __0)
    {
        var list = __instance._tasksView?._mainTasksList;
        QuestSection.ShowInContainer(list?._conditionsContainer,
            list?._conditionsViewTemplate?._descriptionField, __0?.Template.Id);
    }
}

public sealed class QuestSectionTracker : MonoBehaviour
{
    public QuestSectionTracker(IntPtr pointer) : base(pointer) { }
    private const float LayoutCheckInterval = 0.25f;
    private float nextUpdate;
    public void Update()
    {
        if (Time.unscaledTime < nextUpdate) return;
        nextUpdate = Time.unscaledTime + LayoutCheckInterval;
        try { QuestSection.Tick(); }
        catch (Exception ex) { Plugin.Instance.Log.LogDebug($"Quest section layout: {ex.Message}"); }
    }
}

[HarmonyPatch(typeof(QuestView), nameof(QuestView.UpdateView))]
internal static class TraderQuestKeysPatch
{
    [HarmonyPostfix]
    private static void Postfix(QuestView __instance) => QuestSection.Show(
        __instance._objectivesBlock, __instance._descriptionPanel?._description, __instance._quest);
}

[HarmonyPatch(typeof(NotesTask), nameof(NotesTask.OpenTask))]
internal static class TaskQuestKeysPatch
{
    [HarmonyPostfix]
    private static void Postfix(NotesTask __instance)
    {
        var panel = __instance._taskDescription;
        QuestSection.Show(panel?._objectivesView?.TryCast<QuestObjectivesView>(), panel?._description, __instance._quest);
    }
}

[HarmonyPatch(typeof(QuestView), nameof(QuestView.Close))]
internal static class TraderClosePatch
{
    [HarmonyPostfix]
    private static void Postfix(QuestView __instance) => QuestSection.Hide(__instance._objectivesBlock);
}

[HarmonyPatch(typeof(NotesTaskDescriptionShort), nameof(NotesTaskDescriptionShort.Close))]
internal static class TasksClosePatch
{
    [HarmonyPostfix]
    private static void Postfix(NotesTaskDescriptionShort __instance) =>
        QuestSection.Hide(__instance._objectivesView?.TryCast<QuestObjectivesView>());
}

