using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using ProjectTower.character;
using ProjectTower.character.update;
using ProjectTower.gamestate;
using ProjectTower.map;
using ProjectTower.player;

namespace SaS1Tweaks
{
    /// <summary>
    ///     Player 2 leading through layer-change doors in shared-screen co-op.
    ///
    ///     P2 can already fire the door trigger and open the passage. The movement step is
    ///     the blocker: CharMovement.Move snaps P2 back to the pre-move location when the
    ///     destination layer's indoor state differs from Player 1's current layer. That keeps
    ///     the party tethered but stops P2 from leading through a door.
    ///
    ///     The P2 branch is the last of three CharCols.GetLayer calls in Move. Its revert
    ///     assignment is replaced with HandleP2LayerChange, which either restores the vanilla
    ///     snap or moves Player 1 to P2's destination. A postfix covers the other vanilla path,
    ///     where P2 is allowed to move but Player 1 is not moved.
    /// </summary>
    [HarmonyPatch]
    internal static class CoopDoorPatches
    {
        private static readonly AccessTools.FieldRef<CharMovement, Character> MoveChar =
            AccessTools.FieldRefAccess<CharMovement, Character>("c");

        private static readonly MethodInfo MoveCoopCharToMainCharMethod =
            AccessTools.Method(typeof(PlayerMgr), "MoveCoopCharToMainChar",
                new[] { typeof(Character), typeof(Character) });

        [HarmonyPatch(typeof(CharMovement), "Move", typeof(Vector2), typeof(Vector2))]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Move_Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo getLayer = AccessTools.Method(typeof(CharCols), "GetLayer", new[] { typeof(Vector2) });
            FieldInfo locField = AccessTools.Field(typeof(Character), "loc");
            MethodInfo handler = AccessTools.Method(typeof(CoopDoorPatches), nameof(HandleP2LayerChange));

            int getLayerCalls = 0;
            bool waiting = false;
            bool patched = false;

            foreach (CodeInstruction instruction in instructions)
            {
                if (!patched && instruction.opcode == OpCodes.Call &&
                    instruction.operand is MethodInfo method && method == getLayer)
                {
                    getLayerCalls++;
                    if (getLayerCalls == 3)
                        waiting = true;
                }

                if (waiting && !patched && instruction.opcode == OpCodes.Stfld &&
                    instruction.operand is FieldInfo field && field == locField)
                {
                    // Stack: [Character, Vector2], matching HandleP2LayerChange.
                    yield return new CodeInstruction(OpCodes.Call, handler) { labels = instruction.labels };
                    patched = true;
                    waiting = false;
                    continue;
                }

                yield return instruction;
            }

            if (!patched)
                Warn("P2 door stfld not found, P2 door transition inactive.");
            else
                Info("P2 door transpiler applied.");
        }

        [HarmonyPatch(typeof(CharMovement), "Move", typeof(Vector2), typeof(Vector2))]
        [HarmonyPostfix]
        private static void Move_Postfix(CharMovement __instance, Vector2 pLoc)
        {
            try
            {
                Character moved = MoveChar(__instance);
                if (moved == null || moved.playerIdx < 0 ||
                    moved.playerIdx != GameStateManager.coopPlayerIdx)
                    return;

                if (!FeatureEnabled())
                    return;

                int fromLayer = CharCols.GetLayer(pLoc + new Vector2(0f, -10f));
                int toLayer = CharCols.GetLayer(moved.loc + new Vector2(0f, -10f));
                if (!CrossedLayer(fromLayer, toLayer))
                    return;

                MoveMainPlayerTo(moved);
            }
            catch
            {
                // A failed door follow must not break character movement.
            }
        }

        /// <summary>
        ///     Replaces the vanilla P2 snap-back at the end of CharMovement.Move.
        /// </summary>
        public static void HandleP2LayerChange(Character coopChar, Vector2 revertLoc)
        {
            try
            {
                if (!FeatureEnabled())
                {
                    coopChar.loc = revertLoc;
                    return;
                }

                MoveMainPlayerTo(coopChar);
            }
            catch
            {
                coopChar.loc = revertLoc;
            }
        }

        private static bool FeatureEnabled()
        {
            return GlobalSettings.P2CanTriggerDoors != null &&
                   GlobalSettings.P2CanTriggerDoors.Value &&
                   GameStateManager.coopPlayerIdx > -1 &&
                   !GameStateManager.splitScreenCoopMode &&
                   !GameStateManager.pvpMode;
        }

        private static bool CrossedLayer(int fromLayer, int toLayer)
        {
            return LayerTintCatalog.layerTintData[fromLayer].indoors !=
                   LayerTintCatalog.layerTintData[toLayer].indoors;
        }

        /// <summary>
        ///     Moves Player 1 to the coop character. MoveCoopCharToMainChar copies the second
        ///     character's location, platform, state and animation to the first character, so
        ///     the argument names are intentionally reversed here.
        /// </summary>
        private static void MoveMainPlayerTo(Character coopChar)
        {
            if (MoveCoopCharToMainCharMethod == null || coopChar == null)
                return;

            Player mainPlayer = GameStateManager.GetMainPlayer();
            if (mainPlayer == null || IsDarkMenuActive(mainPlayer))
                return;

            if (GameStateManager.coopPlayerIdx < 0 ||
                GameStateManager.coopPlayerIdx >= PlayerMgr.player.Length)
                return;

            Player coopPlayer = PlayerMgr.player[GameStateManager.coopPlayerIdx];
            if (coopPlayer == null || IsDarkMenuActive(coopPlayer))
                return;

            if (mainPlayer.charIdx < 0 || mainPlayer.charIdx >= CharMgr.character.Length)
                return;

            Character mainChar = CharMgr.character[mainPlayer.charIdx];
            if (mainChar == null || mainChar.hp <= 0f || mainChar.dyingFrame > 0f)
                return;

            if ((mainChar.loc - coopChar.loc).LengthSquared() < 1f)
                return;

            MoveCoopCharToMainCharMethod.Invoke(null, new object[] { mainChar, coopChar });
        }

        private static bool IsDarkMenuActive(Player player)
        {
            return (player.dialog.active && (!player.dialog.menuMgr.active || player.dialog.menuMgr.curLev != 12)) ||
                   player.playerInv.active;
        }

        private static void Warn(string message)
        {
            SaS1Tweaks.Instance?.Log.LogWarning("[Tweaks] " + message);
        }

        private static void Info(string message)
        {
            SaS1Tweaks.Instance?.Log.LogInfo("[Tweaks] " + message);
        }
    }
}
