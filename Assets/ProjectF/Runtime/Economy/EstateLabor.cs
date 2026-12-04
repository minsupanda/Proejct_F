using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectF.Economy
{
    /// <summary>Stable registration order provides predictable assignment without per-frame scene searches.</summary>
    public sealed class EstateLabor : MonoBehaviour
    {
        [SerializeField] private EstatePopulation population;
        private readonly List<ProductionWorkplace> workplaces = new List<ProductionWorkplace>();
        public event Action Changed;
        public EstatePopulation Population => population;
        public bool CanManage => isActiveAndEnabled && population != null && population.PreparationAvailable;
        public int WorkplaceCount => workplaces.Count;
        public int StaffedCount
        {
            get { int count = 0; foreach (var workplace in workplaces) if (workplace != null && workplace.HasWorker) count++; return count; }
        }
        public bool CanAssign => CanManage && population.AvailableCivilians > 0 && StaffedCount < WorkplaceCount;
        public bool CanRelease => CanManage && StaffedCount > 0;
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
        private void OnEnable() { if (population != null) population.Changed += NotifyChanged; }
        private void OnDisable() { if (population != null) population.Changed -= NotifyChanged; }
        internal void Register(ProductionWorkplace workplace)
        {
            if (workplaces.Contains(workplace)) return;
            workplaces.Add(workplace);
            if (!workplace.TryAssign()) NotifyChanged();
        }
        internal void Unregister(ProductionWorkplace workplace) => workplaces.Remove(workplace);
        public bool TryAssignNext()
        {
            if (!CanAssign) return false;
            foreach (var workplace in workplaces)
                if (workplace != null && !workplace.HasWorker) return workplace.TryAssign();
            return false;
        }
        public bool TryReleaseLast()
        {
            if (!CanRelease) return false;
            for (int i = workplaces.Count - 1; i >= 0; i--)
                if (workplaces[i] != null && workplaces[i].HasWorker) return workplaces[i].TryRelease();
            return false;
        }
        internal void NotifyChanged() => Changed?.Invoke();
    }
}
