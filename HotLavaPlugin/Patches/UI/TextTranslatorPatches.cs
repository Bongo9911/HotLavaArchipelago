using HarmonyLib;
using Klei.L10n;

namespace HotLavaArchipelagoPlugin.Patches.UI
{
    /// <summary>
    /// Applies patches to the logic surrounding text translation
    /// </summary>
    [HarmonyPatch(typeof(TextTranslator))]
    internal class TextTranslatorPatches
    {
        [HarmonyPatch("ApplyKey")]
        [HarmonyPrefix]
        public static bool ApplyKey_Prefix(TextTranslator __instance)
        {
            if (__instance.m_Key == "STRINGS.UI.FRONTEND.MAIN_MENU_SCREEN.MENU_DECORATIONS.ACTIVE_EVENT")
            {
                return false;
            }
            return true;
        }
    }
}
