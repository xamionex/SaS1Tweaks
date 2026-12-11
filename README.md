# SaS1Tweaks

Note: AI was used for writing some of the code in this mod

When SaSTogether is installed, changing a per-player Tweaks setting, or starting with one already non-default, locks quick match and random invasions while it is non-default. Turning the settings back to their defaults unlocks immediately. Friends can still join, and the mod works without SaSTogether.

Gameplay and quality of life settings for Salt and Sanctuary. Settings live in Mod Options under
the Tweaks tab, or in the BepInEx config file when Mod Options is not installed.

This mod is part of the Salt and Sacrifice mod port for Salt and Sanctuary. It requires
[SaltedBepInEx](https://github.com/xamionex/SaltedBepInEx).

## Features

Per player:

- Health, stamina and mana regen.
- Damage and defense multipliers.
- Block stamina and parry window multipliers.
- Drop rate multiplier and no salt drop on death.

Inventory:

- Skip invalid inventory entries so a corrupt or modded item cannot crash the loadout picker.
  The save file is not modified.

Camera and co-op:

- Aim camera toggles and camera priority for each player.
- P2 finisher and hit effects on the shared camera.
- Suppress Menu Teleport.
- Camera keybinds default to F1, F2 and F3.

## Install

1. Install SaltedBepInEx and check that the game starts through `run_bepinex.sh`.
2. Copy `amione.SaS1Tweaks.dll` into `BepInEx/plugins`.
3. Start the game and open Mods, then the Tweaks tab.

The config file is `BepInEx/config/amione.SaS1Tweaks.cfg`.

## Notes

- Damage scaling applies only to player-owned hits.
- Defense scaling is applied after vanilla defense. 2 halves damage, 0.5 doubles it.
- Drop rate scaling uses the same value as the inventory stat display.
- Parry cooldown, mouse inversion and flask regeneration are not ported. SaS1 has no separate
  parry cooldown or refillable flask system.
- P2 Dagger Focus and P2 Can Trigger Doors are not ported. Use SaS1SplitScreen for independent
  doors.

## Build

The `lib/` folder must contain the game and BepInEx assemblies and is ignored by git.

    mkdir -p lib
    GAME="/path/to/Salt and Sanctuary"
    cp "$GAME/Salt.exe" "$GAME/FNA.dll" "$GAME/Steamworks.NET.dll" lib/
    cp "$GAME/BepInEx/core/"*.dll lib/
    cp ../SaS1ModOptions/SaS1ModOptions/plugins/amione.SaS1ModOptions.dll lib/
    dotnet build -c Release

The release is written to `SaS1Tweaks.zip`.
