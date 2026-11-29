using HarmonyLib;
using HotLavaArchipelagoPlugin.Archipelago;
using HotLavaArchipelagoPlugin.Archipelago.Data;
using Klei.HotLava;

namespace HotLavaArchipelagoPlugin.Patches.Game
{
    [HarmonyPatch(typeof(TunnelFan))]
    internal class TunnelFanPatches
    {
        [HarmonyPatch("AddForce")]
        [HarmonyPrefix]
        public static bool AddForce_Prefix(TunnelFan __instance)
        {
            if (Multiworld.Connected)
            {
                return Multiworld.HasReceivedItem(Items.WindTunnels);
            }

            return true;
        }
    }
}
