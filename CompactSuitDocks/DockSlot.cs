using System;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace CompactSuitDocks
{
    // One genuine SuitLocker per checkpoint entry. All slots share the building's
    // transform, power, priority and physical return point. They never share gas.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class DockSlot : SuitLocker
    {
        [Serialize] private bool requested;
        internal Storage Inventory { get; private set; }
        internal DockBank Bank { get; private set; }
        internal bool Waiting => requested;
        internal bool Vacant => !requested && GetStoredOutfit() == null;

        private static readonly System.Action<SuitLocker, float> charge =
            Bind<System.Action<SuitLocker, float>>("ChargeSuit");
        private static readonly System.Action<SuitLocker> createFetch =
            Bind<System.Action<SuitLocker>>("CreateFetchChore");
        private static readonly System.Action<SuitLocker> cancelFetch =
            Bind<System.Action<SuitLocker>>("CancelFetchChore");

        private static T Bind<T>(string method) where T : Delegate =>
            (T)Delegate.CreateDelegate(typeof(T), AccessTools.DeclaredMethod(typeof(SuitLocker), method));

        protected override void OnSpawn()
        {
            // SuitLocker.OnSpawn starts the single-dock animation-driven state
            // machine. The bank owns the only meter, animation and power switch.
        }

        internal void Attach(DockBank bank, Storage inventory)
        {
            Bank = bank;
            Inventory = inventory;
        }

        internal void StartSlot(float suitMass, ReturnSuitWorkable returnPoint)
        {
            returnSuitWorkable = returnPoint;
            AccessTools.Field(typeof(SuitLocker), "OutfitMass").SetValue(this, suitMass);
            Inventory.OnStorageChange += OnContentsChanged;
            if (requested)
            {
                requested = false;
                Request();
            }
        }

        internal void Request()
        {
            if (!Vacant)
                return;
            requested = true;
            createFetch(this);
        }

        internal void Cancel()
        {
            if (!requested)
                return;
            requested = false;
            cancelFetch(this);
        }

        private void OnContentsChanged(GameObject item)
        {
            if (requested && GetStoredOutfit() != null)
                Cancel();
        }

        internal bool TryCharge(SuitTank tank, float dt)
        {
            float before = tank.GetTankAmount();
            charge(this, dt);
            return tank.GetTankAmount() > before;
        }

        protected override void OnCleanUp()
        {
            if (Inventory != null)
            {
                Inventory.OnStorageChange -= OnContentsChanged;
                Cancel();
            }
            base.OnCleanUp();
        }
    }
}
