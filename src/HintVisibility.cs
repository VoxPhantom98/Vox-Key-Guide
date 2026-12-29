namespace Vox.KeyGuide;

internal static class HintVisibility
{
    internal static bool ShouldShow(bool enabled, bool initialized, bool playerAlive,
        bool hasKey, bool eligibleTarget, bool buttonsVisible, bool errorVisible) =>
        enabled && initialized && playerAlive && hasKey && eligibleTarget &&
        (buttonsVisible || errorVisible);
}
