# Fish Preview

A Stardew Valley mod that shows which fish you're reeling in. If it gets away, it floats off above your head so you can see what you lost.

<img src="docs/demo.gif" width="375" alt="A pufferfish shown beside the fishing bar, then floating up and fading away above the angler after it escapes">

Anyone nearby with the mod sees your lost fish too. Fish you've never caught show up as a question mark.

## Settings

If you have [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098), you can change these in-game. Otherwise, launch the game once to create `config.json` in the mod's folder, and restart after changing it. Everything is on by default and only affects your own screen.

| Setting | What it shows |
|---|---|
| `ShowFishPreview` | the fish on your hook, next to the fishing bar |
| `ShowYourOwnLostFish` | fish you lose |
| `ShowOthersLostFish` | fish lost by other players in the same area |

## Multiplayer

You can play with people who don't have the mod, they just won't see any of this. The host needs SMAPI for farmhands to see each other's lost fish.

## Install

You'll need Stardew Valley 1.6.15 or newer and [SMAPI](https://smapi.io) 4.1.10 or newer.

Download the zip from the [latest release](https://github.com/logixism/stardew-fish-preview/releases/latest) and unzip it into your game's `Mods` folder.

To build it yourself, install the [.NET SDK](https://dotnet.microsoft.com/download) and run `dotnet build -c Release` in a copy of this repo. That also puts the mod in your `Mods` folder.

## Credits

The idea comes from [Regret Pedestals](https://steamcommunity.com/sharedfiles/filedetails/?id=2766379837), a Binding of Isaac mod that does this with items you didn't take.
