using System;
using System.Reflection;
using System.Text;
using HarmonyLib;
using MapEdit;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectTower;
using ProjectTower.config;
using ProjectTower.game;
using ProjectTower.gamestate;
using ProjectTower.hud;
using ProjectTower.player;

namespace SaS1Tweaks
{
    [HarmonyPatch]
    internal static class KeybindPatches
    {
        private static readonly bool[,] Held = new bool[3, 5];

        private static string _statusMessage = "";
        private static int _messageEndTime;

        private static bool _devToolsChecked;
        private static FieldInfo _devToolsInstanceField;
        private static PropertyInfo _devToolsGlobalProperty;
        private static object _devToolsGlobalInstance;
        private static FieldInfo _freeCamActiveField;

        [HarmonyPatch(typeof(PlayerMgr), "Update")]
        [HarmonyPostfix]
        private static void PlayerMgr_Update_Postfix()
        {
            if (IsDevToolsFreeCamActive())
                return;

            if (GameStateManager.gameState != 1)
                return;

            KeyboardState keyboard = GlobalInputMgr.ks;
            int mainId = GameStateManager.mainPlayerIdx;

            CheckKeyboard(0, GlobalSettings.P1AimsCameraBind, keyboard, mainId, ToggleAim);
            CheckKeyboard(1, GlobalSettings.TogglePriorityBind, keyboard, mainId, TogglePriority);
            CheckKeyboard(2, GlobalSettings.CyclePriorityBind, keyboard, mainId, _ => CyclePriority());

            for (int pad = 0; pad <= 3; pad++)
            {
                Player player = PlayerForPad(pad);
                if (player == null)
                {
                    Held[0, pad + 1] = false;
                    Held[1, pad + 1] = false;
                    Held[2, pad + 1] = false;
                    continue;
                }

                GamePadState gamepad = GamePad.GetState((PlayerIndex)pad);
                if (!gamepad.IsConnected)
                {
                    Held[0, pad + 1] = false;
                    Held[1, pad + 1] = false;
                    Held[2, pad + 1] = false;
                    continue;
                }

                int playerId = player.ID;
                CheckPad(0, GlobalSettings.P1AimsCameraBind, gamepad, pad, playerId, ToggleAim);
                CheckPad(1, GlobalSettings.TogglePriorityBind, gamepad, pad, playerId, TogglePriority);
                CheckPad(2, GlobalSettings.CyclePriorityBind, gamepad, pad, playerId, _ => CyclePriority());
            }
        }

        private static void CheckKeyboard(int bindIndex, Keybind bind, KeyboardState keyboard, int playerId,
            Action<int> action)
        {
            bool held = bind != null && bind.HeldKeyboard(keyboard);
            if (held && !Held[bindIndex, 0])
                action(playerId);
            Held[bindIndex, 0] = held;
        }

        private static void CheckPad(int bindIndex, Keybind bind, GamePadState gamepad, int pad, int playerId,
            Action<int> action)
        {
            bool held = bind != null && bind.HeldGamepad(gamepad);
            if (held && !Held[bindIndex, pad + 1])
                action(playerId);
            Held[bindIndex, pad + 1] = held;
        }

        // The game gives a controller that both players share to the co-op player, so it is checked first.
        private static Player PlayerForPad(int pad)
        {
            if (PlayerMgr.player == null)
                return null;

            int coopId = GameStateManager.coopPlayerIdx;
            if (coopId >= 0 && coopId < PlayerMgr.player.Length)
            {
                Player coop = PlayerMgr.player[coopId];
                if (coop != null && coop.active && coop.gamepadIdx == pad)
                    return coop;
            }

            foreach (Player player in PlayerMgr.player)
            {
                if (player != null && player.active && player.gamepadIdx == pad)
                    return player;
            }

            return null;
        }

