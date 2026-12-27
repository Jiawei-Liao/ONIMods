using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace CompactSuitDocks
{
    // Vanilla calls GetComponent<Storage>() directly in these methods. Change
    // only the destination lookup. The original transfer, equipment, durability,
    // and fetch logic still runs. Ordinary lockers always use the original lookup.
    [HarmonyPatch]
    internal static class SlotStorage
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            string[] methods =
            {
                nameof(SuitLocker.GetStoredOutfit), "GetOxygen", "ChargeSuit",
                "CreateFetchChore", nameof(SuitLocker.DropSuit),
                nameof(SuitLocker.EquipTo), nameof(SuitLocker.UnequipFrom)
            };
            foreach (string method in methods)
                yield return AccessTools.DeclaredMethod(typeof(SuitLocker), method);
        }

        private static Storage Resolve(SuitLocker locker) =>
            locker is DockSlot slot ? slot.Inventory : locker.GetComponent<Storage>();

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase original)
        {
            return ComponentLookup.Redirect<Storage>(instructions, original, 1,
                AccessTools.DeclaredMethod(typeof(SlotStorage), nameof(Resolve)));
        }
    }

    internal static class ComponentLookup
    {
        // Fail during patching if a new game build changes one of the expected
        // call sites. Silently using the first Storage could move the wrong suit.
        internal static IEnumerable<CodeInstruction> Redirect<T>(IEnumerable<CodeInstruction> instructions,
            MethodBase original, int expected, MethodInfo replacement)
        {
            int count = 0;
            CodeInstruction previous = null;
            foreach (var instruction in instructions)
            {
                if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
                    && instruction.operand is MethodInfo method && method.DeclaringType == typeof(Component)
                    && method.Name == nameof(Component.GetComponent) && method.IsGenericMethod
                    && method.ReturnType == typeof(T) && method.GetParameters().Length == 0
                    && previous?.opcode == OpCodes.Ldarg_0)
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    count++;
                }
                previous = instruction;
                yield return instruction;
            }
            if (count != expected)
                throw new InvalidOperationException($"Compact Suit Docks: {original} has {count} matching lookups, expected {expected}.");
        }
    }

    // Direct urgent/idle returns use the building's one ReturnSuitWorkable.
    // Both the vacancy test and the actual transfer must target a vacant slot.
    [HarmonyPatch(typeof(SuitLocker.ReturnSuitWorkable), "OnCompleteWork")]
    internal static class ReturnToVacancy
    {
        private static SuitLocker Resolve(SuitLocker.ReturnSuitWorkable point)
        {
            var locker = point.GetComponent<SuitLocker>();
            if (locker is DockSlot slot && slot.Bank != null)
                return slot.Bank.FirstVacancy() ?? slot;
            return locker;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase original)
        {
            return ComponentLookup.Redirect<SuitLocker>(instructions, original, 2,
                AccessTools.DeclaredMethod(typeof(ReturnToVacancy), nameof(Resolve)));
        }
    }

    [HarmonyPatch(typeof(SuitLocker), nameof(SuitLocker.CanDropOffSuit))]
    internal static class SlotVacancy
    {
        private static bool Prefix(SuitLocker __instance, ref bool __result)
        {
            if (!(__instance is DockSlot slot))
                return true;
            __result = slot.Vacant;
            return false;
        }
    }

    // UnequipFrom asks for a replacement when a worn-out suit comes back.
    [HarmonyPatch(typeof(SuitLocker), nameof(SuitLocker.ConfigRequestSuit))]
    internal static class ReplaceWornSuit
    {
        private static bool Prefix(SuitLocker __instance)
        {
            if (!(__instance is DockSlot slot))
                return true;
            slot.Request();
            return false;
        }
    }

    [HarmonyPatch(typeof(SuitLockerSideScreen), nameof(SuitLockerSideScreen.IsValidForTarget))]
    internal static class HideSingleLockerScreen
    {
        private static void Postfix(GameObject target, ref bool __result)
        {
            if (__result && target.GetComponent<DockBank>() != null)
                __result = false;
        }
    }
}
