using System;
using System.Collections.Generic;
using ProjectF.Economy;
using ProjectF.Invasion;
using ProjectF.Player;
using UnityEngine;

namespace ProjectF.Combat
{
    public enum RecruitmentState { Idle, Training, Suspended, ExitBlocked, AtCapacity }
    public enum RallyPointResult { Available, Unavailable, OutsideMap, Blocked }

    /// <summary>One paid training slot. Scene dependencies are bound before a recruit is activated.</summary>
    public sealed class UnitRecruitment : MonoBehaviour
    {
        [SerializeField] private RecruitmentSettings settings;
        [SerializeField] private LordGrowth lordGrowth;
        [SerializeField] private EstateStockpile stockpile;
        [SerializeField] private EstatePopulation population;
        [SerializeField] private PortalInvasion invasion;
        [SerializeField] private NavigationWorld2D navigation;
        [SerializeField] private UnitCombat soldierPrefab;
        [SerializeField] private Transform[] exits;
        private readonly Collider2D[] overlaps = new Collider2D[16];
        private readonly ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        private readonly List<UnitCombat> recruits = new List<UnitCombat>(8);
        private bool initialized, changingSlot;
        private float nextExitCheck, nextRosterCheck;
        private int lastCount, serial;
        private EstatePayment payment;
        private PopulationReservation populationReservation;
        public event Action Changed;
        public RecruitmentSettings Settings => settings;
        public int MaximumAllies => settings != null ? Mathf.Min(64, settings.MaximumAllies
            + (lordGrowth != null ? lordGrowth.CapacityBonus : 0)) : 0;
        public RecruitmentState State { get; private set; }
        public bool IsTraining { get; private set; }
        public float RemainingSeconds { get; private set; }
        public bool HasRallyPoint { get; private set; }
        public Vector2 RallyPoint { get; private set; }
        public int AlliedCount => invasion != null ? invasion.DefenderCount : 0;
        public bool PreparationAvailable => initialized && isActiveAndEnabled && invasion != null
            && invasion.isActiveAndEnabled && invasion.State == InvasionState.Ready && Time.timeScale > 0;
        public bool CanTrain => PreparationAvailable && !changingSlot && !IsTraining && stockpile.isActiveAndEnabled
            && AlliedCount < MaximumAllies && HasCivilian && stockpile.CanPay(settings.WoodCost, settings.FoodCost);
        public bool HasCivilian => population == null || population.CanReserveRecruit;
        public int CivilianCost => population != null ? 1 : 0;
        public bool HasWood => stockpile != null && settings != null && stockpile.Wood >= settings.WoodCost;
        public bool HasFood => stockpile != null && settings != null && stockpile.Food >= settings.FoodCost;
        public int CancellationRefund => IsTraining && payment != null ? payment.Wood : 0;
        public int CancellationFoodRefund => IsTraining && payment != null ? payment.Food : 0;
        public bool CanCancelTraining => PreparationAvailable && !changingSlot && IsTraining && stockpile.CanRefund(payment);