        private static void ToggleAim(int playerId)
        {
            int slot = SaS1Tweaks.PlayerSlot(playerId);
            var entry = slot == 1 ? GlobalSettings.Player1AimsCamera : GlobalSettings.Player2AimsCamera;
            if (entry == null)
                return;

            entry.Value = !entry.Value;
            Announce("Player " + slot + " aims camera -> " + (entry.Value ? "ON" : "OFF"));
        }

        private static void TogglePriority(int playerId)
        {
            if (GlobalSettings.CameraPriority == null)
                return;

            int slot = SaS1Tweaks.PlayerSlot(playerId);
            string target = slot == 1 ? GlobalSettings.PriorityPlayer1 : GlobalSettings.PriorityPlayer2;
            string current = GlobalSettings.Priority;
            string next = current == target ? GlobalSettings.PriorityMidpoint : target;

            GlobalSettings.CameraPriority.Value = next;
            Announce("Camera priority -> " + next);
        }

        private static void CyclePriority()
        {
            if (GlobalSettings.CameraPriority == null)
                return;

            string current = GlobalSettings.Priority;
            string next = current == GlobalSettings.PriorityMidpoint
                ? GlobalSettings.PriorityPlayer1
                : current == GlobalSettings.PriorityPlayer1
                    ? GlobalSettings.PriorityPlayer2
                    : GlobalSettings.PriorityMidpoint;

            GlobalSettings.CameraPriority.Value = next;
            Announce("Camera priority -> " + next);
        }

        /// <summary>
        ///     True while SaS1DevTools freecam owns the camera. SaS1Tweaks keybinds are ignored
        ///     there so the two mods do not fight over the same keyboard and gamepad input.
        /// </summary>
        private static bool IsDevToolsFreeCamActive()
        {
            try
            {
                if (!_devToolsChecked)
                {
                    _devToolsChecked = true;
                    Type devToolsType = Type.GetType("SaS1DevTools.SaS1DevTools, amione.SaS1DevTools");
                    if (devToolsType != null)
                    {
                        _devToolsInstanceField = devToolsType.GetField("Instance",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                        _devToolsGlobalProperty = devToolsType.GetProperty("Global",
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    }
                }

                if (_devToolsInstanceField == null || _devToolsGlobalProperty == null)
                    return false;

                object instance = _devToolsInstanceField.GetValue(null);
                if (instance == null)
                    return false;

                if (_devToolsGlobalInstance == null)
                {
                    _devToolsGlobalInstance = _devToolsGlobalProperty.GetValue(instance);
                    if (_devToolsGlobalInstance != null)
                    {
                        _freeCamActiveField = _devToolsGlobalInstance.GetType().GetField("FreeCamActive",
                            BindingFlags.Public | BindingFlags.Instance);
                    }
                }

                if (_freeCamActiveField == null || _devToolsGlobalInstance == null)
                    return false;

                return (bool)_freeCamActiveField.GetValue(_devToolsGlobalInstance);
            }
            catch
            {
                return false;
            }
        }

        [HarmonyPatch(typeof(GameDraw), "Draw")]
        [HarmonyPostfix]
        private static void GameDraw_Draw_Postfix()
        {
            try
            {
                if (GameStateManager.gameState != 1)
                    return;

                int now = Environment.TickCount;
                if (!(_messageEndTime > now) || string.IsNullOrEmpty(_statusMessage))
                    return;

                float hd = ScrollManager.GetHdFactor();
                SpriteTools.BeginAlpha();
                try
                {
                    Text.DrawText(new StringBuilder(_statusMessage),
                        new Vector2(100f * hd, 260f * hd), Color.Yellow, 0.45f * hd, 0);
                }
                finally
                {
                    SpriteTools.End();
                }
            }
            catch
            {
                // Feedback must never break the game draw.
            }
        }

        private static void Announce(string message)
        {
            SaS1Tweaks.Instance?.Log.LogInfo("[Tweaks] " + message);
            _statusMessage = message;
            _messageEndTime = Environment.TickCount + 1500;
        }
    }
}
