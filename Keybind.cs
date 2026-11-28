using System;
using BepInEx.Configuration;
using Microsoft.Xna.Framework.Input;

namespace SaS1Tweaks
{
    internal sealed class Keybind
    {
        public const int PadA = -14;
        public const int PadB = -15;
        public const int PadX = -16;
        public const int PadY = -17;
        public const int PadLb = -20;
        public const int PadRb = -18;
        public const int PadLt = -21;
        public const int PadRt = -19;
        public const int PadLs = -28;
        public const int PadRs = -29;
        public const int PadStart = -22;
        public const int PadBack = -23;
        public const int PadDLeft = -10;
        public const int PadDRight = -11;
        public const int PadDUp = -12;
        public const int PadDDown = -13;

        private const Keys KeyNone = (Keys)0;

        private readonly ConfigEntry<string> _config;
        private string _lastRaw;

        public Keys KbMod;
        public Keys KbKey;
        public int PadMod;
        public int PadButton;
        public bool Enabled = true;

        internal Keybind(ConfigEntry<string> config)
        {
            _config = config;
            SyncFromConfig();
        }

        internal bool Held(KeyboardState keyboard, GamePadState gamepad)
        {
            return HeldKeyboard(keyboard) || HeldGamepad(gamepad);
        }

        internal bool HeldKeyboard(KeyboardState keyboard)
        {
            SyncFromConfig();
            if (!Enabled || KbKey == KeyNone || !keyboard.IsKeyDown(KbKey))
                return false;
            return KbMod == KeyNone || IsModifierDown(keyboard, KbMod);
        }

        internal bool HeldGamepad(GamePadState gamepad)
        {
            SyncFromConfig();
            if (!Enabled || PadButton == 0 || !IsPadDown(gamepad, PadButton))
                return false;
            return PadMod == 0 || IsPadDown(gamepad, PadMod);
        }

        internal string DisplayString()
        {
            SyncFromConfig();
            string keyboard = null;
            if (KbKey != KeyNone)
                keyboard = KbMod == KeyNone ? KeyName(KbKey) : KeyName(KbMod) + "+" + KeyName(KbKey);

            string pad = null;
            if (PadButton != 0)
                pad = PadMod == 0 ? PadName(PadButton) : PadName(PadMod) + "+" + PadName(PadButton);

            string combo = keyboard != null && pad != null ? keyboard + " / " + pad :
                keyboard ?? pad ?? "Unbound";
            return Enabled ? combo : combo + " [off]";
        }

        private void SyncFromConfig()
        {
            if (_config == null)
                return;

            string raw = _config.Value;
            if (raw == _lastRaw)
                return;

            Parse(raw);
            _lastRaw = raw;
        }

        private void Parse(string raw)
        {
            KbMod = KeyNone;
            KbKey = KeyNone;
            PadMod = 0;
            PadButton = 0;
            Enabled = true;
            if (string.IsNullOrEmpty(raw))
                return;

            string[] parts = raw.Split('|');
            if (parts.Length >= 1)
                KbMod = ParseKey(parts[0]);
            if (parts.Length >= 2)
                KbKey = ParseKey(parts[1]);
            if (parts.Length >= 3)
                int.TryParse(parts[2], out PadMod);
            if (parts.Length >= 4)
                int.TryParse(parts[3], out PadButton);
            if (parts.Length >= 5)
                Enabled = parts[4] != "0";
        }

        private static Keys ParseKey(string text)
        {
            if (string.IsNullOrEmpty(text) || text == "None" || text == "0")
                return KeyNone;
            try
            {
                return (Keys)Enum.Parse(typeof(Keys), text);
            }
            catch
            {
                return KeyNone;
            }
        }

        private static bool IsModifierDown(KeyboardState keyboard, Keys modifier)
        {
            switch (modifier)
            {
                case Keys.LeftControl:
                case Keys.RightControl:
                    return keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
                case Keys.LeftShift:
                case Keys.RightShift:
                    return keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
                case Keys.LeftAlt:
                case Keys.RightAlt:
                    return keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
                default:
                    return keyboard.IsKeyDown(modifier);
            }
        }

        internal static bool IsPadDown(GamePadState gamepad, int code)
        {
            switch (code)
            {
                case PadA: return gamepad.Buttons.A == ButtonState.Pressed;
                case PadB: return gamepad.Buttons.B == ButtonState.Pressed;
                case PadX: return gamepad.Buttons.X == ButtonState.Pressed;
                case PadY: return gamepad.Buttons.Y == ButtonState.Pressed;
                case PadLb: return gamepad.Buttons.LeftShoulder == ButtonState.Pressed;
                case PadRb: return gamepad.Buttons.RightShoulder == ButtonState.Pressed;
                case PadLt: return gamepad.Triggers.Left > 0.5f;
                case PadRt: return gamepad.Triggers.Right > 0.5f;
                case PadLs: return gamepad.Buttons.LeftStick == ButtonState.Pressed;
                case PadRs: return gamepad.Buttons.RightStick == ButtonState.Pressed;
                case PadStart: return gamepad.Buttons.Start == ButtonState.Pressed;
                case PadBack: return gamepad.Buttons.Back == ButtonState.Pressed;
                case PadDLeft: return gamepad.DPad.Left == ButtonState.Pressed;
                case PadDRight: return gamepad.DPad.Right == ButtonState.Pressed;
                case PadDUp: return gamepad.DPad.Up == ButtonState.Pressed;
                case PadDDown: return gamepad.DPad.Down == ButtonState.Pressed;
                default: return false;
            }
        }

        private static string KeyName(Keys key)
        {
            switch (key)
            {
                case Keys.LeftControl:
                case Keys.RightControl: return "Ctrl";
                case Keys.LeftShift:
                case Keys.RightShift: return "Shift";
                case Keys.LeftAlt:
                case Keys.RightAlt: return "Alt";
                default: return key.ToString();
            }
        }

        private static string PadName(int code)
        {
            switch (code)
            {
                case PadA: return "A";
                case PadB: return "B";
                case PadX: return "X";
                case PadY: return "Y";
                case PadLb: return "LB";
                case PadRb: return "RB";
                case PadLt: return "LT";
                case PadRt: return "RT";
                case PadLs: return "LS";
                case PadRs: return "RS";
                case PadStart: return "Start";
                case PadBack: return "Back";
                case PadDLeft: return "DLeft";
                case PadDRight: return "DRight";
                case PadDUp: return "DUp";
                case PadDDown: return "DDown";
                default: return "?";
            }
        }
    }
}
