using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using DialogEdit;
using HarmonyLib;
using MapEdit;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectTower;
using ProjectTower.audio;
using ProjectTower.character.draw;
using ProjectTower.gamestate;
using ProjectTower.hud;
using ProjectTower.menu;
using ProjectTower.menu.levels;
using ProjectTower.menu.levels.createCharacter;
using ProjectTower.particles;
using ProjectTower.player;
using ProjectTower.storage;
using ProjectTower.texturesheet;

namespace SaS1Tweaks
{
    /// Adds scrolling and slot number labels to the Load Game character list when extra save slots are enabled.
    [HarmonyPatch]
    internal static class CharacterListScroll
    {
        private const int VisibleRows = 5;

        private sealed class ListState
        {
            public int ScrollIndex;
            public int VisibleRows = 5;
            public int LastSelectedSlot = -1;
        }

        private static readonly ConditionalWeakTable<CharListLevel, ListState> States =
            new ConditionalWeakTable<CharListLevel, ListState>();

        private static readonly AccessTools.FieldRef<CharListLevel, float> ScrollAdjustRef =
            AccessTools.FieldRefAccess<CharListLevel, float>("scrollAdjust");

        private static ListState GetState(CharListLevel level) =>
            States.GetValue(level, _ => new ListState());

        private static int Clamp(int value, int min, int max) =>
            value < min ? min : value > max ? max : value;

        private static bool ExtraSlotsEnabled => GlobalSettings.EnableExtraSaveSlots?.Value == true;

        private static int GetTotalSlots()
        {
            var list = Game1.charSaveList;
            if (list?.charSaveChar != null) return list.charSaveChar.Length;
            return GlobalSettings.GetSaveSlotCount();
        }

        private static int MaxTopRow(int total, ListState state)
        {
            if (!ExtraSlotsEnabled) return 0;
            var totalRows = (total + 1) / 2;
            return Math.Max(0, totalRows - state.VisibleRows);
        }

        private static void EnsureSelectedVisible(CharListLevel level, ListState state, int total)
        {
            var maxRow = MaxTopRow(total, state);
            state.ScrollIndex = Clamp(state.ScrollIndex, 0, maxRow);
            if (level.selected == state.LastSelectedSlot) return;

            state.LastSelectedSlot = level.selected;
            var row = level.selected / 2;
            if (row < state.ScrollIndex)
                state.ScrollIndex = row;
            else if (row >= state.ScrollIndex + state.VisibleRows)
                state.ScrollIndex = row - state.VisibleRows + 1;
            state.ScrollIndex = Clamp(state.ScrollIndex, 0, maxRow);
        }

        private static int ColumnSlots(int total, int col) =>
            col == 0 ? (total + 1) / 2 : total / 2;

        // Moves selection on the displayed row-major 2-column grid.
        // Consumes the directional keys so MenuLevel.Update's vanilla linear navigation cannot also run.
        private static void HandleGridNavigation(CharListLevel level, Player p, int total)
        {
            if (!ExtraSlotsEnabled || p == null || p.menuMgr == null || p.menuMgr.keys == null ||
                p.menuMgr.transMode != 0 || p.menuMgr.curLev != 15 || total <= 1) return;
            var owner = p.ID;
            if (owner < 0 || owner >= PlayerMgr.player.Length) return;
            var keyPlayer = PlayerMgr.player[owner];
            if (keyPlayer == null) return;
            var keys = p.menuMgr.keys;
            var up = keys.GetUp(owner) > -1;
            var down = keys.GetDown(owner) > -1;
            var left = keys.GetLeft(owner) > -1;
            var right = keys.GetRight(owner) > -1;
            if (!up && !down && !left && !right) return;

            keyPlayer.keyUp = false;
            keyPlayer.keyDown = false;
            keyPlayer.keyLeft = false;
            keyPlayer.keyRight = false;

            var old = Clamp(level.selected, 0, total - 1);
            var next = old;
            var row = old / 2;
            var col = old % 2;
            if (up)
            {
                if (row > 0)
                {
                    next = (row - 1) * 2 + col;
                }
                else
                {
                    var otherCol = 1 - col;
                    var otherCount = ColumnSlots(total, otherCol);
                    if (otherCount > 0)
                        next = (otherCount - 1) * 2 + otherCol;
                }
            }
            else if (down)
            {
                var colCount = ColumnSlots(total, col);
                if (row + 1 < colCount)
                {
                    next = (row + 1) * 2 + col;
                }
                else
                {
                    var otherCol = 1 - col;
                    if (ColumnSlots(total, otherCol) > 0)
                        next = otherCol;
                }
            }
            else if (left || right)
            {
                var otherCol = 1 - col;
                if (row < ColumnSlots(total, otherCol))
                    next = row * 2 + otherCol;
            }

            next = Clamp(next, 0, total - 1);
            if (next == old) return;
            level.selected = next;
            Sound.PlaySnd("select");
        }

