using ProjectF.Input;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectF.Combat
{
    /// <summary>The selection controller owns selection. Read it again at click time.</summary>
    public sealed class ShieldHUD : MonoBehaviour
    {
        [SerializeField] private UnitCommandController commands;
        [SerializeField] private EstateArmory armory;
        [SerializeField] private Button button;
        [SerializeField] private Text caption;
        private UnitCombat shown;
        private bool lastCanAct;
        private int lastSeconds;
        private int lastArmor = -1;
        private float nextRefresh;

        private void OnEnable()
        {
            button.onClick.AddListener(Issue);
            Refresh(true);
        }
        private void OnDisable() => button.onClick.RemoveListener(Issue);
        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .1f;
            Refresh(false);
        }
        private UnitCombat SelectedSoldier()
        {
            if (!commands.isActiveAndEnabled || commands.Selected.Count != 1) return null;
            var unit = commands.Selected[0];
            if (unit == null || !unit.TryGetComponent<UnitCombat>(out var soldier)) return null;
            return soldier.IsRegularSoldier ? soldier : null;
        }
        private void Issue()
        {
            var soldier = SelectedSoldier();
            if (soldier != null && soldier == shown)
            {
                if (lastArmor > 0) armory.TryResearch(soldier);
                else armory.TryIssue(soldier);
            }
            Refresh(true);
        }
        private void Refresh(bool force)
        {
            var soldier = SelectedSoldier();
            int armor = soldier != null ? soldier.ShieldReduction : 0;
            bool canAct = armor > 0 ? armory.CanResearch(soldier) : armory.CanIssue(soldier);
            int seconds = Mathf.CeilToInt(armory.ResearchRemaining);
            if (!force && ReferenceEquals(shown, soldier) && lastCanAct == canAct && lastArmor == armor && lastSeconds == seconds) return;
            shown = soldier;
            lastCanAct = canAct;
            lastSeconds = seconds;
            lastArmor = armor;
            button.gameObject.SetActive(soldier != null);
            if (soldier == null) return;
            button.interactable = canAct;
            if (armor == 0)
            {
                caption.text = "ISSUE SHIELD / " + armory.Settings.WoodCost + " WOOD";
                return;
            }
            string title = "SHIELD / BLOCK " + armor;
            if (armory.ResearchedBonus > 0) caption.text = title + "\nRESEARCH COMPLETE";
            else if (seconds > 0) caption.text = title + "\nRESEARCH / " + seconds + "s";
            else caption.text = title + "\nRESEARCH " + armory.Settings.ResearchWood + "W + " + armory.Settings.ResearchFood + "F";
        }
    }
}
