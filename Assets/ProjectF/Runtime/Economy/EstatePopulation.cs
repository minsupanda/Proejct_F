using System;
using System.Collections.Generic;
using ProjectF.Invasion;
using UnityEngine;

namespace ProjectF.Economy
{
    /// <summary>Civilians remain residents while reserved for training; deployment converts one to a defender.</summary>
    public sealed class EstatePopulation : MonoBehaviour
    {
        [SerializeField] private PopulationSettings settings;
        [SerializeField] private EstateStockpile stockpile;
        [SerializeField] private PortalInvasion invasion;
        private readonly Dictionary<HouseBuilding, int> houses = new Dictionary<HouseBuilding, int>();
        private long houseCapacity;
        private bool initialized, arriving;
        private int lastArmy;
        private float nextRosterCheck;
        private Action commitArrival;
        public event Action Changed;
        public PopulationSettings Settings => settings;
        public int Civilians { get; private set; }
        public int ReservedCivilians { get; private set; }
        public int AssignedWorkers { get; private set; }
        public int AvailableCivilians => Civilians - ReservedCivilians - AssignedWorkers;
        public int Army => invasion != null ? invasion.DefenderCount : 0;
        public int TotalResidents => Civilians + Army;
        public int HousingCapacity => (int)Math.Min(int.MaxValue, (settings != null ? settings.BaseHousing : 0) + houseCapacity);
        public int HouseCount => houses.Count;
        public float RemainingSeconds { get; private set; }
        public bool PreparationAvailable => initialized && isActiveAndEnabled && invasion != null && invasion.isActiveAndEnabled
            && invasion.State == InvasionState.Ready && Time.timeScale > 0;
        public bool CanReserveRecruit => PreparationAvailable && AvailableCivilians > 0;
        public bool HasHousingSpace => TotalResidents < HousingCapacity && Civilians < 100000;
        private void Awake()
        {
            if (settings == null || stockpile == null || invasion == null)
            { Debug.LogError("Population requires settings, stockpile and invasion references.", this); enabled = false; return; }
            Civilians = settings.StartingCivilians; RemainingSeconds = settings.ArrivalSeconds;
            commitArrival = CompleteArrival; initialized = true;
        }
        private void OnEnable()
        {
            if (invasion != null) invasion.Changed += NotifyChanged;
            if (stockpile != null) stockpile.Changed += NotifyChanged;
        }
        private void Start() => NotifyChanged();
        private void OnDisable()
        {
            if (invasion != null) invasion.Changed -= NotifyChanged;
            if (stockpile != null) stockpile.Changed -= NotifyChanged;
        }
        private void Update()
        {
            if (!initialized) return;
            if (Time.unscaledTime >= nextRosterCheck)
            {
                nextRosterCheck = Time.unscaledTime + .25f;
                if (lastArmy != Army) NotifyChanged();
            }
            if (!PreparationAvailable || !HasHousingSpace || !stockpile.isActiveAndEnabled || arriving) return;
            RemainingSeconds = Mathf.Max(0, RemainingSeconds - Time.deltaTime);
            if (RemainingSeconds > 0 || stockpile.Food < settings.ArrivalFood) return;
            arriving = true;
            try
            {
                if (settings.ArrivalFood == 0) { CompleteArrival(); NotifyChanged(); }
                else stockpile.TrySpendFood(settings.ArrivalFood, commitArrival);
            }
            finally { arriving = false; }
        }
        private void CompleteArrival() { Civilians++; RemainingSeconds = settings.ArrivalSeconds; }

        // The owning recruitment transaction publishes only after resources, slot and population agree.
        internal PopulationReservation ReserveRecruit()
        {
            if (!CanReserveRecruit) throw new InvalidOperationException("Validate population before paying for a recruit.");
            ReservedCivilians++; return new PopulationReservation(this);
        }
        internal void SettleRecruit(PopulationReservation reservation, bool deployed)
        {
            if (reservation == null || reservation.Owner != this || !reservation.Pending) return;
            reservation.Pending = false; ReservedCivilians--;
            if (deployed) Civilians--;
        }
        internal WorkerReservation ReserveWorker()
        {
            if (!CanReserveRecruit) return null;
            AssignedWorkers++; return new WorkerReservation(this);
        }
        internal void ReleaseWorker(WorkerReservation reservation)
        {
            if (reservation == null || reservation.Owner != this || !reservation.Pending) return;
            reservation.Pending = false; AssignedWorkers--;
        }
        internal void RegisterHouse(HouseBuilding house, int capacity)
        {
            if (house == null || houses.ContainsKey(house)) return;
            houses.Add(house, capacity); houseCapacity += capacity; NotifyChanged();
        }
        internal void UnregisterHouse(HouseBuilding house)
        {
            if (!houses.TryGetValue(house, out int capacity)) return;
            houses.Remove(house); houseCapacity -= capacity; NotifyChanged();
        }
        internal void NotifyChanged() { lastArmy = Army; Changed?.Invoke(); }
    }
    internal sealed class PopulationReservation
    {
        internal PopulationReservation(EstatePopulation owner) => Owner = owner;
        internal EstatePopulation Owner { get; }
        internal bool Pending { get; set; } = true;
    }
    internal sealed class WorkerReservation
    {
        internal WorkerReservation(EstatePopulation owner) => Owner = owner;
        internal EstatePopulation Owner { get; }
        internal bool Pending { get; set; } = true;
    }
}