        private static void EnsureItemArray(CharListLevel level, int count)
        {
            var current = level.item;
            if (current != null && current.Length == count) return;
            var items = new MenuItem[count];
            if (current != null)
                Array.Copy(current, items, Math.Min(current.Length, count));
            var start = current?.Length ?? 0;
            for (var i = start; i < count; i++)
                items[i] = new MenuItem(i, LocStrings.GetLocStr(206));
            level.item = items;
        }

        [HarmonyPatch(typeof(CharListLevel), nameof(CharListLevel.Init))]
        [HarmonyPrefix]
        private static bool Init_Prefix(CharListLevel __instance)
        {
            var total = GetTotalSlots();
            EnsureItemArray(__instance, total);
            __instance.buttonColumns = !ExtraSlotsEnabled;

            var saves = Game1.charSaveList?.charSaveChar;
            for (var i = 0; i < total; i++)
            {
                var item = __instance.item[i] ?? (__instance.item[i] = new MenuItem(i, LocStrings.GetLocStr(206)));
                if (saves != null && i < saves.Length && saves[i].exists)
                {
                    var save = saves[i];
                    item.str = new[]
                    {
                        new StringBuilder(save.p.name),
                        new StringBuilder(LocStrings.GetLocStr(247) + " " + save.p.stats.level),
                        save.p.elapsedTimeStr,
                        save.p.playthroughNumber > 0
                            ? (save.p.playthroughNumber == 1
                                ? new StringBuilder("NG+")
                                : new StringBuilder("NG+" + save.p.playthroughNumber))
                            : null,
                        new StringBuilder(save.p.isEnhanced ? "Enhanced" : "Classic")
                    };
                    if (item.str[0].Length > 10)
                        item.str[0] = new StringBuilder(item.str[0].ToString().Substring(0, 9) + "...");
                }
                else
                {
                    __instance.item[i] = new MenuItem(i, LocStrings.GetLocStr(206));
                }
            }

            if (__instance.selected < 0 || __instance.selected >= total) __instance.selected = 0;
            var state = GetState(__instance);
            state.VisibleRows = VisibleRows;
            state.LastSelectedSlot = -1;
            EnsureSelectedVisible(__instance, state, total);
            state.LastSelectedSlot = __instance.selected;
            return false;
        }

