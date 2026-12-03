using UnityEngine;

namespace ProjectF.Economy
{
    [CreateAssetMenu(menuName = "Project F/Population Settings")]
    public sealed class PopulationSettings : ScriptableObject
    {
        [SerializeField, Min(0)] private int startingCivilians = 8;
        [SerializeField, Min(0)] private int baseHousing = 12;
        [SerializeField, Min(.1f)] private float arrivalSeconds = 20;
        [SerializeField, Min(0)] private int arrivalFood = 2;
        [SerializeField, Min(1)] private int houseWoodCost = 35;
        [SerializeField, Min(1)] private int residentsPerHouse = 4;
        public int StartingCivilians => Mathf.Clamp(startingCivilians, 0, 100000);
        public int BaseHousing => Mathf.Clamp(baseHousing, 0, 100000);
        public float ArrivalSeconds => float.IsFinite(arrivalSeconds) ? Mathf.Max(.1f, arrivalSeconds) : 20;
        public int ArrivalFood => Mathf.Clamp(arrivalFood, 0, 100000);
        public int HouseWoodCost => Mathf.Clamp(houseWoodCost, 1, 100000);
        public int ResidentsPerHouse => Mathf.Clamp(residentsPerHouse, 1, 100000);
    }
}
