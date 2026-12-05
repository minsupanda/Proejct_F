using ProjectF.Construction;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectF.Economy
{
    public sealed class LumberHUD : MonoBehaviour
    {
        [SerializeField] private WallConstruction construction;
        [SerializeField] private WallPlacementController placement;
        [SerializeField] private EstateLabor labor;
        [SerializeField] private Text status;
        [SerializeField] private Text buttonLabel;
        [SerializeField] private Button button;
        private bool lastCanConstruct;
        private void OnEnable()
        {
            construction.ForestChanged += Refresh; construction.Changed += Refresh;
            placement.Changed += Refresh; labor.Changed += Refresh;
            button.onClick.AddListener(placement.ToggleLumber); Refresh();
        }
        private void OnDisable()
        {
            construction.ForestChanged -= Refresh; construction.Changed -= Refresh;
            placement.Changed -= Refresh; labor.Changed -= Refresh;
            button.onClick.RemoveListener(placement.ToggleLumber);
        }
        private void Update() { if (lastCanConstruct != construction.CanConstruct) Refresh(); }
        private void Refresh()
        {
            lastCanConstruct = construction.CanConstruct;
            var settings = construction.LumberSettings;
            button.interactable = placement.IsPlacingLumber || (lastCanConstruct && construction.CanAffordLumber);
            buttonLabel.text = placement.IsPlacingLumber ? "CANCEL LUMBER" : "BUILD LUMBER CAMP";
            int staffed = labor.Count(ProductionKind.Lumber, true), total = labor.Count(ProductionKind.Lumber);
            string hint = !lastCanConstruct ? "Work during preparation"
                : staffed < total ? "Needs staff / WORKERS tab"
                : "Needs trees within " + settings.GatheringRadius.ToString("0.#") + " units";
            status.text = "LUMBER " + settings.WoodCost + "W / +" + (settings.WoodPerCycle + labor.HarvestBonus) + "W / " + settings.CycleSeconds.ToString("0.#") + "s"
                + "\nSTAFF " + staffed + " / " + total + " / MAP WOOD " + construction.RemainingForestWood
                + "\n" + hint;
        }
    }
}