        [HarmonyPatch(typeof(CharListLevel), nameof(CharListLevel.SelectedUpdate))]
        [HarmonyPrefix]
        private static bool SelectedUpdate_Prefix(CharListLevel __instance, Player p)
        {
            var state = GetState(__instance);
            state.VisibleRows = VisibleRows;
            var saves = Game1.charSaveList.charSaveChar;
            var total = saves.Length;
            if (__instance.selected < 0 || __instance.selected >= total) __instance.selected = 0;
            HandleGridNavigation(__instance, p, total);
            EnsureSelectedVisible(__instance, state, total);

            if (StorageJobMgr.busy) return false;

            var maxRow = MaxTopRow(total, state);
            if (p != null && p.ID == GameStateManager.mainPlayerIdx &&
                (MouseMgr.isScrollUp > 0f || MouseMgr.isScrollDown > 0f))
            {
                var up = MouseMgr.isScrollUp > 0f;
                MouseMgr.isScrollUp = 0f;
                MouseMgr.isScrollDown = 0f;
                if (maxRow > 0)
                {
                    state.ScrollIndex = Clamp(state.ScrollIndex + (up ? 1 : -1), 0, maxRow);
                }
            }

            var firstSlot = state.ScrollIndex * 2;
            var lastSlot = Math.Min(total, firstSlot + state.VisibleRows * 2);
            for (var i = firstSlot; i < lastSlot; i++)
            {
                if (!Monitor.TryEnter(Game1.charSaveList.charSaveSemaphore, 1000)) continue;
                try
                {
                    if (!saves[i].exists) continue;
                    saves[i].c.anim.SetAnimation("idle");
                    saves[i].c.anim.Update(Game1.frameTime, false);
                    saves[i].c.draw.updateCape = true;
                    saves[i].c.draw.updateCharm = true;
                    if (saves[i].c.draw.charCloth == null) continue;
                    for (var j = 0; j < saves[i].c.draw.charCloth.Length; j++)
                        saves[i].c.draw.charCloth[j].Update();
                }
                finally
                {
                    Monitor.Exit(Game1.charSaveList.charSaveSemaphore);
                }
            }

            if (p != null && p.menuMgr.transMode == 0 && p.keyYToggle &&
                Monitor.TryEnter(Game1.charSaveList.charSaveSemaphore, 1000))
            {
                try
                {
                    if (__instance.selected >= 0 && __instance.selected < total &&
                        saves[__instance.selected].exists)
                        p.menuMgr.DoLevelTrans(26);
                }
                finally
                {
                    Monitor.Exit(Game1.charSaveList.charSaveSemaphore);
                }
            }

            return false;
        }

