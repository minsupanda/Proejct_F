using ProjectF.Construction;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectF.Economy
{
    public sealed class PopulationHUD : MonoBehaviour
    {
        [SerializeField] private EstatePopulation population;
        [SerializeField] private EstateStockpile stockpile;
        [SerializeField] private WallConstruction construction;
        [SerializeField] private WallPlacementController placement;
        [SerializeField] private Text status;
        [SerializeField] private Text buttonLabel;
        [SerializeField] private Button button;
        private bool lastPreparation;
        private int seconds;
        private void OnEnable()
        {
            population.Changed += Refresh; construction.Changed += Refresh; placement.Changed += Refresh;
            button.onClick.AddListener(placement.ToggleHouse); Refresh();
        }
        private void OnDisable()
        {
            population.Changed -= Refresh; construction.Changed -= Refresh; placement.Changed -= Refresh;
            button.onClick.RemoveListener(placement.ToggleHouse);
        }
        private void Update()
        {
            if (lastPreparation != population.PreparationAvailable || seconds != Mathf.CeilToInt(population.RemainingSeconds)) Refresh();
        }
        private void Refresh()
        {
            var settings = population.Settings;
            lastPreparation = population.PreparationAvailable; seconds = Mathf.CeilToInt(population.RemainingSeconds);
            button.interactable = placement.IsPlacingHouse || (construction.CanConstruct && construction.CanAffordHouse && population.isActiveAndEnabled);
            buttonLabel.text = placement.IsPlacingHouse ? "CANCEL HOUSE" : "BUILD HOUSE / " + settings.HouseWoodCost + "W";
            string hint = !lastPreparation ? "Arrivals during preparation"
                : !population.HasHousingSpace ? "Build housing for arrivals"
                : stockpile.Food < settings.ArrivalFood ? "Arrival needs " + settings.ArrivalFood + " food"
                : "Next arrival: " + seconds + "s / " + settings.ArrivalFood + "F";
            status.text = "POPULATION " + population.TotalResidents + " / " + population.HousingCapacity
                + "\nIDLE " + population.AvailableCivilians + " / TRAIN " + population.ReservedCivilians + " / WORK " + population.AssignedWorkers
                + "\nHOUSE +" + settings.ResidentsPerHouse + " CAPACITY\n" + hint;
        }
    }
}
