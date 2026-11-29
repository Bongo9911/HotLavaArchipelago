using HarmonyLib;
using HotLavaArchipelagoPlugin.Archipelago;
using HotLavaArchipelagoPlugin.Archipelago.Data;
using Klei.HotLava.Physics;

namespace HotLavaArchipelagoPlugin.Patches.Physics
{
    [HarmonyPatch(typeof(Trampoline))]
    internal class TrampolinePatches
    {
        /// <summary>
        /// Prevent bouncing without trampolines unlocked
        /// </summary>
        /// <returns></returns>
        [HarmonyPatch("ProcessBounce")]
        [HarmonyPrefix]
        public static bool ProcessBounce_Prefix()
        {
            if (Multiworld.Connected && !Multiworld.HasReceivedItem(Items.Trampolines))
            {
                return false;
            }
            return true;
        }
    }
}
