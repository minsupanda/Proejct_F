using System;
using ProjectF.Construction;
using UnityEngine;

namespace ProjectF.Economy
{
    public enum ProductionKind { Farm, Lumber }
    [DisallowMultipleComponent, RequireComponent(typeof(WallStructure))]
    public sealed class ProductionWorkplace : MonoBehaviour
    {
        [SerializeField] private ProductionKind kind;
        private EstateLabor labor;
        private WallStructure structure;
        private WorkerReservation worker;
        private bool changing;
        public ProductionKind Kind => kind;
        public int HarvestBonus => labor != null ? labor.HarvestBonus : 0;
        public bool HasWorker => worker != null && worker.Pending;
        public bool IsStaffed => HasWorker && isActiveAndEnabled && labor != null && labor.isActiveAndEnabled
            && labor.Population != null && labor.Population.isActiveAndEnabled;
        internal void Initialize(EstateLabor estate)
        {
            if (gameObject.activeInHierarchy) throw new InvalidOperationException("Initialize workplaces before activation.");
            labor = estate != null ? estate : throw new ArgumentNullException(nameof(estate));
        }
        private void Awake() => structure = GetComponent<WallStructure>();
        private void OnEnable()
        {
            if (labor == null) { Debug.LogError("Production workplace requires estate labor.", this); enabled = false; return; }
            labor.Register(this);
        }
        private void OnDisable()
        {
            if (labor != null) labor.Unregister(this);
            bool hadWorker = HasWorker;
            Release();
            if (!hadWorker && labor != null) labor.NotifyChanged();
        }
        public bool TryAssign()
        {
            if (changing || HasWorker || !isActiveAndEnabled || structure == null || structure.Health <= 0
                || labor == null || !labor.CanManage) return false;
            changing = true;
            try
            {
                worker = labor.Population.ReserveWorker();
                if (worker == null) return false;
                labor.Population.NotifyChanged(); return true;
            }
            finally { changing = false; }
        }
        public bool TryRelease()
        {
            if (changing || !HasWorker || labor == null || !labor.CanManage) return false;
            changing = true;
            try { Release(); return true; }
            finally { changing = false; }
        }
        private void Release()
        {
            if (!HasWorker) return;
            var population = worker.Owner;
            if (population != null) population.ReleaseWorker(worker);
            worker = null;
            if (population != null) population.NotifyChanged();
        }
    }
}
