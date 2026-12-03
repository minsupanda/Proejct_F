using System;
using ProjectF.Construction;
using UnityEngine;

namespace ProjectF.Economy
{
    [DisallowMultipleComponent, RequireComponent(typeof(WallStructure))]
    public sealed class HouseBuilding : MonoBehaviour
    {
        private EstatePopulation population;
        public int Capacity { get; private set; }
        internal void Initialize(EstatePopulation estate, int capacity)
        {
            if (gameObject.activeInHierarchy) throw new InvalidOperationException("Initialize houses before activation.");
            population = estate != null ? estate : throw new ArgumentNullException(nameof(estate));
            Capacity = Mathf.Max(1, capacity);
        }
        private void OnEnable() { if (population != null) population.RegisterHouse(this, Capacity); }
        private void OnDisable() { if (population != null) population.UnregisterHouse(this); }
    }
}
