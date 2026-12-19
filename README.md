# SaS1Tweaks

Note: AI was used for writing some of the code in this mod

When SaSTogether is installed, changing a per-player Tweaks setting, or starting with one already non-default, locks quick match and random invasions while it is non-default. Turning the settings back to their defaults unlocks immediately. Friends can still join, and the mod works without SaSTogether.

Gameplay and quality of life settings for Salt and Sanctuary. Settings live in Mod Options under
the Tweaks tab, or in the BepInEx config file when Mod Options is not installed.

This mod is part of the Salt and Sacrifice mod port for Salt and Sanctuary. It requires
[SaltedBepInEx](https://github.com/xamionex/SaltedBepInEx).

Every gameplay value defaults to vanilla. The stat regen rates start at 0, the parry window
starts at 12 frames, and all damage, defense, block and drop settings start at 1. P2 Can
Trigger Doors is on by default; turning it off restores the vanilla P2 snap-back.

## Features

Per player:

- Health, stamina and mana regen.
- Damage and defense multipliers.
- Block stamina multiplier.
- Absolute parry window in frames. The default is 12 frames (0.2 s) at 60 fps, which matches
  the SaS1 vanilla window.
- Drop rate multiplier and no salt drop on death.

Inventory:

- Skip invalid inventory entries so a corrupt or modded item cannot crash loading a save, the
  loadout picker or the main inventory. The save file is not modified.

Saves:

- Save Characters On Leave (default Off) saves Player 1, Player 2 or both when the game window
  is closed during gameplay, and when Player 2 leaves split screen with SaS1SplitScreen. The
  game's own quit menus already save. Force killing the game still loses unsaved progress.
- Enable Extra Save Slots (default off) and Save Slots (10 to 40, default 20). When enabled, the
  Load Game character list keeps the 2 column x 5 row layout, scrolls rows with the mouse wheel or
  selection, shows a scrollbar, and draws the 1-based slot number in the top-left of every card.
  Up/Down move within the column and wrap to the opposite column at the top/bottom like vanilla;
  Left/Right toggle between the two columns on the current row. When disabled the vanilla 10 slot
  menu is used. Changing these settings takes effect after restarting the game.

Camera and co-op:

- Aim camera toggles and camera priority for each player.
- On-screen yellow feedback for camera toggle and priority changes for 1.5 seconds.
- P2 finisher and hit effects on the shared camera.
- Suppress Menu Teleport.
- P2 Can Trigger Doors: in shared-screen co-op, Player 2 can lead through layer-change
  doors and Player 1 is moved to Player 2's destination. Default on.
- Camera keybinds default to F1, F2 and F3.
- Camera keybinds are ignored while SaS1DevTools freecam is active.

## Install

1. Install SaltedBepInEx and check that the game starts through `run_bepinex.sh`.
2. Copy `amione.SaS1Tweaks.dll` into `BepInEx/plugins/SaS1Tweaks/`.
3. Start the game and open Mods, then the Tweaks tab.

The config file is `BepInEx/config/amione.SaS1Tweaks.cfg`.

## Notes

- Damage scaling applies only to player-owned hits.
- Defense scaling is applied after vanilla defense. 2 halves damage, 0.5 doubles it.
- Block Stamina Multiplier scales the stamina consumed while blocking. Higher values consume
  more, unlike the SaS2 setting which scales the absorbed fraction.
- Parry Window (frames) is absolute: it replaces the vanilla window instead of multiplying it.
  SaS1 vanilla is 12 frames (0.2 s) for most weapons and 18 frames (0.3 s) for some. Shield
  smash has no parry window and is left alone. Set it to 0 to disable parrying.
- Drop rate scaling uses the same value as the inventory stat display.
- Parry cooldown, mouse inversion and flask regeneration are not ported. SaS1 has no separate
  parry cooldown or refillable flask system.
- P2 Can Trigger Doors only applies to shared-screen co-op. With it off, or in split-screen,
  the vanilla behavior is kept: Player 2 is snapped back to the pre-move position when the
  destination layer's indoor state does not match Player 1's current layer. PvP also keeps
  vanilla behavior. When P1 is dead or in a dark menu, P1 is not moved to P2's destination.
- P2 Dagger Focus is not ported. SaS1SplitScreen still provides independent doors for
  split-screen play.

## Build

The `lib/` folder must contain the game and BepInEx assemblies and is ignored by git.

    mkdir -p lib
    GAME="/path/to/Salt and Sanctuary"
    cp "$GAME/Salt.exe" "$GAME/FNA.dll" "$GAME/Steamworks.NET.dll" lib/
    cp "$GAME/BepInEx/core/"*.dll lib/
    cp ../SaS1ModOptions/SaS1ModOptions/plugins/amione.SaS1ModOptions.dll lib/
    dotnet build -c Release

The release is written to `SaS1Tweaks.zip`.
