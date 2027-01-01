using HarmonyLib;
using HotLavaArchipelagoPlugin.Archipelago;
using HotLavaArchipelagoPlugin.Archipelago.Data;
using HotLavaArchipelagoPlugin.Gameplay.Modifiers;
using Klei.HotLava.Character;
using Klei.HotLava.Character.Modifiers;
using Klei.HotLava.Enums;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace HotLavaArchipelagoPlugin.Patches.Character
{
    /// <summary>
    /// Modifies functions ran on the player controller
    /// </summary>
    [HarmonyPatch(typeof(PlayerController))]
    internal class PlayerControllerPatches
    {
        /// <summary>
        /// The reason the local player was last killed, as passed in before the game rewrites it.
        /// Dying the same way within 16 seconds makes BroadcastKilled swap the reason to Cooldown
        /// (to skip the death animation), so this keeps the real cause.
        /// </summary>
        public static eDeathReason LastBroadcastDeathReason { get; private set; } = eDeathReason.NONE;

        [HarmonyPatch(nameof(PlayerController.BroadcastKilled))]
        [HarmonyPrefix]
        public static void BroadcastKilled_Prefix(PlayerController __instance, eDeathReason reason)
        {
            if (__instance.IsMine && reason != eDeathReason.Cooldown)
            {
                LastBroadcastDeathReason = reason;
            }
        }

        [HarmonyPatch("StartCrouching")]
        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> StartCrouching_Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo canSlideMethod = AccessTools.Method(typeof(PlayerControllerPatches), nameof(PlayerControllerPatches.CanSlide));

            return new CodeMatcher(instructions).MatchForward(false, new CodeMatch(OpCodes.Isinst, typeof(SlideJumpModifier)))
                 .Set(OpCodes.Call, canSlideMethod)
                 .InstructionEnumeration();
        }

        public static bool CanSlide(PlayerControllerModifier modifier)
        {
            bool canSlide = modifier is SlideJumpModifier || modifier is AbilityRandomizerModifier;

            if (canSlide && Multiworld.Connected)
            {
                canSlide &= Multiworld.HasReceivedItem(Items.SlideJump);
            }

            return canSlide;
        }
    }
}
