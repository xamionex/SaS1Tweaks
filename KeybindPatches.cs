using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectTower.config;
using ProjectTower.gamestate;
using ProjectTower.player;

namespace SaS1Tweaks
{
    [HarmonyPatch]
    internal static class KeybindPatches
    {
        private static readonly bool[,] Held = new bool[3, 5];

        [HarmonyPatch(typeof(PlayerMgr), "Update")]
        [HarmonyPostfix]
        private static void PlayerMgr_Update_Postfix()
        {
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

        private static Player PlayerForPad(int pad)
        {
            if (PlayerMgr.player == null)
                return null;

            foreach (Player player in PlayerMgr.player)
            {
                if (player != null && player.active && player.gamepadIdx == pad)
                    return player;
            }

            return null;
        }

        private static void ToggleAim(int playerId)
        {
            if (playerId != 0 && playerId != 1)
                return;

            var entry = playerId == 0 ? GlobalSettings.Player1AimsCamera : GlobalSettings.Player2AimsCamera;
            if (entry == null)
                return;

            entry.Value = !entry.Value;
            Info("Player " + (playerId + 1) + " aims camera -> " + (entry.Value ? "ON" : "OFF"));
        }

        private static void TogglePriority(int playerId)
        {
            if (GlobalSettings.CameraPriority == null)
                return;

            string current = GlobalSettings.Priority;
            string next;
            if (playerId == 0)
                next = current == GlobalSettings.PriorityPlayer1
                    ? GlobalSettings.PriorityMidpoint
                    : GlobalSettings.PriorityPlayer1;
            else if (playerId == 1)
                next = current == GlobalSettings.PriorityPlayer2
                    ? GlobalSettings.PriorityMidpoint
                    : GlobalSettings.PriorityPlayer2;
            else
                return;

            GlobalSettings.CameraPriority.Value = next;
            Info("Camera priority -> " + next);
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
            Info("Camera priority -> " + next);
        }

        private static void Info(string message)
        {
            SaS1Tweaks.Instance?.Log.LogInfo("[Tweaks] " + message);
        }
    }
}
