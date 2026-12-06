using ProjectF.Economy;
using ProjectF.Invasion;
using UnityEngine;

namespace ProjectF.Combat
{
    public sealed class EstateArmory : MonoBehaviour
    {
        [SerializeField] private MilitiaShieldSettings settings;
        [SerializeField] private EstateStockpile stockpile;
        [SerializeField] private PortalInvasion invasion;
        private bool issuing;
        public MilitiaShieldSettings Settings => settings;
        public float ResearchRemaining { get; private set; }
        public int ResearchedBonus { get; private set; }
        public bool PreparationAvailable => isActiveAndEnabled && invasion != null && invasion.isActiveAndEnabled
            && invasion.State == InvasionState.Ready && Time.timeScale > 0;
        public bool CanIssue(UnitCombat soldier) => !issuing && PreparationAvailable
            && soldier != null && soldier.gameObject.scene == gameObject.scene && soldier.CanEquipShield
            && settings != null && stockpile != null && stockpile.isActiveAndEnabled && stockpile.Wood >= settings.WoodCost;

        public bool CanResearch(UnitCombat soldier) => PreparationAvailable && !issuing
            && ResearchRemaining <= 0 && ResearchedBonus == 0 && settings != null && stockpile != null
            && soldier != null && soldier.IsRegularSoldier && soldier.EquippedBy(this)
            && stockpile.CanPay(settings.ResearchWood, settings.ResearchFood);

        public bool TryResearch(UnitCombat soldier)
        {
            if (!CanResearch(soldier)) return false;
            return stockpile.TrySpendResources(settings.ResearchWood, settings.ResearchFood,
                () => ResearchRemaining = settings.ResearchSeconds);
        }

        private void Update()
        {
            if (ResearchRemaining <= 0 || !PreparationAvailable) return;
            ResearchRemaining = Mathf.Max(0, ResearchRemaining - Time.deltaTime);
            if (ResearchRemaining == 0) ResearchedBonus = settings.ResearchBonus;
        }

        public bool TryIssue(UnitCombat soldier)
        {
            if (!CanIssue(soldier)) return false;
            issuing = true;
            try
            {
                int reduction = settings.DamageReduction;
                return stockpile.TrySpendWood(settings.WoodCost, () => soldier.EquipShield(reduction, this));
            }
            finally { issuing = false; }
        }
    }
}
