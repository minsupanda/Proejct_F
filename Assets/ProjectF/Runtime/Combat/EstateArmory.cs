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
        public bool PreparationAvailable => isActiveAndEnabled && invasion != null && invasion.isActiveAndEnabled
            && invasion.State == InvasionState.Ready && Time.timeScale > 0;
        public bool CanIssue(UnitCombat soldier) => !issuing && PreparationAvailable
            && soldier != null && soldier.gameObject.scene == gameObject.scene && soldier.CanEquipShield
            && settings != null && stockpile != null && stockpile.isActiveAndEnabled && stockpile.Wood >= settings.WoodCost;

        public bool TryIssue(UnitCombat soldier)
        {
            if (!CanIssue(soldier)) return false;
            issuing = true;
            try
            {
                int reduction = settings.DamageReduction;
                return stockpile.TrySpendWood(settings.WoodCost, () => soldier.EquipShield(reduction));
            }
            finally { issuing = false; }
        }
    }
}
