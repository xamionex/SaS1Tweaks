using System;
using System.Threading;
using HarmonyLib;
using ProjectTower;
using ProjectTower.character;
using ProjectTower.gamestate;
using ProjectTower.player;

namespace SaS1Tweaks
{
    /// <summary>
    /// The game saves when you quit through its menus, but closing the window during gameplay saves nothing.
    /// Player 2 leaving split screen is handled by SaS1SplitScreen, which reads the same setting.
    /// </summary>
    [HarmonyPatch]
    internal static class LeaveSavePatch
    {
        private const int SaveJob = 0;
        private const int WaitStepMs = 50;
        private const int WaitSteps = 100;

        [HarmonyPatch(typeof(Game1), "OnExiting")]
        [HarmonyPrefix]
        private static void OnExiting_Prefix()
        {
            string mode = GlobalSettings.SaveOnLeave != null ? GlobalSettings.SaveOnLeave.Value : null;
            if (mode == null || mode == GlobalSettings.LeaveOff)
                return;

            // The quit menus have already written both characters by the time they close the game.
            if (GameStateManager.gameState != 1 || GameStateManager.quitFrame > 0f ||
                GameStateManager.quitGameFrame > 0f || (bool)AccessTools.Field(typeof(Game1), "needsQuit").GetValue(null))
                return;

            try
            {
                WaitForRunningJob();
                if (mode != GlobalSettings.LeavePlayer2)
                    Save(PlayerById(GameStateManager.mainPlayerIdx));
                if (mode != GlobalSettings.LeavePlayer1 && GameStateManager.coopPlayerIdx > -1 &&
                    GameStateManager.coopPlayerIdx != GameStateManager.mainPlayerIdx)
                    Save(PlayerById(GameStateManager.coopPlayerIdx));
            }
            catch (Exception ex)
            {
                SaS1Tweaks.Instance?.Log.LogError("[Tweaks] Could not save while closing the game: " + ex);
            }
        }

        private static Player PlayerById(int id)
        {
            return PlayerMgr.player != null && id > -1 && id < PlayerMgr.player.Length ? PlayerMgr.player[id] : null;
        }

        private static void WaitForRunningJob()
        {
            Type manager = AccessTools.TypeByName("ProjectTower.storage.StorageJobMgr");
            var working = AccessTools.Field(manager, "jobWorking");
            for (int i = 0; i < WaitSteps && (bool)working.GetValue(null); i++)
                Thread.Sleep(WaitStepMs);
        }

        // The game queues saves for a worker thread that would not be started again, so the job is run right here.
        private static void Save(Player player)
        {
            Character character = player == null ? null :
                (Character)AccessTools.Method(typeof(CharMgr), "GetPlayerCharacter").Invoke(null, new object[] { player });
            if (character == null || player.dataIdx < 0)
                return;

            Type type = AccessTools.TypeByName("ProjectTower.storage.StorageJob");
            var constructor = AccessTools.Constructor(type,
                new[] { typeof(int), typeof(int), typeof(int), typeof(Player), character.equipment.GetType() });
            object job = constructor.Invoke(new object[] { SaveJob, player.ID, player.dataIdx, player, character.equipment });
            AccessTools.Method(type, "Process").Invoke(job, null);
            SaS1Tweaks.Instance?.Log.LogInfo("[Tweaks] Saved player " + (player.ID + 1) + " while closing the game.");
        }
    }
}
