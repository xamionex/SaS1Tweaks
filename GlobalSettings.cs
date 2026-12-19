using System;
using BepInEx.Configuration;

namespace SaS1Tweaks
{
    internal static class GlobalSettings
    {
        internal const int VanillaSaveSlots = 10;
        internal const int MinSaveSlots = 10;
        internal const int MaxSaveSlots = 40;
        internal const int DefaultSaveSlots = 20;

        internal const string PriorityMidpoint = "Midpoint";
        internal const string PriorityPlayer1 = "Player 1";
        internal const string PriorityPlayer2 = "Player 2";

        internal static readonly string[] PriorityModes =
        {
            PriorityMidpoint, PriorityPlayer1, PriorityPlayer2
        };

        internal static ConfigEntry<bool> Player1AimsCamera;
        internal static ConfigEntry<bool> Player2AimsCamera;
        internal static ConfigEntry<bool> Player1MovesCameraWhenAiming;
        internal static ConfigEntry<bool> Player2MovesCameraWhenAiming;
        internal static ConfigEntry<string> CameraPriority;
        internal static ConfigEntry<bool> P2FinisherEffects;
        internal static ConfigEntry<bool> P2HitEffects;
        internal static ConfigEntry<bool> SuppressMenuTeleport;
        internal static ConfigEntry<bool> P2CanTriggerDoors;
        internal static ConfigEntry<bool> EnableExtraSaveSlots;
        internal static ConfigEntry<int> SaveSlots;
        internal static ConfigEntry<string> SaveOnLeave;
        internal const string LeaveOff = "Off";
        internal const string LeavePlayer1 = "Only Player 1";
        internal const string LeavePlayer2 = "Only Player 2";
        internal const string LeaveBoth = "Both Players";
        internal static readonly string[] LeaveModes = { LeaveOff, LeavePlayer1, LeavePlayer2, LeaveBoth };

        internal static ConfigEntry<string> P1AimsCameraBindEntry;
        internal static ConfigEntry<string> TogglePriorityBindEntry;
        internal static ConfigEntry<string> CyclePriorityBindEntry;

        internal static Keybind P1AimsCameraBind;
        internal static Keybind TogglePriorityBind;
        internal static Keybind CyclePriorityBind;

        internal static void Bind(ConfigFile config)
        {
            Player1AimsCamera = config.Bind("Camera", "Player1AimsCamera", true,
                "When true, Player 1's look input pans the camera. Turn it off to stop P1 from moving the view.");
            Player2AimsCamera = config.Bind("Camera", "Player2AimsCamera", false,
                "When true, Player 2's look input pans the shared camera. Turn it off to stop P2 from moving the view.");
            Player1MovesCameraWhenAiming = config.Bind("Camera", "Player1MovesCameraWhenAiming", false,
                "When true, Player 1's aim moves the camera. Turn it off to keep the camera fixed while P1 aims.");
            Player2MovesCameraWhenAiming = config.Bind("Camera", "Player2MovesCameraWhenAiming", false,
                "When true, Player 2's aim moves the shared camera. Turn it off to keep the camera fixed while P2 aims.");
            CameraPriority = config.Bind("Camera", "CameraPriority", PriorityMidpoint,
                new ConfigDescription(
                    "Which player the shared co-op camera centres on. Midpoint is vanilla. Player 1 and Player 2 follow that player.",
                    new AcceptableValueList<string>(PriorityModes)));
            P2FinisherEffects = config.Bind("Camera", "P2FinisherEffects", true,
                "Mirrors Player 2's finisher camera framing and zoom to the shared camera. Vanilla applies those changes only to P2's unused camera.");
            P2HitEffects = config.Bind("Camera", "P2HitEffects", true,
                "Mirrors Player 2's hit quake to the shared camera. Vanilla applies direct P2 quake writes only to P2's unused camera.");

            SuppressMenuTeleport = config.Bind("Co-op", "SuppressMenuTeleport", true,
                "When enabled, closing a menu or dialog will not teleport the menu opener to their co-op partner.");

            P2CanTriggerDoors = config.Bind("Co-op", "P2 Can Trigger Doors", true,
                "When enabled, Player 2 can lead through layer-change doors in shared-screen co-op. " +
                "Player 1 is moved to Player 2's destination instead of Player 2 being snapped back.");

            P1AimsCameraBindEntry = config.Bind("Keybinds", "P1 Aims Camera", "None|F1|-29|-20|1",
                "Toggle Player 1 Aims Camera. Default keyboard F1, gamepad RS+LB.");
            TogglePriorityBindEntry = config.Bind("Keybinds", "Toggle Camera Priority", "None|F2|-29|-21|1",
                "Toggle camera priority for the pressing player. Default keyboard F2, gamepad RS+LT.");
            CyclePriorityBindEntry = config.Bind("Keybinds", "Cycle Camera Priority", "None|F3|-29|-19|1",
                "Cycle camera priority Midpoint -> Player 1 -> Player 2. Default keyboard F3, gamepad RS+RT.");

            EnableExtraSaveSlots = config.Bind("Saves", "Enable Extra Save Slots", false,
                "Opt in to more than the vanilla 10 save slots. When off, the character menu behaves like vanilla. " +
                "Takes effect after restarting the game.");
            SaveSlots = config.Bind("Saves", "Save Slots", DefaultSaveSlots,
                new ConfigDescription(
                    "Number of save slots in the Load Game menu when Enable Extra Save Slots is on (10-40). " +
                    "The list scrolls when there are more rows than visible. Takes effect after restarting the game.",
                    new AcceptableValueRange<int>(MinSaveSlots, MaxSaveSlots)));

            SaveOnLeave = config.Bind("Saves", "SaveOnLeave", LeaveOff,
                new ConfigDescription(
                    "Which characters are saved when the game window is closed during gameplay. With SaS1SplitScreen it also applies when Player 2 leaves split screen.",
                    new AcceptableValueList<string>(LeaveModes)));

            P1AimsCameraBind = new Keybind(P1AimsCameraBindEntry);
            TogglePriorityBind = new Keybind(TogglePriorityBindEntry);
            CyclePriorityBind = new Keybind(CyclePriorityBindEntry);
        }

        internal static string Priority => CameraPriority != null ? CameraPriority.Value : PriorityMidpoint;

        internal static int GetSaveSlotCount()
        {
            if (EnableExtraSaveSlots?.Value != true) return VanillaSaveSlots;
            var value = SaveSlots?.Value ?? DefaultSaveSlots;
            if (value < MinSaveSlots) return MinSaveSlots;
            if (value > MaxSaveSlots) return MaxSaveSlots;
            return value;
        }
    }
}
