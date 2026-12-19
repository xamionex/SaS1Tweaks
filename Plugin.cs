using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Timers;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.NET.Common;
using HarmonyLib;
using ProjectTower.director;
using ProjectTower.gamestate;

namespace SaS1Tweaks
{
    [BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
    [BepInDependency("amione.SaS1ModOptions", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("LeonUzumakiX.SaSTogether", BepInDependency.DependencyFlags.SoftDependency)]
    public class SaS1Tweaks : BasePlugin
    {
        internal static SaS1Tweaks Instance;

        internal static ConfigEntry<bool> SkipInvalidInventoryItems;

        internal PlayerTweaks Player1 { get; private set; }
        internal PlayerTweaks Player2 { get; private set; }

        private FileSystemWatcher _configWatcher;
        private Timer _debounceTimer;

        internal PlayerTweaks GetTweaks(int playerId)
        {
            return PlayerSlot(playerId) == 1 ? Player1 : Player2;
        }

        /// <summary>
        ///     Maps a raw Player.ID to the Player 1 or Player 2 tab. Player 1 is the main player and
        ///     Player 2 is the co-op player, regardless of which object index the game assigned.
        /// </summary>
        internal static int PlayerSlot(int playerId)
        {
            if (playerId == GameStateManager.mainPlayerIdx)
                return 1;
            if (playerId == GameStateManager.coopPlayerIdx)
                return 2;
            return playerId == 1 ? 2 : 1;
        }

        public override void Load()
        {
            Instance = this;

            Player1 = new PlayerTweaks(Config, "Player 1");
            Player2 = new PlayerTweaks(Config, "Player 2");

            SkipInvalidInventoryItems = Config.Bind("Inventory", "SkipInvalidInventoryItems", true,
                "Temporarily hide inventory entries with invalid catalog indexes so loading a save and opening the item picker cannot crash on unknown items.");

            GlobalSettings.Bind(Config);
            HookMatchmakingGuard(Config);

            var modOptionsType = Type.GetType("SaS1ModOptions.SaS1ModOptions, amione.SaS1ModOptions");
            if (modOptionsType != null)
            {
                TryRegisterModOptions();
                Log.LogInfo("Registered configs with SaS1ModOptions.");
            }
            else
            {
                Log.LogInfo("SaS1ModOptions not present, config file only.");
            }

            StartConfigWatcher();
            HarmonyInstance.PatchAll();
            VerifyPatch(typeof(CamMgr), "Update", "transpiler");

            Log.LogInfo(PluginInfo.PluginName + " v" + PluginInfo.PluginVersion + " loaded.");
        }

        private void VerifyPatch(Type type, string methodName, string kind)
        {
            MethodBase method = AccessTools.Method(type, methodName);
            Patches info = method == null ? null : Harmony.GetPatchInfo(method);
            int count = 0;
            if (info != null)
            {
                switch (kind)
                {
                    case "prefix":
                        count = info.Prefixes.Count(p => p.owner == HarmonyInstance.Id);
                        break;
                    case "postfix":
                        count = info.Postfixes.Count(p => p.owner == HarmonyInstance.Id);
                        break;
                    case "finalizer":
                        count = info.Finalizers.Count(p => p.owner == HarmonyInstance.Id);
                        break;
                    case "transpiler":
                        count = info.Transpilers.Count(p => p.owner == HarmonyInstance.Id);
                        break;
                }
            }

            if (count > 0)
                Log.LogInfo("[Tweaks] " + type.Name + "." + methodName + " " + kind + " active.");
            else
                Log.LogWarning("[Tweaks] " + type.Name + "." + methodName + " " + kind + " NOT active.");
        }

        public override bool Unload()
        {
            if (_configWatcher != null)
            {
                _configWatcher.Dispose();
                _configWatcher = null;
            }

            if (_debounceTimer != null)
            {
                _debounceTimer.Dispose();
                _debounceTimer = null;
            }

            HarmonyInstance.UnpatchSelf();
            return true;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void TryRegisterModOptions()
        {
            RegisterPlayerEntries("Player 1", Player1, 1);
            RegisterPlayerEntries("Player 2", Player2, 101);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(SkipInvalidInventoryItems, "Tweaks", "Inventory",
                "Skip Invalid Inventory Items", 201);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.EnableExtraSaveSlots, "Tweaks", "Saves",
                "Enable Extra Save Slots", 211);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.SaveSlots, "Tweaks", "Saves",
                "Save Slots", 212);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.SaveOnLeave, "Tweaks", "Saves",
                "Save Characters On Leave", 213, false, GlobalSettings.LeaveModes);

            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.Player1AimsCamera, "Tweaks", "Camera",
                "Player 1 Aims Camera", 301);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.Player2AimsCamera, "Tweaks", "Camera",
                "Player 2 Aims Camera", 302);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.Player1MovesCameraWhenAiming, "Tweaks",
                "Camera", "Player 1 Moves Camera When Aiming", 303);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.Player2MovesCameraWhenAiming, "Tweaks",
                "Camera", "Player 2 Moves Camera When Aiming", 304);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.CameraPriority, "Tweaks", "Camera",
                "Camera Priority", 305, false, GlobalSettings.PriorityModes);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.P2FinisherEffects, "Tweaks", "Camera",
                "P2 Finisher Effects", 306);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.P2HitEffects, "Tweaks", "Camera",
                "P2 Hit Effects", 307);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.SuppressMenuTeleport, "Tweaks",
                "Co-op", "Suppress Menu Teleport", 308);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(GlobalSettings.P2CanTriggerDoors, "Tweaks",
                "Co-op", "P2 Can Trigger Doors", 309);

            SaS1ModOptions.SaS1ModOptions.RegisterKeybind(GlobalSettings.P1AimsCameraBindEntry, "Tweaks",
                "Camera", "P1 Aims Camera Keybind", 401);
            SaS1ModOptions.SaS1ModOptions.RegisterKeybind(GlobalSettings.TogglePriorityBindEntry, "Tweaks",
                "Camera", "Toggle Camera Priority Keybind", 402);
            SaS1ModOptions.SaS1ModOptions.RegisterKeybind(GlobalSettings.CyclePriorityBindEntry, "Tweaks",
                "Camera", "Cycle Camera Priority Keybind", 403);
        }

        private static void RegisterPlayerEntries(string category, PlayerTweaks tweaks, int orderBase)
        {
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(tweaks.HealthRegen, "Tweaks", category, "Health Regen", orderBase);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(tweaks.StaminaRegen, "Tweaks", category, "Stamina Regen", orderBase + 1);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(tweaks.ManaRegen, "Tweaks", category, "Mana Regen", orderBase + 2);

            SaS1ModOptions.SaS1ModOptions.RegisterConfig(tweaks.DamageMultiplier, "Tweaks", category, "Damage Multiplier",
                orderBase + 3, false, null, true);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(tweaks.DefenseMultiplier, "Tweaks", category, "Defense Multiplier",
                orderBase + 4, false, null, true);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(tweaks.BlockStaminaMultiplier, "Tweaks", category,
                "Block Stamina Multiplier", orderBase + 5, false, null, true);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(tweaks.ParryWindowFrames, "Tweaks", category,
                "Parry Window (frames)", orderBase + 6);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(tweaks.DropRateMultiplier, "Tweaks", category, "Drop Rate Multiplier",
                orderBase + 7, false, null, true);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(tweaks.NoSaltDrop, "Tweaks", category, "No Salt Drop on Death",
                orderBase + 8);
        }

        /// <summary>
        ///     Every per-player Tweaks entry is a gameplay change for matchmaking purposes. The
        ///     values are already bound; this reports whether any of them is currently non-default
        ///     and rechecks the full set whenever one of them changes.
        /// </summary>
        private void HookMatchmakingGuard(ConfigFile configFile)
        {
            var settings = new Dictionary<ConfigEntryBase, string>();
            AddTweaks(settings, Player1, "Player 1");
            AddTweaks(settings, Player2, "Player 2");
            SaSTogetherBridge.Hook(configFile, PluginInfo.PluginGuid, settings);
        }

        private static void AddTweaks(Dictionary<ConfigEntryBase, string> settings, PlayerTweaks tweaks, string player)
        {
            settings[tweaks.HealthRegen] = "Tweaks " + player + " Health Regen";
            settings[tweaks.StaminaRegen] = "Tweaks " + player + " Stamina Regen";
            settings[tweaks.ManaRegen] = "Tweaks " + player + " Mana Regen";
            settings[tweaks.DamageMultiplier] = "Tweaks " + player + " Damage Multiplier";
            settings[tweaks.DefenseMultiplier] = "Tweaks " + player + " Defense Multiplier";
            settings[tweaks.BlockStaminaMultiplier] = "Tweaks " + player + " Block Stamina Multiplier";
            settings[tweaks.ParryWindowFrames] = "Tweaks " + player + " Parry Window (frames)";
            settings[tweaks.DropRateMultiplier] = "Tweaks " + player + " Drop Rate Multiplier";
            settings[tweaks.NoSaltDrop] = "Tweaks " + player + " No Salt Drop";
        }

        private void StartConfigWatcher()
        {
            string configDirectory = Path.GetDirectoryName(Config.ConfigFilePath);
            string configFileName = Path.GetFileName(Config.ConfigFilePath);
            if (string.IsNullOrEmpty(configDirectory) || string.IsNullOrEmpty(configFileName))
                return;

            _configWatcher = new FileSystemWatcher(configDirectory, configFileName);
            _configWatcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size;
            _configWatcher.EnableRaisingEvents = true;
            _configWatcher.Changed += OnConfigFileChanged;

            _debounceTimer = new Timer(1000.0);
            _debounceTimer.AutoReset = false;
            _debounceTimer.Elapsed += OnConfigReload;
        }

        private void OnConfigFileChanged(object sender, FileSystemEventArgs e)
        {
            if (_debounceTimer == null)
                return;

            _debounceTimer.Stop();
            _debounceTimer.Start();
        }

        private void OnConfigReload(object sender, ElapsedEventArgs e)
        {
            try
            {
                Config.Reload();
                Log.LogInfo("Configuration reloaded.");
            }
            catch (Exception ex)
            {
                Log.LogError("Configuration reload failed: " + ex);
            }
        }
    }
}
