using System;
using ProjectF.Construction;
using ProjectF.Invasion;
using UnityEngine;

namespace ProjectF.Economy
{
    /// <summary>Shares finite scene deposits with manual gatherers; staffing owns no resource balance.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(WallStructure), typeof(ProductionWorkplace))]
    public sealed class LumberProduction : MonoBehaviour
    {
        private LumberSettings settings;
        private EstateStockpile stockpile;
        private PortalInvasion invasion;
        private WoodResourceNode[] sources;
        private WallStructure structure;
        private ProductionWorkplace workplace;
        private float nextSearch;
        private bool harvesting;
        public LumberSettings Settings => settings;
        public WoodResourceNode Target { get; private set; }
        public float RemainingSeconds { get; private set; }
        public bool CanProduce => isActiveAndEnabled && settings != null && structure != null && structure.IsAlive
            && workplace != null && workplace.IsStaffed && stockpile != null && stockpile.isActiveAndEnabled
            && invasion != null && invasion.isActiveAndEnabled && invasion.State == InvasionState.Ready && Time.timeScale > 0;

        internal void Initialize(EstateStockpile estate, PortalInvasion portal, LumberSettings configuration, WoodResourceNode[] trees)
        {
            if (gameObject.activeInHierarchy) throw new InvalidOperationException("Initialize lumber camps before activation.");
            stockpile = estate != null ? estate : throw new ArgumentNullException(nameof(estate));
            invasion = portal != null ? portal : throw new ArgumentNullException(nameof(portal));
            settings = configuration != null ? configuration : throw new ArgumentNullException(nameof(configuration));
            sources = trees ?? throw new ArgumentNullException(nameof(trees));
            RemainingSeconds = settings.CycleSeconds;
        }
        private void Awake()
        {
            structure = GetComponent<WallStructure>();
            workplace = GetComponent<ProductionWorkplace>();
        }
        private void Update()
        {
            if (!CanProduce || harvesting) return;
            Vector2 position = transform.position;
            if (!InRange(Target, position, settings.GatheringRadius))
            {
                Target = null;
                if (Time.time < nextSearch) return;
                nextSearch = Time.time + .5f;
                Target = FindSource(sources, position, settings.GatheringRadius);
                if (Target == null) return;
            }
            int amount = Mathf.Min(settings.WoodPerCycle + workplace.HarvestBonus, Target.Remaining);
            if (!stockpile.CanAddWood(amount)) return;
            RemainingSeconds = Mathf.Max(0, RemainingSeconds - Time.deltaTime);
            if (RemainingSeconds > 0) return;
            harvesting = true;
            try
            {
                // Observers see a committed cycle and the deposit's deducted balance together.
                RemainingSeconds = settings.CycleSeconds;
                if (Target.TransferWood(stockpile, amount) == 0) RemainingSeconds = 0;
            }
            finally { harvesting = false; }
        }
        private static bool InRange(WoodResourceNode node, Vector2 position, float radius)
            => node != null && node.IsAvailable && (node.ClosestPoint(position) - position).sqrMagnitude <= radius * radius;

        internal static WoodResourceNode FindSource(WoodResourceNode[] trees, Vector2 position, float radius)
        {
            if (trees == null) return null;
            WoodResourceNode nearest = null;
            float bestDistance = radius * radius;
            foreach (var tree in trees)
            {
                if (tree == null || !tree.IsAvailable) continue;
                float distance = (tree.ClosestPoint(position) - position).sqrMagnitude;
                if (distance > bestDistance || (nearest != null && distance == bestDistance)) continue;
                nearest = tree; bestDistance = distance;
            }
            return nearest;
        }
    }
}
