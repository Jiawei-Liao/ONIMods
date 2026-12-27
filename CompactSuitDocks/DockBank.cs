using System;
using KSerialization;
using UnityEngine;
using SuitStatus = STRINGS.BUILDING.STATUSITEMS.SUIT_LOCKER;

namespace CompactSuitDocks
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class DockBank : KMonoBehaviour, ISim200ms
    {
        [Serialize] private int nextInlet;
        internal DockSlot[] Slots { get; private set; }

        private readonly float[] levels = new float[DockRules.Count];
        private ConduitConsumer inlet;
        private EnergyConsumer power;
        private Operational operational;
        private KBatchedAnimController animationController;
        private MeterController meter;
        private SuitLocker.ReturnSuitWorkable returns;
        private string animationName;
        private int occupied, ready, charging, waiting;
        private float oxygen;
        private KSelectable selectable;
        private (bool offline, bool noOxygen) activeWarnings;
        private static StatusItem summary, noOxygen, offline;
        private bool registered;
        private int menuHandle;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Slots = GetComponents<DockSlot>();
            var inventories = GetComponents<Storage>();
            if (Slots.Length != DockRules.Count || inventories.Length != DockRules.Count)
                throw new InvalidOperationException("Compact dock requires one storage per slot.");

            // SaveLoadRoot restores repeated component types in prefab order.
            for (int i = 0; i < Slots.Length; i++)
                Slots[i].Attach(this, inventories[i]);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            inlet = GetComponent<ConduitConsumer>();
            power = GetComponent<EnergyConsumer>();
            operational = GetComponent<Operational>();
            animationController = GetComponent<KBatchedAnimController>();
            returns = GetComponent<SuitLocker.ReturnSuitWorkable>();
            meter = new MeterController(animationController, "meter_target", "meter",
                Meter.Offset.Infront, Grid.SceneLayer.NoLayer, "meter_target", "meter_arrow", "meter_scale");

            var prefab = Assets.GetPrefab(GameTags.AtmoSuit);
            float mass = prefab != null ? prefab.GetComponent<PrimaryElement>().MassPerUnit
                : TUNING.EQUIPMENT.SUITS.ATMOSUIT_MASS;
            foreach (var slot in Slots)
                slot.StartSlot(mass, returns);

            SuitLocker.UpdateSuitMarkerStates(Grid.PosToCell(transform.position), gameObject);
            menuHandle = Subscribe((int)GameHashes.RefreshUserMenu, RefreshMenu);
            Game.Instance.gasConduitFlow.AddConduitUpdater(SelectDestination, ConduitFlowPriority.First);
            registered = true;
            if (summary == null)
            {
                summary = new StatusItem("CompactSuitCount", "{counts}", "{details}", "",
                    StatusItem.IconType.Info, NotificationType.Neutral, false, OverlayModes.None.ID,
                    showWorldIcon: false);
                summary.resolveStringCallback = (_, data) =>
                    $"Suits Docked: {((DockBank)data).occupied} / {DockRules.Count}";
                summary.resolveTooltipCallback = (_, data) => ((DockBank)data).Describe();
                noOxygen = new StatusItem("CompactSuitNoOxygen", SuitStatus.NO_OXYGEN.NAME,
                    SuitStatus.NO_OXYGEN.TOOLTIP, "status_item_suit_locker_no_oxygen",
                    StatusItem.IconType.Custom, NotificationType.BadMinor, false, OverlayModes.None.ID);
                offline = new StatusItem("CompactSuitOffline", SuitStatus.NOT_OPERATIONAL.NAME,
                    SuitStatus.NOT_OPERATIONAL.TOOLTIP, "", StatusItem.IconType.Info,
                    NotificationType.Neutral, false, OverlayModes.None.ID, showWorldIcon: false);
            }
            selectable = GetComponent<KSelectable>();
            selectable.AddStatusItem(summary, this);
            UpdateDock(0f);
            DockFinish.Apply(animationController, meter);
        }

        private void SelectDestination(float dt)
        {
            if (!inlet.CanConsume)
                return;
            for (int i = 0; i < Slots.Length; i++)
                levels[i] = Slots[i].Inventory.GetMassAvailable(GameTags.Oxygen);
            int index = DockRules.NextTank(levels, nextInlet);
            // When all tanks are full the vanilla capacity check stops intake.
            if (index < 0)
                return;
            inlet.storage = Slots[index].Inventory;
            nextInlet = (index + 1) % Slots.Length;
        }

        public void Sim200ms(float dt) => UpdateDock(dt);

        private void UpdateDock(float dt)
        {
            bool online = operational.IsOperational;
            bool needsCharge = false, missingOxygen = false;
            var previousActions = DockRules.MenuActions(occupied, waiting);
            occupied = ready = charging = waiting = 0;
            oxygen = 0f;
            foreach (var slot in Slots)
            {
                var suit = slot.GetStoredOutfit();
                if (suit != null)
                {
                    occupied++;
                    var tank = suit.GetComponent<SuitTank>();
                    if (tank != null && !tank.IsFull())
                    {
                        needsCharge = true;
                        // A neighbouring slot's oxygen cannot refill this suit.
                        if (!slot.HasOxygen())
                            missingOxygen = true;
                        else if (online && dt > 0 && slot.TryCharge(tank, dt))
                            charging++;
                    }
                    if (slot.GetPartiallyChargedOutfit() != null)
                        ready++;
                }
                else if (slot.Waiting)
                    waiting++;

                oxygen += slot.Inventory.GetMassAvailable(GameTags.Oxygen);
            }

            power.BaseWattageRating = DockRules.Watts(charging);
            operational.SetActive(charging > 0);
            var warnings = DockRules.Warnings(online, needsCharge, missingOxygen);
            if (warnings.offline != activeWarnings.offline)
                selectable.ToggleStatusItem(offline, warnings.offline);
            if (warnings.noOxygen != activeWarnings.noOxygen)
                selectable.ToggleStatusItem(noOxygen, warnings.noOxygen);
            activeWarnings = warnings;
            if (DockRules.Empty(occupied, waiting) > 0)
                returns.CreateChore();
            else
                returns.CancelChore();

            meter.SetPositionPercent(oxygen / (DockRules.Count * DockRules.TankKg));
            string next = charging > 0 ? "charging_loop" : occupied > 0 ? "has_suit" :
                waiting > 0 ? "awaiting_suit" : "no_suit";
            if (next != animationName)
            {
                animationName = next;
                animationController.Play(next, KAnim.PlayMode.Loop);
            }
            if (previousActions != DockRules.MenuActions(occupied, waiting))
                Game.Instance.userMenu.Refresh(gameObject);
        }

        internal DockSlot FirstVacancy()
        {
            foreach (var slot in Slots)
                if (slot.Vacant)
                    return slot;
            return null;
        }

        private string Describe()
        {
            string Mass(float kg, bool units) => GameUtil.GetFormattedMass(kg,
                massFormat: GameUtil.MetricMassFormat.Kilogram, includeSuffix: units, floatFormat: "{0:#,0.#}");
            return $"Ready for Use: <b>{ready}</b>\n" +
                $"Charging: <b>{charging}</b>\n" +
                $"Awaiting Delivery: <b>{waiting}</b>\n" +
                $"Empty: <b>{DockRules.Empty(occupied, waiting)}</b>\n\n" +
                $"Oxygen: {Mass(oxygen, false)} / {Mass(DockRules.Count * DockRules.TankKg, true)}\n" +
                $"Power Consumption: {GameUtil.GetFormattedWattage(DockRules.Watts(charging))}";
        }

        private void RefreshMenu(object data)
        {
            // Read live slots so clicks also update the menu while paused.
            int docked = 0, pending = 0;
            foreach (var slot in Slots)
            {
                if (slot.GetStoredOutfit() != null)
                    docked++;
                else if (slot.Waiting)
                    pending++;
            }
            var actions = DockRules.MenuActions(docked, pending);
            var menu = Game.Instance.userMenu;
            if (actions.deliver)
                menu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                    "action_move_to_storage", "Deliver Suits", Deliver,
                    tooltipText: "Duplicants will immediately deliver and dock the nearest unequipped suits"));
            if (actions.cancel)
                menu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                    "action_cancel", "Cancel Requests", CancelRequests,
                    tooltipText: "Cancel remaining suit deliveries"));
            if (actions.undock)
                menu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                    "action_empty_contents", "Undock Suits", Undock,
                    tooltipText: "Disconnect all docked suits, dropping them on the ground"));
        }

        private void Deliver()
        {
            foreach (var slot in Slots)
                slot.Request();
            Game.Instance.userMenu.Refresh(gameObject);
        }

        private void CancelRequests()
        {
            foreach (var slot in Slots)
                slot.Cancel();
            Game.Instance.userMenu.Refresh(gameObject);
        }

        private void Undock()
        {
            foreach (var slot in Slots)
                slot.DropSuit();
            Game.Instance.userMenu.Refresh(gameObject);
        }

        protected override void OnCleanUp()
        {
            if (registered && Game.Instance?.gasConduitFlow != null)
                Game.Instance.gasConduitFlow.RemoveConduitUpdater(SelectDestination);
            if (returns != null)
                returns.CancelChore();
            Unsubscribe(menuHandle);
            base.OnCleanUp();
        }
    }
}
