using HarmonyLib;
using HotLavaArchipelagoPlugin.Gameplay.Modifiers;
using Klei.HotLava.Settings;
using System;

namespace HotLavaArchipelagoPlugin.Helpers
{
    internal static class ModifierHelper
    {
        /// <summary>
        /// Equips the Archipelago (Ability Randomizer) moveset on the active profile, and on the
        /// local player if one is currently spawned. Must be called on the main thread.
        /// </summary>
        public static void EquipArchipelagoModifier()
        {
            int? index = GetArchipelagoModifierIndex();
            if (index == null)
            {
                Plugin.Logger.LogWarning("Could not find the Archipelago modifier to equip");
                return;
            }

            // Profiles.Data.Modifier's setter indexes the active profile, so make sure there is one
            Traverse profileData = Traverse.CreateWithType("Klei.HotLava.Profiles.Data");
            if (profileData.Field("s_ActiveProfile").GetValue<int>() < 0)
            {
                Plugin.Logger.LogWarning("No active profile, not equipping the Archipelago modifier");
                return;
            }

            byte modifier = (byte)index.Value;

            // The selected moveset is saved to the profile; the game reads it whenever the player spawns
            if (profileData.Property("Modifier").GetValue<byte>() != modifier)
            {
                profileData.Property("Modifier").SetValue(modifier);
                Plugin.Logger.LogInfo("Equipped the Archipelago modifier");
            }

            // Apply it to the player already in the level too, so it doesn't wait for a respawn
            object? localPlayer = Traverse.CreateWithType("Klei.HotLava.Online.State").Property("LocalPlayer").GetValue();
            if (localPlayer != null)
            {
                Traverse owner = Traverse.Create(localPlayer).Field("m_Owner");
                if (owner.GetValue() != null)
                {
                    owner.Field("m_Modifier").SetValue(modifier);
                    owner.Method("UpdateModifier").GetValue();
                }
            }
        }

        private static int? GetArchipelagoModifierIndex()
        {
            Array? modifiers = Traverse.Create<CharacterModifierData>()
                .Field("s_Instance")
                .Field("m_Modifiers")
                .GetValue<Array>();

            if (modifiers == null) return null;

            for (int i = 0; i < modifiers.Length; i++)
            {
                object? modifier = Traverse.Create(modifiers.GetValue(i)).Field("m_Modifier").GetValue();
                if (modifier is AbilityRandomizerModifier)
                {
                    return i;
                }
            }

            return null;
        }
    }
}
