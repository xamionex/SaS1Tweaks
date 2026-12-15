using System;
using System.IO;
using System.Threading;
using HarmonyLib;
using ProjectTower;
using ProjectTower.gamestate;
using ProjectTower.menu;
using ProjectTower.player;
using ProjectTower.player.dialog.levels;
using ProjectTower.storage;

namespace SaS1Tweaks
{
    /// Expands the Salt and Sanctuary save list beyond the vanilla 10 slots.
    [HarmonyPatch]
    internal static class MoreSaveSlots
    {
        private static readonly AccessTools.FieldRef<HireMenu, float[]> HireMenuCharAlpha =
            AccessTools.FieldRefAccess<HireMenu, float[]>("charAlpha");

        [HarmonyPatch(typeof(CharSaveList), nameof(CharSaveList.InitFields))]
        [HarmonyPrefix]
        private static bool InitFields_Prefix(CharSaveList __instance)
        {
            var count = GlobalSettings.GetSaveSlotCount();
            if (Monitor.TryEnter(__instance.charSaveSemaphore, 1000))
            {
                try
                {
                    __instance.charSaveChar = new CharSaveChar[count];
                    for (var i = 0; i < __instance.charSaveChar.Length; i++)
                        __instance.charSaveChar[i] = new CharSaveChar(i);
                }
                finally
                {
                    Monitor.Exit(__instance.charSaveSemaphore);
                }
            }

            CharSaveList.saveName = new string[count];
            CharSaveList.randName = new string[count];
            for (var j = 0; j < count; j++)
            {
                CharSaveList.saveName[j] = "dat" + j + ".slv";
                CharSaveList.randName[j] = "dat" + j + ".rand";
            }

            return false;
        }

        [HarmonyPatch(typeof(StorageJob), nameof(StorageJob.Process))]
        [HarmonyPrefix]
        private static bool Process_Prefix(StorageJob __instance)
        {
            if (__instance.job != StorageJob.JOB_READ_CHAR_SAVE &&
                __instance.job != StorageJob.JOB_READ_HIRE_MENU) return true;

            ReadSaves(__instance);
            return false;
        }

        /// Reimplements the vanilla read branch with a dynamic slot count. Replacing the branch
        /// avoids transpiling StorageJob.Process, which lets the vanilla loop and state flow stay untouched.
        private static void ReadSaves(StorageJob job)
        {
            var saveDir = StorageJob.OSSaveDir;
            if (!Directory.Exists(saveDir))
                Directory.CreateDirectory(saveDir);

            var files = new DirectoryInfo(saveDir).GetFiles("*.slv");
            var count = CharSaveList.saveName?.Length ?? 10;
            for (var i = 0; i < count; i++)
            {
                var saveName = CharSaveList.saveName[i];
                for (var j = 0; j < files.Length; j++)
                {
                    if (Path.GetFileName(files[j].FullName) != saveName) continue;

                    var reader = new BinaryReader(File.OpenRead(Path.Combine(saveDir, saveName)));
                    BinaryReader randReader = null;
                    var randName = CharSaveList.randName[i];
                    if (File.Exists(Path.Combine(saveDir, randName)))
                        randReader = new BinaryReader(File.OpenRead(Path.Combine(saveDir, randName)));

                    if (Monitor.TryEnter(Game1.charSaveList.charSaveSemaphore, 1000))
                    {
                        try
                        {
                            if (job.job == StorageJob.JOB_READ_CHAR_SAVE)
                            {
                                if (reader.ReadInt32() != 29)
                                {
                                    Game1.charSaveList.charSaveChar[i] = new CharSaveChar(i);
                                }
                                else
                                {
                                    Game1.charSaveList.charSaveChar[i].Read(reader);
                                    if (randReader != null)
                                        Game1.charSaveList.charSaveChar[i].ReadRandomizerExtension(randReader);
                                }
                            }
                            else
                            {
                                var mainPlayer = PlayerMgr.player[GameStateManager.mainPlayerIdx];
                                var saveList = ((HireMenu)mainPlayer.dialog.menuMgr.menuLevel[19]).charSaveList;
                                if (reader.ReadInt32() != 29)
                                {
                                    saveList.charSaveChar[i] = new CharSaveChar(i);
                                }
                                else
                                {
                                    saveList.charSaveChar[i].Read(reader);
                                    if (randReader != null)
                                        saveList.charSaveChar[i].ReadRandomizerExtension(randReader);
                                }
                            }
                        }
                        finally
                        {
                            Monitor.Exit(Game1.charSaveList.charSaveSemaphore);
                        }
                    }

                    reader.Close();
                    randReader?.Close();
                }
            }

            if (job.job == StorageJob.JOB_READ_CHAR_SAVE)
            {
                var state = GameStateManager.gameState;
                if (state == 0 || state == 2)
                {
                    var mainPlayer = PlayerMgr.player[GameStateManager.mainPlayerIdx];
                    var curLev = mainPlayer.menuMgr.curLev;
                    if (curLev <= 1)
                    {
                        mainPlayer.menuMgr.menuLevel[1].selected = HasSaves(Game1.charSaveList) ? 1 : 0;
                    }
                }
            }
        }

        private static bool HasSaves(CharSaveList list)
        {
            if (!Monitor.TryEnter(list.charSaveSemaphore, 1000)) return false;
            try
            {
                var saves = list.charSaveChar;
                if (saves == null) return false;
                for (var i = 0; i < saves.Length; i++)
                    if (saves[i] != null && saves[i].exists) return true;
                return false;
            }
            finally
            {
                Monitor.Exit(list.charSaveSemaphore);
            }
        }

        [HarmonyPatch(typeof(HireMenu), MethodType.Constructor)]
        [HarmonyPostfix]
        private static void HireMenuCtor_Postfix(HireMenu __instance)
        {
            HireMenuCharAlpha(__instance) = new float[GlobalSettings.GetSaveSlotCount()];
        }
    }
}
