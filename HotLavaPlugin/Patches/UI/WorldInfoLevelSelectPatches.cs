using HarmonyLib;
using HotLavaArchipelagoPlugin.Archipelago;
using HotLavaArchipelagoPlugin.Archipelago.Data;
using HotLavaArchipelagoPlugin.Archipelago.Models.Items.Progression;
using HotLavaArchipelagoPlugin.GameData;
using HotLavaArchipelagoPlugin.Models.Game;
using Klei.HotLava.UI;
using System.Linq;
using System.Reflection;
using UnityEngine.UI;

namespace HotLavaArchipelagoPlugin.Patches.UI
{
    [HarmonyPatch(typeof(WorldInfoLevelSelect))]
    internal class WorldInfoLevelSelectPatches
    {
        [HarmonyPatch(nameof(WorldInfoLevelSelect.SetLocked))]
        [HarmonyPrefix]
        public static void SetLocked_Prefix(WorldInfoLevelSelect __instance, ref WorldInfoLevelSelect.LockState locked, ref string info_text)
        {
            if (Multiworld.Connected)
            {
                string levelName = GetLevelName(__instance);

                WorldUnlockItem? worldUnlockItem = Items.GetItems<WorldUnlockItem>()
                    .FirstOrDefault(m => m.InternalName == levelName);

                if (worldUnlockItem == null) return;

                if (Multiworld.HasReceivedItem(worldUnlockItem))
                {
                    locked = WorldInfoLevelSelect.LockState.Unlocked;
                    info_text = string.Empty;
                }
                else
                {
                    locked = WorldInfoLevelSelect.LockState.ProgressionLocked;
                    info_text = "  Locked ";
                }
            }
        }

        [HarmonyPatch("SetSeasonalEventLabel")]
        [HarmonyPrefix]
        public static bool SetSeasonalEventLabel_Prefix(WorldInfoLevelSelect __instance)
        {
            if (Multiworld.Connected)
            {
                string levelName = GetLevelName(__instance);
                WorldInfo world = Worlds.AllWorlds
                    .FirstOrDefault(w => w.InternalName == levelName);

                if (world != null && world.Name == Multiworld.GetSlotData().GoalWorld)
                {
                    Text eventLabelText = __instance.m_EventActiveLabel.GetComponent<Text>();
                    eventLabelText.text = "Goal!";
                    __instance.m_EventActiveLabel.SetActive(true);
                    return false;
                }
            }
            return true;
        }

        private static string GetLevelName(WorldInfoLevelSelect __instance)
        {
            FieldInfo field = __instance.GetType().GetField("m_LevelName", BindingFlags.NonPublic | BindingFlags.Instance);
            return (string)field.GetValue(__instance);
        }
    }
}
