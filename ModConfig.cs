namespace FishPreview;

/// <summary>The player's settings, read from <c>config.json</c>. Each player's settings only affect their own screen.</summary>
internal sealed class ModConfig
{
    /// <summary>Whether to show the hooked fish beside the fishing bar.</summary>
    public bool ShowFishPreview { get; set; } = true;

    /// <summary>Whether to show the fish floating away when you lose it.</summary>
    public bool ShowYourOwnLostFish { get; set; } = true;

    /// <summary>Whether to show the fish floating away when another player in your location loses it.</summary>
    public bool ShowOthersLostFish { get; set; } = true;
}
