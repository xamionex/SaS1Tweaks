using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using ProjectTower.character;
using ProjectTower.director;
using ProjectTower.gamestate;
using ProjectTower.player;

namespace SaS1Tweaks
{
    [HarmonyPatch]
    internal static class CameraPatches
    {
        private static readonly AccessTools.FieldRef<CamMgr, Player> CamPlayer =
            AccessTools.FieldRefAccess<CamMgr, Player>("player");

        [HarmonyPatch(typeof(CamMgr), "Update")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Update_Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var original = new List<CodeInstruction>(instructions);
            try
            {
                var codes = new List<CodeInstruction>(original);
                MethodInfo scaleHelper = AccessTools.Method(typeof(CameraPatches), nameof(ScaleLookVec));
                MethodInfo priorityHelper = AccessTools.Method(typeof(CameraPatches), nameof(AdjustCoopCameraBase));

                bool lookDone = false;
                bool priorityDone = false;

                for (int i = 0; i < codes.Count; i++)
                {
                    if (!lookDone && codes[i].opcode == OpCodes.Ldc_R4 &&
                        codes[i].operand is float lookScale && Math.Abs(lookScale - 150f) < 0.01f &&
                        i + 1 < codes.Count && IsVectorMultiply(codes[i + 1]))
                    {
                        if (scaleHelper == null)
                            break;

                        codes[i] = new CodeInstruction(OpCodes.Ldarg_0) { labels = codes[i].labels };
                        codes[i + 1] = new CodeInstruction(OpCodes.Call, scaleHelper)
                        {
                            labels = codes[i + 1].labels
                        };
                        lookDone = true;
                        continue;
                    }

                    if (!priorityDone && codes[i].opcode == OpCodes.Ldc_R4 &&
                        codes[i].operand is float divisor && Math.Abs(divisor - 2f) < 0.001f &&
                        i + 1 < codes.Count && IsVectorDivision(codes[i + 1]) &&
                        HasTwoGScrollLoadsBefore(codes, i, 14))
                    {
                        if (priorityHelper == null)
                            break;

                        codes[i + 1] = new CodeInstruction(OpCodes.Call, priorityHelper)
                        {
                            labels = codes[i + 1].labels
                        };
                        priorityDone = true;
                    }
                }

                if (lookDone)
                    Info("Aim camera transpiler applied.");
                else
                    Warn("lookVec 150f anchor not found, aim camera toggles inactive.");

                if (priorityDone)
                    Info("Camera priority transpiler applied.");
                else
                    Warn("coop midpoint anchor not found, camera priority inactive.");

                return codes;
            }
            catch (Exception ex)
            {
                Warn("Camera transpiler failed: " + ex.Message);
                return original;
            }
        }

        internal static Vector2 ScaleLookVec(Vector2 look, CamMgr cam)
        {
            Player owner = cam != null ? CamPlayer(cam) : null;
            if (owner == null)
                return look * 150f;

            bool playerTwo = owner.ID == GameStateManager.coopPlayerIdx;
            bool aims = playerTwo
                ? GlobalSettings.Player2AimsCamera == null || GlobalSettings.Player2AimsCamera.Value
                : GlobalSettings.Player1AimsCamera == null || GlobalSettings.Player1AimsCamera.Value;
            if (!aims)
                return Vector2.Zero;

            bool movesWhenAiming = playerTwo
                ? GlobalSettings.Player2MovesCameraWhenAiming == null ||
                  GlobalSettings.Player2MovesCameraWhenAiming.Value
                : GlobalSettings.Player1MovesCameraWhenAiming == null ||
                  GlobalSettings.Player1MovesCameraWhenAiming.Value;

            Character c = GetCharacter(owner);
            if (c != null && c.aiming && !movesWhenAiming)
                return Vector2.Zero;

            return look * 150f;
        }

        internal static Vector2 AdjustCoopCameraBase(Vector2 value, float divisor)
        {
            Vector2 midpoint = Math.Abs(divisor) < 0.0001f ? value : value / divisor;
            if (GameStateManager.coopPlayerIdx < 0)
                return midpoint;

            string mode = GlobalSettings.Priority;
            if (mode == GlobalSettings.PriorityPlayer1)
            {
                Player p = PlayerById(GameStateManager.mainPlayerIdx);
                if (p?.camMgr != null)
                {
                    Character c = GetCharacter(p);
                    if (c != null)
                        return c.loc;
                    return p.camMgr.gScroll;
                }
            }
            else if (mode == GlobalSettings.PriorityPlayer2)
            {
                Player p = PlayerById(GameStateManager.coopPlayerIdx);
                if (p?.camMgr != null)
                {
                    Character c = GetCharacter(p);
                    if (c != null)
                        return c.loc;
                    return p.camMgr.gScroll;
                }
            }

            return midpoint;
        }

        private static Player PlayerById(int id)
        {
            if (PlayerMgr.player == null || id < 0 || id >= PlayerMgr.player.Length)
                return null;
            return PlayerMgr.player[id];
        }

        private static Character GetCharacter(Player player)
        {
            if (player == null || CharMgr.character == null ||
                player.charIdx < 0 || player.charIdx >= CharMgr.character.Length)
                return null;
            return CharMgr.character[player.charIdx];
        }

        private static bool HasTwoGScrollLoadsBefore(List<CodeInstruction> codes, int index, int lookback)
        {
            FieldInfo gScroll = AccessTools.Field(typeof(CamMgr), "gScroll");
            FieldInfo playerCamMgr = AccessTools.Field(typeof(Player), "camMgr");
            int scrollLoads = 0;
            int camLoads = 0;
            int lower = Math.Max(0, index - lookback);
            for (int i = index - 1; i >= lower; i--)
            {
                if (codes[i].opcode != OpCodes.Ldfld)
                    continue;
                if (Equals(codes[i].operand, gScroll))
                    scrollLoads++;
                else if (Equals(codes[i].operand, playerCamMgr))
                    camLoads++;
            }

            return scrollLoads >= 2 && camLoads >= 1;
        }

        private static bool IsVectorMultiply(CodeInstruction instruction)
        {
            return instruction.opcode == OpCodes.Call &&
                   instruction.operand is MethodInfo method &&
                   method.DeclaringType == typeof(Vector2) &&
                   method.Name.Contains("Multiply") &&
                   method.GetParameters().Length == 2 &&
                   method.GetParameters()[1].ParameterType == typeof(float);
        }

        private static bool IsVectorDivision(CodeInstruction instruction)
        {
            return instruction.opcode == OpCodes.Call &&
                   instruction.operand is MethodInfo method &&
                   method.DeclaringType == typeof(Vector2) &&
                   method.Name.Contains("Division") &&
                   method.GetParameters().Length == 2 &&
                   method.GetParameters()[1].ParameterType == typeof(float);
        }

        private static void Info(string message)
        {
            SaS1Tweaks.Instance?.Log.LogInfo("[Tweaks] " + message);
        }

        private static void Warn(string message)
        {
            SaS1Tweaks.Instance?.Log.LogWarning("[Tweaks] " + message);
        }
    }
}
