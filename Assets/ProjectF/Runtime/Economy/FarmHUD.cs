using ProjectF.Construction;
using UnityEngine;

namespace ProjectF.Economy
{
    public sealed class FarmHUD : MonoBehaviour
    {
        [SerializeField] private EstateStockpile stockpile;
        [SerializeField] private WallConstruction construction;
        [SerializeField] private WallPlacementController placement;
        [SerializeField] private EstateLabor labor;
        [SerializeField] private UnityEngine.UI.Text status;
        [SerializeField] private UnityEngine.UI.Text buttonLabel;
        [SerializeField] private UnityEngine.UI.Button button;
        private bool lastCanConstruct;
        private void OnEnable()
        {
            stockpile.Changed += Refresh;
            construction.Changed += Refresh;
            placement.Changed += Refresh;
            if (labor != null) labor.Changed += Refresh;
            button.onClick.AddListener(placement.ToggleFarm);
            Refresh();
        }
        private void OnDisable()
        {
            stockpile.Changed -= Refresh;
            construction.Changed -= Refresh;
            placement.Changed -= Refresh;
            if (labor != null) labor.Changed -= Refresh;
            button.onClick.RemoveListener(placement.ToggleFarm);
        }
        private void Update() { if (lastCanConstruct != construction.CanConstruct) Refresh(); }
        private void Refresh()
        {
            lastCanConstruct = construction.CanConstruct;
            var settings = construction.FarmSettings;
            int foodPerHarvest = settings.FoodPerHarvest + (labor != null ? labor.HarvestBonus : 0);
            button.interactable = placement.IsPlacingFarm || (lastCanConstruct && construction.CanAffordFarm);
            buttonLabel.text = placement.IsPlacingFarm ? "CANCEL FARM" : "BUILD FARM";
            string hint = !lastCanConstruct ? "Harvest during preparation"
                : !stockpile.CanAddFood(foodPerHarvest) ? "Storage full / harvest held"
                : "Build farms to produce food";
            if (stockpile.ReservedFoodCapacity > 0)
                hint = "Refund space held: " + stockpile.ReservedFoodCapacity;
            else if (labor != null && labor.Count(ProductionKind.Farm, true) < labor.Count(ProductionKind.Farm))
                hint = "Needs staff / WORKERS tab";
            status.text = "FOOD " + stockpile.Food + " / " + stockpile.FoodCapacity
                + "\nFARM " + settings.WoodCost + " WOOD / +" + foodPerHarvest + " FOOD / " + settings.HarvestSeconds.ToString("0.#") + "s"
                + "\n" + hint;
        }
    }
}
