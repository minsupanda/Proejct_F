using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectF.Economy
{
    /// <summary>Stable registration order provides predictable assignment without per-frame scene searches.</summary>
    public sealed class EstateLabor : MonoBehaviour
    {
        [SerializeField] private EstatePopulation population;
        [SerializeField] private ProjectF.Combat.LordGrowth lordGrowth;
        public int HarvestBonus => lordGrowth != null ? lordGrowth.HarvestBonus : 0;
        private readonly List<ProductionWorkplace> workplaces = new List<ProductionWorkplace>();
        public event Action Changed;
        public EstatePopulation Population => population;
        public bool CanManage => isActiveAndEnabled && population != null && population.PreparationAvailable;
        public int WorkplaceCount => workplaces.Count;
        public int StaffedCount
        {
            get { int count = 0; foreach (var workplace in workplaces) if (workplace != null && workplace.HasWorker) count++; return count; }
        }
        public bool CanAssign => CanAssignTo(null);
        public bool CanRelease => CanReleaseFrom(null);
        public bool CanAssignTo(ProductionKind? kind) =>
            CanManage && population.AvailableCivilians > 0 && FindVacancy(kind) != null;
        public bool CanReleaseFrom(ProductionKind? kind) => CanManage && FindStaffed(kind) != null;
        public int Count(ProductionKind kind, bool staffedOnly = false)
        {
            int count = 0;
            foreach (var workplace in workplaces)
                if (workplace != null && workplace.Kind == kind && (!staffedOnly || workplace.HasWorker)) count++;
            return count;
        }
        private void Awake()
        {
            if (population != null) return;
            Debug.LogError("Labor requires an estate population reference.", this); enabled = false;
        }
        private void OnEnable()
        {
            if (population != null) population.Changed += NotifyChanged;
            if (lordGrowth != null) lordGrowth.Changed += NotifyChanged;
        }
        private void OnDisable()
        {
            if (population != null) population.Changed -= NotifyChanged;
            if (lordGrowth != null) lordGrowth.Changed -= NotifyChanged;
        }
        internal void Register(ProductionWorkplace workplace)
        {
            if (workplaces.Contains(workplace)) return;
            workplaces.Add(workplace);
            if (!workplace.TryAssign()) NotifyChanged();
        }
        internal void Unregister(ProductionWorkplace workplace) => workplaces.Remove(workplace);
        public bool TryAssignNext() => TryAssignNext(null);
        public bool TryAssignNext(ProductionKind? kind)
        {
            if (!CanManage || population.AvailableCivilians == 0) return false;
            var site = FindVacancy(kind);
            return site != null && site.TryAssign();
        }
        private ProductionWorkplace FindVacancy(ProductionKind? kind)
        {
            foreach (var workplace in workplaces)
                if (Matches(workplace, kind) && !workplace.HasWorker) return workplace;
            return null;
        }
        public bool TryReleaseLast() => TryReleaseLast(null);
        public bool TryReleaseLast(ProductionKind? kind)
        {
            if (!CanManage) return false;
            var site = FindStaffed(kind);
            return site != null && site.TryRelease();
        }
        private ProductionWorkplace FindStaffed(ProductionKind? kind)
        {
            for (int i = workplaces.Count - 1; i >= 0; i--)
                if (Matches(workplaces[i], kind) && workplaces[i].HasWorker) return workplaces[i];
            return null;
        }
        private static bool Matches(ProductionWorkplace site, ProductionKind? kind) =>
            site != null && (!kind.HasValue || site.Kind == kind.Value);
        internal void NotifyChanged() => Changed?.Invoke();
    }
}
