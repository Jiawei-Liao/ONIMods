using System.Collections.Generic;

namespace CompactSuitDocks
{
    internal static class DockRules
    {
        internal const int Count = 10;
        internal const float WattsPerSuit = 120f;
        internal const float TankKg = 200f;
        internal const float PeakWatts = Count * WattsPerSuit;

        internal static int Empty(int docked, int pending) => Count - docked - pending;

        internal static (bool deliver, bool cancel, bool undock) MenuActions(int docked, int pending) =>
            (Empty(docked, pending) > 0, pending > 0, docked > 0);

        internal static (bool offline, bool noOxygen) Warnings(bool online, bool needsCharge, bool missingOxygen) =>
            (needsCharge && !online, needsCharge && online && missingOxygen);

        // The pipe has one physical endpoint. Each intake tick selects at most one
        // destination. Prefer the next tank with room, including unoccupied slots.
        internal static int NextTank(float[] levels, int cursor)
        {
            for (int offset = 0; offset < levels.Length; offset++)
            {
                int i = (cursor + offset) % levels.Length;
                if (levels[i] < TankKg)
                    return i;
            }
            return -1;
        }

        // GetAttachedLockers normally receives a fresh pooled list, but it also
        // allows callers to pass a list which already contains these entries.
        internal static void ExpandAt<T>(List<T> lockers, int index, T[] slots) where T : class
        {
            if (lockers.Contains(slots[0]) && lockers.Contains(slots[1]))
                return;
            lockers.RemoveAt(index);
            lockers.InsertRange(index, slots);
        }

        internal static float Watts(int charging) => WattsPerSuit * charging;
    }
}
