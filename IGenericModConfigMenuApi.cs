using System;
using StardewModdingAPI;

namespace FishPreview;

/// <summary>The parts of Generic Mod Config Menu's API used by this mod. This must be public so SMAPI can map it.</summary>
public interface IGenericModConfigMenuApi
{
    /// <summary>Register a mod whose config can be edited through the menu.</summary>
    void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);

    /// <summary>Add a checkbox to the mod's config page.</summary>
    void AddBoolOption(IManifest mod, Func<bool> getValue, Action<bool> setValue, Func<string> name, Func<string>? tooltip = null, string? fieldId = null);
}