        private void OnEnable()
        {
            if (invasion != null) invasion.Changed += OnContextChanged;
            if (stockpile != null) stockpile.Changed += OnContextChanged;
            if (lordGrowth != null) lordGrowth.Changed += OnContextChanged;
            if (population != null) population.Changed += OnContextChanged;
            if (initialized) OnContextChanged();
        }
        private void OnDisable()
        {
            if (invasion != null) invasion.Changed -= OnContextChanged;
            if (stockpile != null) stockpile.Changed -= OnContextChanged;
            if (lordGrowth != null) lordGrowth.Changed -= OnContextChanged;
            if (population != null) population.Changed -= OnContextChanged;
            if (IsTraining) State = RecruitmentState.Suspended;
            Changed?.Invoke();
        }
        private void Start()
        {
            if (settings == null || stockpile == null || invasion == null || navigation == null
                || soldierPrefab == null || soldierPrefab.gameObject.activeSelf || soldierPrefab.Faction != UnitFaction.Player
                || soldierPrefab.GetComponent<WoodGatherer>() == null || exits == null || exits.Length == 0
                || Array.Exists(exits, e => e == null))
            {
                Debug.LogError("Recruitment requires settings, estate, invasion, navigation, an inactive player soldier and exits.", this);
                enabled = false; return;
            }
            initialized = true; lastCount = AlliedCount; Changed?.Invoke();
        }
        public bool TryTrain()
        {
            if (!CanTrain) return false;
            changingSlot = true;
            try { return stockpile.TryPay(settings.WoodCost, settings.FoodCost, BeginPaidSlot); }
            finally { changingSlot = false; OnContextChanged(); }
        }
        private void BeginPaidSlot(EstatePayment receipt)
        {
            payment = receipt;
            populationReservation = population != null ? population.ReserveRecruit() : null;
            IsTraining = true; RemainingSeconds = settings.TrainingSeconds; nextExitCheck = 0;
            if (population != null) population.NotifyChanged();
        }
        /// <summary>Cancel the pending slot and refund its original payment, only during preparation.</summary>
        public bool TryCancelTraining()
        {
            if (!CanCancelTraining) return false;
            changingSlot = true;
            try { return stockpile.TryRefund(payment, ClearTrainingSlot); }
            finally { changingSlot = false; OnContextChanged(); }
        }
        private void ClearTrainingSlot()
        {
            if (population != null) population.SettleRecruit(populationReservation, false);
            populationReservation = null;
            IsTraining = false; RemainingSeconds = 0; payment = null;
            nextExitCheck = 0; State = RecruitmentState.Idle;
            if (population != null) population.NotifyChanged();
        }
        public RallyPointResult ValidateRallyPoint(Vector2 point)
        {
            if (!PreparationAvailable || !navigation.isActiveAndEnabled) return RallyPointResult.Unavailable;
            float radius = SoldierRadius;
            Rect bounds = navigation.MovementBounds;
            if (!float.IsFinite(point.x) || !float.IsFinite(point.y)
                || point.x < bounds.xMin + radius || point.x > bounds.xMax - radius
                || point.y < bounds.yMin + radius || point.y > bounds.yMax - radius)
                return RallyPointResult.OutsideMap;
            Physics2D.SyncTransforms();
            int count = Physics2D.OverlapCircle(point, radius + .1f, filter, overlaps);
            if (count == overlaps.Length) return RallyPointResult.Blocked;
            // Units share a rally point; navigation assigns separate arrival positions.
            for (int i = 0; i < count; i++)
                if (overlaps[i].GetComponentInParent<CommandableUnit>() == null) return RallyPointResult.Blocked;
            return RallyPointResult.Available;
        }
        public RallyPointResult TrySetRallyPoint(Vector2 point)
        {
            var result = ValidateRallyPoint(point);
            if (result != RallyPointResult.Available) return result;
            if (HasRallyPoint && RallyPoint == point) return result;
            RallyPoint = point; HasRallyPoint = true; Changed?.Invoke();
            return result;
        }
        public bool ClearRallyPoint()
        {
            if (!PreparationAvailable || !HasRallyPoint) return false;
            HasRallyPoint = false; RallyPoint = Vector2.zero; Changed?.Invoke(); return true;
        }
        private float SoldierRadius
        {
            get
            {
                var circle = soldierPrefab.GetComponent<CircleCollider2D>();
                return circle.radius * Mathf.Max(Mathf.Abs(soldierPrefab.transform.localScale.x), Mathf.Abs(soldierPrefab.transform.localScale.y));
            }
        }
        private void OnContextChanged()
        {
            if (IsTraining && !PreparationAvailable) State = RecruitmentState.Suspended;
            Changed?.Invoke();
        }
        private void Update()
        {
            if (!initialized) return;
            if (Time.unscaledTime >= nextRosterCheck)
            {
                nextRosterCheck = Time.unscaledTime + .25f;
                int count = AlliedCount;
                if (lastCount != count) { lastCount = count; Changed?.Invoke(); }
            }
            if (!IsTraining) return;
            if (!PreparationAvailable || (population != null && !population.isActiveAndEnabled))
            { SetState(RecruitmentState.Suspended); return; }
            if (RemainingSeconds > 0)
            {
                RemainingSeconds = Mathf.Max(0, RemainingSeconds - Time.deltaTime);
                SetState(RecruitmentState.Training);
                if (RemainingSeconds > 0) return;
            }
            if (AlliedCount >= MaximumAllies) { SetState(RecruitmentState.AtCapacity); return; }
            if (Time.time < nextExitCheck) return;
            nextExitCheck = Time.time + .5f;
            if (!TryDeploy()) SetState(RecruitmentState.ExitBlocked);
        }
        private bool TryDeploy()
        {
            float radius = SoldierRadius;
            Physics2D.SyncTransforms();
            foreach (var exit in exits)
            {
                if (exit == null || Physics2D.OverlapCircle(exit.position, radius + .1f, filter, overlaps) > 0) continue;
                changingSlot = true;
                try
                {
                    var recruit = Instantiate(soldierPrefab, exit.position, Quaternion.identity, transform);
                    recruit.name = "Soldier " + (++serial);
                    recruit.GetComponent<CommandableUnit>().InitializeNavigation(navigation);
                    recruit.GetComponent<WoodGatherer>().InitializeEstate(stockpile, invasion);
                    recruit.Died += RemoveDeadRecruits;
                    recruits.Add(recruit);
                    recruit.gameObject.SetActive(true);
                    // Issue once at deployment. Later edits affect only future recruits, never player orders.
                    if (HasRallyPoint) recruit.Unit.MoveTo(RallyPoint);
                    if (population != null) population.SettleRecruit(populationReservation, true);
                    invasion.RegisterDefender(recruit);
                    lastCount = AlliedCount;
                    // Roster and storage notifications cannot cancel or replace a deploying slot.
                    stockpile.CompletePayment(payment, ClearTrainingSlot);
                    return true;
                }
                finally { changingSlot = false; Changed?.Invoke(); }
            }
            return false;
        }
        private void RemoveDeadRecruits()
        {
            for (int i = recruits.Count - 1; i >= 0; i--)
            {
                var recruit = recruits[i];
                if (recruit != null && recruit.IsAlive) continue;
                if (recruit != null) { recruit.Died -= RemoveDeadRecruits; Destroy(recruit.gameObject); }
                recruits.RemoveAt(i);
            }
            Changed?.Invoke();
        }
        private void OnDestroy()
        {
            if (population != null) population.SettleRecruit(populationReservation, false);
            if (stockpile != null) stockpile.CompletePayment(payment);
            foreach (var recruit in recruits) if (recruit != null) recruit.Died -= RemoveDeadRecruits;
        }
        private void SetState(RecruitmentState value)
        {
            if (State == value) return;
            State = value; Changed?.Invoke();
        }
    }
}