        [HarmonyPatch(typeof(CharListLevel), nameof(CharListLevel.SelectedDraw))]
        [HarmonyPrefix]
        private static bool SelectedDraw_Prefix(CharListLevel __instance, Player p, float alpha, float scale,
            Rectangle dRect)
        {
            var state = GetState(__instance);
            state.VisibleRows = VisibleRows;

            CharRobeVertexBufferDraw.SetProjection(ScrollManager.screenSize);
            CharCapeVertexBufferDraw.SetProjection(ScrollManager.screenSize);
            var hdFactor = ScrollManager.GetHdFactor();
            var width = (int)(640f * hdFactor);
            var height = (int)(480f * hdFactor);
            var panel = new Rectangle((int)ScrollManager.screenSize.X / 2 - width / 2,
                (int)ScrollManager.screenSize.Y / 2 - height / 2, width, height);
            InterfaceRender.DrawRect(panel, alpha, 4);
            Text.DrawText(__instance.title, new Vector2(panel.Center.X, panel.Y + 30f * hdFactor),
                new Color(1f, 1f, 1f, alpha), 0.55f * hdFactor, 1);
            InterfaceRender.DrawRect(new Rectangle(panel.X, panel.Bottom + (int)(5f * hdFactor), panel.Width,
                (int)(50f * hdFactor)), alpha, 4);
            Text.DrawText(InvPicker.strs[79], new Vector2(panel.X + 20f * hdFactor, panel.Bottom + 30f * hdFactor),
                new Color(1f, 1f, 1f, alpha), 0.45f * hdFactor, 0, p, 1);
            Text.DrawText(InvPicker.strs[147], new Vector2(panel.X + 250f * hdFactor, panel.Bottom + 30f * hdFactor),
                new Color(1f, 1f, 1f, alpha), 0.45f * hdFactor, 0, p, 1);
            Text.DrawText(InvPicker.strs[99], new Vector2(panel.X + 480f * hdFactor, panel.Bottom + 30f * hdFactor),
                new Color(1f, 1f, 1f, alpha), 0.45f * hdFactor, 0, p, 1);

            if (StorageJobMgr.busy) return false;

            var saves = Game1.charSaveList.charSaveChar;
            var total = saves.Length;
            var maxRow = MaxTopRow(total, state);
            state.ScrollIndex = Clamp(state.ScrollIndex, 0, maxRow);

            var oldScroll = ScrollManager.scroll;
            var oldZoom = ScrollManager.zoom;
            ref var scrollAdjust = ref ScrollAdjustRef(__instance);
            ScrollManager.zoom = scrollAdjust;
            ScrollManager.UpdateCannedValues();
            var aligned = false;

            var extra = ExtraSlotsEnabled;
            for (var cell = 0; cell < state.VisibleRows * 2; cell++)
            {
                int row;
                int col;
                int slot;
                if (extra)
                {
                    row = cell / 2;
                    col = cell % 2;
                    slot = (state.ScrollIndex + row) * 2 + col;
                }
                else
                {
                    slot = cell;
                    col = cell / 5;
                    row = cell % 5;
                }
                if (slot < 0 || slot >= total) continue;

                var vector = new Vector2(panel.X + 16f * hdFactor + col * 310f * hdFactor,
                    panel.Y + 56f * hdFactor + row * 80f * hdFactor);
                var item = __instance.item[slot];
                var itemAlpha = alpha * (0.5f + item.sel * 0.5f);

                if (Monitor.TryEnter(Game1.charSaveList.charSaveSemaphore, 1000))
                {
                    try
                    {
                        var save = saves[slot];
                        if (save.exists)
                        {
                            Text.DrawText(item.str[0], vector + new Vector2(50f, 24f) * hdFactor,
                                new Color(1f, 1f, 1f, itemAlpha), 0.55f * hdFactor, 0, 130f * scale * hdFactor);
                            Text.DrawText(item.str[1], vector + new Vector2(50f, 48f) * hdFactor,
                                new Color(1f, 1f, 1f, itemAlpha), 0.55f * hdFactor, 0);
                            Text.DrawText(item.str[2], vector + new Vector2(270f, 48f) * hdFactor,
                                new Color(1f, 1f, 1f, itemAlpha), 0.55f * hdFactor, 2);

                            var flag2 = false;
                            if (save.challengeMode || save.p.seed > -1)
                            {
                                flag2 = true;
                                SpriteTools.sprite.Draw(Text.texture, vector + new Vector2(245f, 24f) * hdFactor,
                                    new Rectangle?(new Rectangle(768, 576, 128, 128)),
                                    new Color(1f, 1f, 1f, item.str[3] != null ? alpha * 0.5f : alpha), 0f,
                                    new Vector2(64f, 64f), 0.25f * hdFactor, SpriteEffects.None, 1f);
                            }

                            var ngText = item.str[3] != null ? item.str[3] : new StringBuilder("");
                            var text = ngText.ToString();
                            var num3 = 251f * hdFactor;
                            ngText = new StringBuilder(text);
                            if (flag2) num3 -= 20f * hdFactor;
                            Text.DrawText(ngText, vector + new Vector2(num3, 24f * hdFactor),
                                new Color(1f, 1f, 0f, alpha), 0.55f * hdFactor, 2);

                            if (item.str[4].ToString() == "Enhanced")
                            {
                                var vector2 = vector + new Vector2(num3 - 6f * hdFactor, 24f * hdFactor);
                                if (text.Contains("NG+")) vector2.X -= 47f * hdFactor;
                                if (text.Length > 3) vector2.X -= 12f * hdFactor;
                                var num4 = 0.25f * hdFactor;
                                Textures.tex[ParticleManager.spritesTexIdx].Draw(vector2, 0,
                                    new Vector2(num4, num4), 0f, 1f, 1f, 0f, alpha);
                                Textures.tex[ParticleManager.spritesTexIdx].Draw(vector2, 0,
                                    new Vector2(num4, num4), 0f, 1f, 1f, 0f, alpha);
                                Textures.tex[ParticleManager.spritesTexIdx].Draw(vector2, 0,
                                    new Vector2(num4, num4), 0f, 1f, 1f, 0f, alpha);
                                var vector3 = new Vector2(vector2.X - 5f * hdFactor, vector2.Y);
                                Text.DrawText(new StringBuilder("E"), vector3,
                                    new Color(0f, 0f, 0f, alpha), 0.55f * hdFactor, 1);
                            }

                            if (save.p.currentCreedIdx > -1)
                                InterfaceRender.DrawCreed(save.p.currentCreedIdx,
                                    vector + new Vector2(265f, 24f) * hdFactor, 0.45f * hdFactor, alpha);
                        }
                        else
                        {
                            Text.DrawText(item.str[0], vector + new Vector2(140f, 36f) * hdFactor,
                                new Color(1f, 1f, 1f, itemAlpha), 0.55f * hdFactor, 1);
                        }

                        if (extra)
                        {
                            Text.DrawText(new StringBuilder((slot + 1).ToString()),
                                vector + new Vector2(4f, 14f) * hdFactor,
                                new Color(1f, 1f, 1f, itemAlpha), 0.5f * hdFactor, 0);
                        }
                    }
                    finally
                    {
                        Monitor.Exit(Game1.charSaveList.charSaveSemaphore);
                    }
                }

                var cardRect = new Rectangle((int)vector.X, (int)vector.Y, (int)(290f * hdFactor),
                    (int)(78f * hdFactor));
                var hover = false;
                if (p.menuMgr.curLev == 15 && MouseInRect(p, cardRect))
                {
                    hover = true;
                    if (MouseMgr.isClick)
                    {
                        if (__instance.selected != slot)
                            __instance.selected = slot;
                        else
                            p.keyQueueAccept = true;
                    }
                    if (MouseMgr.isRightClick)
                    {
                        if (__instance.selected != slot)
                            __instance.selected = slot;
                        p.keyQueueYOption = true;
                    }
                }
                if (hover) InterfaceRender.DrawRect(cardRect, alpha * 0.5f + 0.1f, 1);
                InterfaceRender.DrawRect(cardRect, alpha * item.sel * 0.85f + 0.1f, 1);

                if (alpha > 0.8f)
                {
                    ScrollManager.scroll = vector + new Vector2(32f, 70f) * hdFactor - ScrollManager.screenSize / 2f;
                    ScrollManager.scroll = -ScrollManager.scroll * 1.5f;
                    var screenLoc = ScrollManager.GetScreenLoc(new Vector2(0f, 0f), 0);
                    if (cell == 0)
                    {
                        var num5 = screenLoc.X - (vector.X + 32f * hdFactor);
                        scrollAdjust += num5 * 0.01f;
                        if (num5 > -0.25f && num5 < 0.25f) aligned = true;
                    }

                    if (Monitor.TryEnter(Game1.charSaveList.charSaveSemaphore, 1000))
                    {
                        try
                        {
                            var save = saves[slot];
                            if (save.exists)
                            {
                                save.c.equipment.active = true;
                                save.c.loc = new Vector2(0f, 0f);
                                if (aligned)
                                    save.c.draw.Draw(ScrollManager.GetScreenLoc(new Vector2(0f, 0f), 0),
                                        ScrollManager.cannedDepth[0] * hdFactor, -1f, false);
                                if (save.deadForever)
                                    InterfaceRender.DrawIcon(21, vector + new Vector2(30f, 34f) * hdFactor,
                                        0.8f * hdFactor, alpha);
                            }
                        }
                        finally
                        {
                            Monitor.Exit(Game1.charSaveList.charSaveSemaphore);
                        }
                    }
                }
            }

            ScrollManager.scroll = oldScroll;
            ScrollManager.zoom = oldZoom;
            ScrollManager.UpdateCannedValues();

            var totalRows = (total + 1) / 2;
            if (ExtraSlotsEnabled && totalRows > state.VisibleRows)
            {
                var trackX = panel.Right - (int)(12f * hdFactor);
                var trackTop = panel.Y + (int)(56f * hdFactor);
                var trackHeight = (int)((4f * 80f + 78f) * hdFactor);
                var thumbHeight = Math.Max((int)(8f * hdFactor),
                    trackHeight * state.VisibleRows / totalRows);
                var remaining = Math.Max(1, totalRows - state.VisibleRows);
                var thumbY = trackTop + (trackHeight - thumbHeight) * state.ScrollIndex / remaining;
                SpriteTools.sprite.Draw(Game1.nullTex,
                    new Rectangle(trackX, thumbY, Math.Max(2, (int)(2f * hdFactor)), thumbHeight),
                    new Color(1f, 1f, 1f, 0.35f * alpha));
            }

            return false;
        }

        private static bool MouseInRect(Player p, Rectangle rect) =>
            p.ID == GameStateManager.mainPlayerIdx && MouseMgr.isActive &&
            MouseMgr.mLoc.X > rect.X && MouseMgr.mLoc.X < rect.Right &&
            MouseMgr.mLoc.Y > rect.Y && MouseMgr.mLoc.Y < rect.Bottom;
    }
}
