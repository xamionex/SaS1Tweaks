using BepInEx.Configuration;

namespace SaS1Tweaks
{
    /// <summary>
    /// Per player tweak entries. Values are read every frame, so menu edits apply immediately.
    /// </summary>
    internal sealed class PlayerTweaks
    {
        public readonly ConfigEntry<float> HealthRegen;
        public readonly ConfigEntry<float> StaminaRegen;
        public readonly ConfigEntry<float> ManaRegen;
        public readonly ConfigEntry<float> DamageMultiplier;
        public readonly ConfigEntry<float> DefenseMultiplier;
        public readonly ConfigEntry<float> BlockStaminaMultiplier;
        public readonly ConfigEntry<int> ParryWindowFrames;
        public readonly ConfigEntry<float> DropRateMultiplier;
        public readonly ConfigEntry<bool> NoSaltDrop;

        public PlayerTweaks(ConfigFile config, string section)
        {
            HealthRegen = config.Bind(section, "HealthRegen", 0f,
                new ConfigDescription("Extra health restored per second.",
                    new AcceptableValueRange<float>(0f, 1000f)));
            StaminaRegen = config.Bind(section, "StaminaRegen", 0f,
                new ConfigDescription("Extra stamina restored per second.",
                    new AcceptableValueRange<float>(0f, 1000f)));
            ManaRegen = config.Bind(section, "ManaRegen", 0f,
                new ConfigDescription("Extra mana restored per second.",
                    new AcceptableValueRange<float>(0f, 1000f)));

            DamageMultiplier = config.Bind(section, "DamageMultiplier", 1f,
                new ConfigDescription("Damage dealt by this player. 1 is vanilla.",
                    new AcceptableValueRange<float>(0.1f, 10f)));
            DefenseMultiplier = config.Bind(section, "DefenseMultiplier", 1f,
                new ConfigDescription("Higher values reduce damage taken by this player. 1 is vanilla.",
                    new AcceptableValueRange<float>(0.1f, 10f)));
            BlockStaminaMultiplier = config.Bind(section, "BlockStaminaMultiplier", 1f,
                new ConfigDescription("Stamina consumed when blocking. 1 is vanilla.",
                    new AcceptableValueRange<float>(0f, 5f)));
            ParryWindowFrames = config.Bind(section, "Parry Window (frames)", 12,
                new ConfigDescription(
                    "Length of the parry window in frames at 60 fps. SaS1 vanilla is 12 frames (0.2 s).",
                    new AcceptableValueRange<int>(0, 60)));
            DropRateMultiplier = config.Bind(section, "DropRateMultiplier", 1f,
                new ConfigDescription("Item drop rate for this player. 1 is vanilla.",
                    new AcceptableValueRange<float>(0.1f, 10f)));
            NoSaltDrop = config.Bind(section, "NoSaltDrop", false,
                "Keep carried salt when this player dies.");
        }
    }
}
