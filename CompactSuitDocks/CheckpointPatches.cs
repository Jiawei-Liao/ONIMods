using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace CompactSuitDocks
{
    [HarmonyPatch(typeof(SuitMarkerConfig), nameof(SuitMarkerConfig.ConfigureBuildingTemplate))]
    internal static class AcceptCompactDocks
    {
        private static void Postfix(GameObject go)
        {
            var marker = go.GetComponent<SuitMarker>();
            // IsAnyPrefabID compares the actual prefab ID, not extra tags.
            Tag id = CompactDockConfig.ID;
            if (Array.IndexOf(marker.LockerTags, id) < 0)
            {
                int end = marker.LockerTags.Length;
                Array.Resize(ref marker.LockerTags, end + 1);
                marker.LockerTags[end] = id;
            }
        }
    }

    // The stock grid scan has already checked adjacency, direction and enabled
    // flags. Keep its ordering and replace each visible locker with its ten slots.
    [HarmonyPatch(typeof(SuitMarker), nameof(SuitMarker.GetAttachedLockers))]
    internal static class ExpandDocks
    {
        private static void Postfix(List<SuitLocker> suit_lockers)
        {
            for (int i = suit_lockers.Count - 1; i >= 0; i--)
            {
                if (!(suit_lockers[i] is DockSlot anchor) || anchor.Bank == null)
                    continue;
                DockRules.ExpandAt<SuitLocker>(suit_lockers, i, anchor.Bank.Slots);
            }
        }
    }
}
