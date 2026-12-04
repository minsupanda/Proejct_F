using UnityEngine;

namespace ProjectF.Economy
{
    [CreateAssetMenu(menuName = "Project F/Lumber Settings")]
    public sealed class LumberSettings : ScriptableObject
    {
        [SerializeField, Min(1)] private int woodCost = 35;
        [SerializeField, Min(.1f)] private float cycleSeconds = 4;
        [SerializeField, Min(1)] private int woodPerCycle = 5;
        [SerializeField, Min(.1f)] private float gatheringRadius = 6;
        public int WoodCost => Mathf.Clamp(woodCost, 1, 100000);
        public float CycleSeconds => float.IsFinite(cycleSeconds) ? Mathf.Max(.1f, cycleSeconds) : 4;
        public int WoodPerCycle => Mathf.Clamp(woodPerCycle, 1, 100);
        public float GatheringRadius => float.IsFinite(gatheringRadius) ? Mathf.Clamp(gatheringRadius, .1f, 100) : 6;
    }
}
