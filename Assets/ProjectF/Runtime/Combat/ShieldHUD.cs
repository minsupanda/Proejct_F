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
        private bool lastCanIssue;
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
            armory.TryIssue(SelectedSoldier());
            Refresh(true);
        }
        private void Refresh(bool force)
        {
            var soldier = SelectedSoldier();
            bool canIssue = armory.CanIssue(soldier);
            int armor = soldier != null ? soldier.ShieldReduction : 0;
            if (!force && ReferenceEquals(shown, soldier) && lastCanIssue == canIssue && lastArmor == armor) return;
            shown = soldier;
            lastCanIssue = canIssue;
            lastArmor = armor;
            button.gameObject.SetActive(soldier != null);
            if (soldier == null) return;
            button.interactable = canIssue;
            caption.text = armor > 0 ? "SHIELD / BLOCK " + armor
                : "ISSUE SHIELD / " + armory.Settings.WoodCost + " WOOD";
        }
    }
}
