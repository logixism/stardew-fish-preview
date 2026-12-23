using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Menus;

namespace FishPreview;

/// <summary>Draws the hooked fish beside the vanilla fishing bar, and shows it floating away if it's lost.</summary>
internal sealed class ModEntry : Mod
{
    private const string SonarBobberId = "(O)SonarBobber";

    /// <summary>The message type sent to other players' copies of this mod when a fish is lost, containing its qualified item ID.</summary>
    private const string LostFishMessage = "LostFish";

    /// <summary>How long a lost fish takes to fade out, in milliseconds.</summary>
    private const float LostFishDuration = 1000f;

    /// <summary>How far a lost fish rises while it fades, in world pixels.</summary>
    private const float LostFishRise = 16f;

    /// <summary>The center of a lost fish when it appears, relative to the angler's position: just above their head.</summary>
    private static readonly Vector2 LostFishOffset = new(Game1.tileSize / 2f, -128f);

    /// <summary>The panel's size on screen: a 24px sprite at the game's 4x pixel scale.</summary>
    private const int PanelSize = 96;

    /// <summary>The panel's X offset from the fishing bar when drawn to its right.</summary>
    private const int RightOffset = 176;

    /// <summary>The panel's X offset from the fishing bar when drawn to its left.</summary>
    private const int LeftOffset = -124;

    /// <summary>How much further out to draw the panel when the game's Challenge Bait counter is next to the bar.</summary>
    private const int ChallengeBaitWidth = 92;

    /// <summary>The Challenge Bait counter's Y offset from the fishing bar.</summary>
    private const int ChallengeBaitTop = 24;

    /// <summary>The wooden frame in <see cref="Game1.mouseCursors"/>.</summary>
    private static readonly Rectangle PanelSource = new(293, 360, 24, 24);

    /// <summary>The question mark in <see cref="Game1.mouseCursors"/>.</summary>
    private static readonly Rectangle QuestionMarkSource = new(330, 357, 7, 13);

    /// <summary>The fish on each local player's hook, or <c>null</c> if they've never caught it.</summary>
    private readonly PerScreen<Item?> knownFish = new();

    /// <summary>The fishing bar each local player is using, or <c>null</c> once its fish has been lost.</summary>
    private readonly PerScreen<BobberBar?> hookedBar = new();

    private ModConfig config = null!; // set in Entry

