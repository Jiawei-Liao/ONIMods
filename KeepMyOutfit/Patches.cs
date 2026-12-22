using System;
using System.Collections.Generic;
using HarmonyLib;
using Layer = WearableAccessorizer.WearableType;

namespace KeepMyOutfit
{
    [HarmonyPatch(typeof(WearableAccessorizer), "GetHighestAccessory")]
    internal static class ClothingPatch
    {
        private static readonly Func<WearableAccessorizer, Equippable> GetSuit =
            AccessTools.MethodDelegate<Func<WearableAccessorizer, Equippable>>(
                AccessTools.Method(typeof(WearableAccessorizer), "GetSuitEquippable"));

        private static void Postfix(WearableAccessorizer __instance, ref Layer __result)
        {
            // Only change the selected drawing layer. ONI owns the actual wearable list.
            if (__result == Layer.Suit || __result == Layer.CustomSuit)
            {
                var suit = GetSuit(__instance);
                if (suit == null || !Mod.Settings.HideSuit(suit.def.Id))
                    return;
            }
            else if (__result != Layer.Outfit)
                return;

            var layers = __instance.Wearables;
            layers.TryGetValue(Layer.Outfit, out var outfit);
            __result = Underneath(Mod.Settings, outfit?.AnimNames, layers.ContainsKey(Layer.CustomClothing));
        }

        internal static Layer Underneath(Options settings, List<string> outfitAnims, bool custom)
        {
            // SleepClinicPajamas shares the Outfit slot. Use the rendered layer so
            // the same rule works during restoration and under hidden suit bodies.
            if (outfitAnims != null)
            {
                bool pajamas = outfitAnims.Contains("body_pajamas_kanim");
                if (!(pajamas ? settings.HidePajamas : settings.HideClothing))
                    return Layer.Outfit;
            }
            return custom ? Layer.CustomClothing : Layer.Basic;
        }
    }

    [HarmonyPatch(typeof(HelmetController), "ShowHelmet")]
    internal static class HelmetPatch
    {
        private static readonly Func<HelmetController, KBatchedAnimController> GetController =
            AccessTools.MethodDelegate<Func<HelmetController, KBatchedAnimController>>(
                AccessTools.Method(typeof(HelmetController), "GetAssigneeController"));

        private static void Postfix(HelmetController __instance)
        {
            // Let ShowHelmet maintain its own state and update the jet effects.
            if (Mod.Settings.HideHelmets)
            {
                var controller = GetController(__instance);
                if (controller != null)
                    controller.SetSymbolVisiblity("snapTo_neck", false);
            }
        }
    }

    [HarmonyPatch(typeof(SnapOn))]
    internal static class AttachmentPatch
    {
        // Detaching also hides the underlying symbol (including the foot).
        // Skip both operations for equipment that never drew an attachment.
        [HarmonyPrefix, HarmonyPatch("AttachSnapOnByName")]
        private static bool Attach(string __0) => !Mod.Settings.HideAttachment(__0);

        [HarmonyPrefix, HarmonyPatch("DetachSnapOnByName")]
        private static bool Detach(string __0) => !Mod.Settings.HideAttachment(__0);
    }
}
