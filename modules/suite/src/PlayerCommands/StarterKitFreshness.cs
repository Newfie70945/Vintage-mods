using Vintagestory.API.Datastructures;

namespace BlockLogger.PlayerCommands;

internal static class StarterKitFreshness
{
    // Rebase the saved clock on the claimed copy. Keep elapsed transition progress,
    // including fermentation, and never modify the administrator's template.
    internal static void Rebase(ITreeAttribute attributes, double now)
    {
        var state = attributes.GetTreeAttribute("transitionstate");
        if (state?.TryGetDouble("lastUpdatedTotalHours") is double last)
        {
            if (state.TryGetDouble("createdTotalHours") is double created)
                state.SetDouble("createdTotalHours", now - Math.Max(0, last - created));
            state.SetDouble("lastUpdatedTotalHours", now);
        }
        foreach (var pair in attributes)
        {
            if (pair.Value is ItemstackAttribute item && item.value?.Attributes is { } nested)
                Rebase(nested, now);
            else if (pair.Value is ITreeAttribute tree)
                Rebase(tree, now);
            else if (pair.Value is TreeArrayAttribute trees)
                foreach (var child in trees.value)
                    if (child != null) Rebase(child, now);
        }
    }
}
