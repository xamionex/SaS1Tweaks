using System;
using System.Collections.Generic;
using HarmonyLib;
using LootEdit;
using LootEdit.loot;
using ProjectTower.player;

namespace SaS1Tweaks
{
    /// <summary>
    /// A corrupt inventory entry can make InvPicker.CreateList index past LootCatalog and crash the
    /// game when a loadout picker opens. Hide invalid entries for the duration of the call and
    /// restore them afterwards. The save is not modified.
    /// </summary>
    [HarmonyPatch]
    internal static class InventoryGuard
    {
        private static readonly AccessTools.FieldRef<InvPicker, Player> PickerPlayer =
            AccessTools.FieldRefAccess<InvPicker, Player>("p");

        private static readonly List<KeyValuePair<int, InvLoot>> Hidden =
            new List<KeyValuePair<int, InvLoot>>();

        private static PlayerInv _inventory;

        private static readonly HashSet<int> ReportedSlots = new HashSet<int>();

        [HarmonyPatch(typeof(InvPicker), "CreateList")]
        [HarmonyPrefix]
        private static void CreateList_Prefix(InvPicker __instance)
        {
            Hidden.Clear();
            _inventory = null;

            if (SaS1Tweaks.SkipInvalidInventoryItems == null ||
                !SaS1Tweaks.SkipInvalidInventoryItems.Value)
                return;

            Player p = PickerPlayer(__instance);
            if (p == null || p.playerInv == null || p.playerInv.inventory == null)
                return;

            if (LootCatalog.category == null)
                return;

            _inventory = p.playerInv;
            InvLoot[] items = _inventory.inventory;
            for (int i = 0; i < items.Length; i++)
            {
                InvLoot loot = items[i];
                if (loot == null || IsValid(loot))
                    continue;

                Hidden.Add(new KeyValuePair<int, InvLoot>(i, loot));
                items[i] = null;

                if (SaS1Tweaks.Instance != null)
                {
                    SaS1Tweaks.Instance.Log.LogWarning("Skipping invalid inventory item in slot " + i +
                        " (category " + loot.category + ", catalogIdx " + loot.catalogIdx + ").");
                }
            }
        }

        [HarmonyPatch(typeof(InvPicker), "CreateList")]
        [HarmonyPostfix]
        private static void CreateList_Postfix()
        {
            Restore();
        }

        [HarmonyPatch(typeof(InvPicker), "CreateList")]
        [HarmonyFinalizer]
        private static Exception CreateList_Finalizer(Exception __exception)
        {
            Restore();
            return __exception;
        }

        [HarmonyPatch(typeof(PlayerInv), "GetLootFromIdx")]
        [HarmonyPrefix]
        private static bool GetLootFromIdx_Prefix(PlayerInv __instance, int idx, ref LootDef __result)
        {
            if (SaS1Tweaks.SkipInvalidInventoryItems == null ||
                !SaS1Tweaks.SkipInvalidInventoryItems.Value)
                return true;

            if (__instance?.inventory == null || idx < 0 || idx >= __instance.inventory.Length)
            {
                __result = null;
                return false;
            }

            InvLoot loot = __instance.inventory[idx];
            if (loot == null || IsValid(loot))
                return true;

            __result = null;
            if (ReportedSlots.Add(idx) && SaS1Tweaks.Instance != null)
            {
                SaS1Tweaks.Instance.Log.LogWarning("Skipping invalid main inventory item in slot " + idx +
                    " (category " + loot.category + ", catalogIdx " + loot.catalogIdx + ").");
            }

            return false;
        }

        /// <summary>The game calls this while loading a save and indexes the catalog with every entry.</summary>
        [HarmonyPatch(typeof(PlayerInv), "HasInvItem")]
        [HarmonyPrefix]
        private static bool HasInvItem_Prefix(PlayerInv __instance, string p, ref bool __result)
        {
            if (SaS1Tweaks.SkipInvalidInventoryItems == null ||
                !SaS1Tweaks.SkipInvalidInventoryItems.Value ||
                __instance?.inventory == null || LootCatalog.category == null)
                return true;

            __result = false;
            foreach (InvLoot loot in __instance.inventory)
            {
                if (loot != null && IsValid(loot) &&
                    LootCatalog.category[loot.category].loot[loot.catalogIdx].name == p)
                {
                    __result = true;
                    break;
                }
            }

            return false;
        }

        private static bool IsValid(InvLoot loot)
        {
            if (loot.category < 0 || loot.category >= LootCatalog.category.Length)
                return false;

            LootCategory category = LootCatalog.category[loot.category];
            if (category == null || category.loot == null)
                return false;

            return loot.catalogIdx >= 0 && loot.catalogIdx < category.loot.Length;
        }

        private static void Restore()
        {
            if (_inventory == null || _inventory.inventory == null || Hidden.Count == 0)
            {
                Hidden.Clear();
                _inventory = null;
                return;
            }

            for (int i = 0; i < Hidden.Count; i++)
            {
                KeyValuePair<int, InvLoot> entry = Hidden[i];
                if (entry.Key >= 0 && entry.Key < _inventory.inventory.Length)
                    _inventory.inventory[entry.Key] = entry.Value;
            }

            Hidden.Clear();
            _inventory = null;
        }
    }
}
