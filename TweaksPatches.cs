using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using ProjectTower.character;
using ProjectTower.character.update;
using ProjectTower.hit;
using ProjectTower.particles;
using ProjectTower.player;

namespace SaS1Tweaks
{
    [HarmonyPatch]
    internal static class TweaksPatches
    {
        private static readonly AccessTools.FieldRef<CharUpdate, Character> UpdateChar =
            AccessTools.FieldRefAccess<CharUpdate, Character>("c");

        private static readonly AccessTools.FieldRef<CharStats, Character> StatsChar =
            AccessTools.FieldRefAccess<CharStats, Character>("c");

        private static readonly AccessTools.FieldRef<PlayerStats, Player> StatsPlayer =
            AccessTools.FieldRefAccess<PlayerStats, Player>("p");

        private static float[] _hValBackup = new float[0];
        private static bool _hValScaled;
        private static Character _blockTarget;

        private static PlayerTweaks GetTweaks(Character c)
        {
            if (c == null || c.playerIdx < 0 || SaS1Tweaks.Instance == null)
                return null;

            Player player = c.GetPlayer();
            if (player == null)
                return null;

            return SaS1Tweaks.Instance.GetTweaks(player.ID);
        }

        private static PlayerTweaks GetTweaks(Player player)
        {
            if (player == null || SaS1Tweaks.Instance == null)
                return null;

            return SaS1Tweaks.Instance.GetTweaks(player.ID);
        }

        [HarmonyPatch(typeof(CharUpdate), "Update", typeof(float))]
        [HarmonyPostfix]
        private static void CharUpdate_Update_Postfix(CharUpdate __instance, float frameTime)
        {
            try
            {
                Character c = UpdateChar(__instance);
                PlayerTweaks tweaks = GetTweaks(c);
                if (tweaks == null || c.hp <= 0f || c.dyingFrame > 0f)
                    return;

                Player player = c.GetPlayer();
                if (player != null && player.CheckingInv())
                    return;

                if (tweaks.HealthRegen.Value > 0f)
                    c.hp = Math.Min(c.stats.GetMaxHP(), c.hp + tweaks.HealthRegen.Value * frameTime);

                if (tweaks.StaminaRegen.Value > 0f)
                {
                    float max = c.stats.GetMaxSP();
                    if (c.stamina < max)
                    {
                        c.stamina = Math.Min(max, c.stamina + tweaks.StaminaRegen.Value * frameTime);
                    }
                }

                if (tweaks.ManaRegen.Value > 0f)
                {
                    float max = c.stats.GetMaxMP();
                    if (c.mp < max)
                    {
                        c.mp = Math.Min(max, c.mp + tweaks.ManaRegen.Value * frameTime);
                    }
                }
            }
            catch
            {
                // Tweaks must never break the character update.
            }
        }

        private static bool KeepSalt(Player p)
        {
            PlayerTweaks tweaks = GetTweaks(p);
            return tweaks != null && tweaks.NoSaltDrop.Value;
        }

        [HarmonyPatch(typeof(CharUpdateDeath), "SetSaltTaker", typeof(Player), typeof(int))]
        [HarmonyPrefix]
        private static bool SetSaltTaker_Int_Prefix(Player p)
        {
            return !KeepSalt(p);
        }

        [HarmonyPatch(typeof(CharUpdateDeath), "SetSaltTaker", typeof(Player), typeof(Vector2))]
        [HarmonyPrefix]
        private static bool SetSaltTaker_Vector_Prefix(Player p)
        {
            return !KeepSalt(p);
        }

        [HarmonyPatch(typeof(HitDamage), "Damage")]
        [HarmonyPrefix]
        private static void HitDamage_Damage_Prefix(Character c, Particle p, bool block)
        {
            _hValScaled = false;

            if (p == null || p.owner < 0 || p.owner >= CharMgr.character.Length)
                return;

            Character owner = CharMgr.character[p.owner];
            if (owner == null || !owner.exists || owner.playerIdx < 0)
                return;

            PlayerTweaks tweaks = GetTweaks(owner);
            if (tweaks == null)
                return;

            float multiplier = tweaks.DamageMultiplier.Value;
            if (Math.Abs(multiplier - 1f) < 0.001f)
                return;

            if (_hValBackup.Length != HitManager.hVal.Length)
                _hValBackup = new float[HitManager.hVal.Length];

            Array.Copy(HitManager.hVal, _hValBackup, HitManager.hVal.Length);
            for (int i = 0; i < HitManager.hVal.Length; i++)
            {
                if (HitManager.hVal[i] > 0f)
                    HitManager.hVal[i] *= multiplier;
            }

            _hValScaled = true;
        }

        [HarmonyPatch(typeof(HitDamage), "Damage")]
        [HarmonyPostfix]
        private static void HitDamage_Damage_Postfix()
        {
            if (_hValScaled)
            {
                Array.Copy(_hValBackup, HitManager.hVal, HitManager.hVal.Length);
                _hValScaled = false;
            }
        }

        [HarmonyPatch(typeof(HitBlock), "AdjustBlockedPoiseVal")]
        [HarmonyPostfix]
        private static void HitBlock_AdjustBlockedPoiseVal_Postfix(Character c)
        {
            _blockTarget = c;
        }

        [HarmonyPatch(typeof(CharStats), "GetAdjustedDamage")]
        [HarmonyPostfix]
        private static void CharStats_GetAdjustedDamage_Postfix(CharStats __instance, ref float __result)
        {
            PlayerTweaks tweaks = GetTweaks(StatsChar(__instance));
            if (tweaks == null)
                return;

            float multiplier = tweaks.DefenseMultiplier.Value;
            if (multiplier > 0f && Math.Abs(multiplier - 1f) > 0.001f)
                __result /= multiplier;
        }

        [HarmonyPatch(typeof(Character), "Parry")]
        [HarmonyPostfix]
        private static void Character_Parry_Postfix(Character __instance)
        {
            PlayerTweaks tweaks = GetTweaks(__instance);
            if (tweaks == null || __instance.parryFrame <= 0f)
                return;

            __instance.parryFrame = tweaks.ParryWindowFrames.Value / 60f;
        }

        [HarmonyPatch(typeof(CharUpdate), "BurnStamina")]
        [HarmonyPrefix]
        private static void CharUpdate_BurnStamina_Prefix(CharUpdate __instance, ref float staminaBurn)
        {
            if (_blockTarget == null)
                return;

            Character c = UpdateChar(__instance);
            if (c != _blockTarget)
                return;

            PlayerTweaks tweaks = GetTweaks(c);
            if (tweaks != null)
                staminaBurn *= tweaks.BlockStaminaMultiplier.Value;
        }

        [HarmonyPatch(typeof(CharUpdate), "BurnStamina")]
        [HarmonyFinalizer]
        private static void CharUpdate_BurnStamina_Finalizer()
        {
            _blockTarget = null;
        }

        [HarmonyPatch(typeof(PlayerStats), "GetDropRate", new Type[0])]
        [HarmonyPostfix]
        private static void PlayerStats_GetDropRate_Postfix(PlayerStats __instance, ref float __result)
        {
            PlayerTweaks tweaks = GetTweaks(StatsPlayer(__instance));
            if (tweaks != null)
                __result *= tweaks.DropRateMultiplier.Value;
        }
    }
}