    /// <inheritdoc />
    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Display.MenuChanged += this.OnMenuChanged;
        helper.Events.Display.RenderedActiveMenu += this.OnRenderedActiveMenu;
        helper.Events.Multiplayer.ModMessageReceived += this.OnModMessageReceived;
    }

    /// <summary>Add the settings to Generic Mod Config Menu, if it's installed.</summary>
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var menu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (menu is null)
            return;

        menu.Register(
            this.ModManifest,
            reset: () => this.config = new ModConfig(),
            save: () => this.Helper.WriteConfig(this.config)
        );
        menu.AddBoolOption(
            this.ModManifest,
            getValue: () => this.config.ShowFishPreview,
            setValue: value => this.config.ShowFishPreview = value,
            name: () => "Fish preview",
            tooltip: () => "Show the fish on your hook next to the fishing bar."
        );
        menu.AddBoolOption(
            this.ModManifest,
            getValue: () => this.config.ShowYourOwnLostFish,
            setValue: value => this.config.ShowYourOwnLostFish = value,
            name: () => "Your lost fish",
            tooltip: () => "Show the fish floating away when you lose it."
        );
        menu.AddBoolOption(
            this.ModManifest,
            getValue: () => this.config.ShowOthersLostFish,
            setValue: value => this.config.ShowOthersLostFish = value,
            name: () => "Other players' lost fish",
            tooltip: () => "Show the fish floating away when another player in the same area loses it."
        );
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        this.knownFish.Value = null;
        this.hookedBar.Value = e.NewMenu as BobberBar;

        if (e.NewMenu is BobberBar bar)
        {
            Item fish = ItemRegistry.Create(bar.whichFish);
            if (Game1.player.fishCaught.ContainsKey(fish.QualifiedItemId))
                this.knownFish.Value = fish;
        }
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        // This also covers the bar being force-closed, which sets the same fields.
        if (this.hookedBar.Value is not { fadeOut: true, distanceFromCatching: <= 0f } bar)
            return;
        this.hookedBar.Value = null;

        string fishId = ItemRegistry.GetDataOrErrorItem(bar.whichFish).QualifiedItemId;

        if (this.config.ShowYourOwnLostFish)
            ShowLostFish(Game1.player, fishId);

        // Always tell the other players, since whether they see it is up to their own settings.
        if (Context.IsMultiplayer)
            this.Helper.Multiplayer.SendMessage(fishId, LostFishMessage, new[] { this.ModManifest.UniqueID });
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (!this.config.ShowOthersLostFish || e.FromModID != this.ModManifest.UniqueID || e.Type != LostFishMessage)
            return;

        if (Game1.GetPlayer(e.FromPlayerID, onlyOnline: true) is { } angler)
            ShowLostFish(angler, e.ReadAs<string>());
    }

    /// <summary>Show a lost fish rising and fading above the angler, if they're in the current player's location.</summary>
    private static void ShowLostFish(Farmer angler, string fishId)
    {
        GameLocation? location = Game1.currentLocation;
        if (location is null || !location.Equals(angler.currentLocation))
            return;

        // Like the preview, don't spoil fish the current player has never caught.
        string texture = Game1.mouseCursorsName;
        Rectangle source = QuestionMarkSource;
        if (Game1.player.fishCaught.ContainsKey(fishId))
        {
            ParsedItemData data = ItemRegistry.GetDataOrErrorItem(fishId);
            texture = data.GetTextureName();
            source = data.GetSourceRect();
        }

        Vector2 position = angler.Position + LostFishOffset - source.Size.ToVector2() * Game1.pixelZoom / 2f;
        location.temporarySprites.Add(new TemporaryAnimatedSprite(texture, source, position, flipped: false, alphaFade: 1f / LostFishDuration, Color.White)
        {
            scale = Game1.pixelZoom,
            motion = new Vector2(0f, -LostFishRise / LostFishDuration),
            timeBasedMotion = true,
            layerDepth = 1f
        });
    }

    private void OnRenderedActiveMenu(object? sender, RenderedActiveMenuEventArgs e)
    {
        if (!this.config.ShowFishPreview)
            return;

        // Like the vanilla bar's own contents, only draw once the bar is fully open.
        if (Game1.activeClickableMenu is not BobberBar { scale: 1f } bar)
            return;

        // The Sonar Bobber already makes the game draw its own preview.
        if (bar.bobbers.Contains(SonarBobberId))
            return;

        // The bar is positioned in world pixels, not UI pixels.
        Game1.StartWorldDrawInUI(e.SpriteBatch);
        this.DrawPreview(e.SpriteBatch, bar);
        Game1.EndWorldDrawInUI(e.SpriteBatch);
    }

    private void DrawPreview(SpriteBatch b, BobberBar bar)
    {
        bool hasCounter = bar.challengeBaitFishes > -1;
        int gap = hasCounter ? ChallengeBaitWidth : 0;

        // Switch sides where vanilla does for its own side panels, or sooner if the panel wouldn't fit.
        int viewportWidth = Game1.viewport.Width;
        bool onLeft = bar.xPositionOnScreen > Math.Min(viewportWidth * 0.75f, viewportWidth - RightOffset - gap - PanelSize);

        Vector2 position = bar.everythingShake + new Vector2(
            bar.xPositionOnScreen + (onLeft ? LeftOffset - gap : RightOffset + gap),
            bar.yPositionOnScreen + (hasCounter ? ChallengeBaitTop : 0)
        );

        Utility.drawWithShadow(b, Game1.mouseCursors, position, PanelSource, Color.White, 0f, Vector2.Zero, Game1.pixelZoom);

        if (this.knownFish.Value is { } fish)
            fish.drawInMenu(b, position + new Vector2((PanelSize - Game1.tileSize) / 2f), 1f);
        else
        {
            Vector2 center = position + new Vector2(PanelSize / 2f);
            Vector2 origin = QuestionMarkSource.Size.ToVector2() / 2f;
            b.Draw(Game1.mouseCursors, center, QuestionMarkSource, Color.White, 0f, origin, Game1.pixelZoom, SpriteEffects.None, 0.88f);
        }
    }
}
