using System;
using HarmonyLib;
using MapEdit;
using Microsoft.Xna.Framework;
using ProjectTower.character;
using ProjectTower.director;
using ProjectTower.gamestate;
using ProjectTower.player;

namespace SaS1Tweaks
{
    [HarmonyPatch]
    internal static class CoopPatches
    {
        private static readonly string[] FinisherAnims =
        {
            "takehead", "iexecute", "bexecute", "bgexecute", "shieldstomp"
        };

        [HarmonyPatch(typeof(PlayerMgr), "CloseCoopPlayers")]
        [HarmonyPrefix]
        private static bool CloseCoopPlayers_Prefix()
        {
            return GlobalSettings.SuppressMenuTeleport == null || !GlobalSettings.SuppressMenuTeleport.Value;
        }

        [HarmonyPatch(typeof(PlayerMgr), "Update")]
        [HarmonyPostfix]
        private static void PlayerMgr_Update_Postfix()
        {
            if (!SharedCoop() || !P2FinisherOn())
                return;
            if (BossToast.active || GameStateManager.uberDeadFrame > 0f)
                return;

            try
            {
                Player main = MainPlayer();
                Player coop = CoopPlayer();
                if (main?.camMgr == null || coop?.camMgr == null)
                    return;

                Character c1 = GetCharacter(main);
                Character c2 = GetCharacter(coop);
                if (c2 == null || !IsFinisher(c2))
                    return;
                if (c1 != null && IsFinisher(c1))
                    return;
                if (c1 == null || CharCols.GetLayer(c1.loc + new Vector2(0f, -10f)) !=
                    CharCols.GetLayer(c2.loc + new Vector2(0f, -10f)))
                    return;
                if (main.playerInv != null && main.playerInv.active)
                    return;
                if (main.dialog != null && main.dialog.active)
                    return;

                main.camMgr.scroll = coop.camMgr.scroll;
                main.camMgr.gScroll = coop.camMgr.gScroll;
                main.camMgr.zoom = coop.camMgr.zoom;

                ScrollManager.scroll = main.camMgr.scroll;
                ScrollManager.zoom = main.camMgr.zoom;
                ScrollManager.UpdateCannedValues();
            }
            catch (Exception ex)
            {
                Warn("P2 finisher mirror failed: " + ex.Message);
            }
        }

        [HarmonyPatch(typeof(CamMgr), "ZoomBump", new Type[] { typeof(float) })]
        [HarmonyPostfix]
        private static void ZoomBump1_Postfix(CamMgr __instance, float p)
        {
            if (!SharedCoop() || !P2FinisherOn())
                return;

            Player coop = CoopPlayer();
            Player main = MainPlayer();
            if (coop?.camMgr == null || main?.camMgr == null || __instance != coop.camMgr)
                return;

            main.camMgr.zoom += p * 0.01f;
        }

        [HarmonyPatch(typeof(CamMgr), "ZoomBump", new Type[] { typeof(float), typeof(int), typeof(int) })]
        [HarmonyPostfix]
        private static void ZoomBump2_Postfix(CamMgr __instance, float p, int meIdx, int otherIdx)
        {
            if (!SharedCoop() || !P2FinisherOn())
                return;

            Player coop = CoopPlayer();
            Player main = MainPlayer();
            if (coop?.camMgr == null || main?.camMgr == null || __instance != coop.camMgr)
                return;

            bool bothPlayers = meIdx > -1 && otherIdx > -1 &&
                               CharMgr.character != null &&
                               meIdx < CharMgr.character.Length && otherIdx < CharMgr.character.Length &&
                               CharMgr.character[meIdx] != null && CharMgr.character[otherIdx] != null &&
                               CharMgr.character[meIdx].playerIdx > -1 &&
                               CharMgr.character[otherIdx].playerIdx > -1;

            main.camMgr.zoom += bothPlayers ? p : p * 0.01f;
        }

        [HarmonyPatch(typeof(Player), "Update")]
        [HarmonyPostfix]
        private static void Player_Update_Postfix(Player __instance)
        {
            if (!SharedCoop() || !P2HitOn())
                return;
            if (__instance == null || __instance.ID != GameStateManager.coopPlayerIdx)
                return;

            Player main = MainPlayer();
            if (main?.camMgr == null || __instance.camMgr == null)
                return;

            float quake = __instance.camMgr.quake.quake;
            if (quake > main.camMgr.quake.quake)
                main.camMgr.quake.quake = quake;
        }

        private static bool SharedCoop()
        {
            return GameStateManager.gameState == 1 &&
                   GameStateManager.coopPlayerIdx > -1 &&
                   !GameStateManager.splitScreenCoopMode;
        }

        private static bool P2FinisherOn()
        {
            return GlobalSettings.P2FinisherEffects != null && GlobalSettings.P2FinisherEffects.Value;
        }

        private static bool P2HitOn()
        {
            return GlobalSettings.P2HitEffects != null && GlobalSettings.P2HitEffects.Value;
        }

        private static Player MainPlayer()
        {
            return GameStateManager.GetMainPlayer();
        }

        private static Player CoopPlayer()
        {
            int index = GameStateManager.coopPlayerIdx;
            if (PlayerMgr.player == null || index < 0 || index >= PlayerMgr.player.Length)
                return null;
            return PlayerMgr.player[index];
        }

        private static Character GetCharacter(Player player)
        {
            if (player == null || CharMgr.character == null ||
                player.charIdx < 0 || player.charIdx >= CharMgr.character.Length)
                return null;
            return CharMgr.character[player.charIdx];
        }

        private static bool IsFinisher(Character c)
        {
            if (c?.anim == null)
                return false;

            string anim = c.anim.animName;
            foreach (string name in FinisherAnims)
                if (anim == name)
                    return true;
            return false;
        }

        private static void Warn(string message)
        {
            SaS1Tweaks.Instance?.Log.LogWarning("[Tweaks] " + message);
        }
    }
}
