using UnityEngine;

namespace ProjectF.Combat
{
    [CreateAssetMenu(menuName = "Project F/Militia Shield Settings")]
    public sealed class MilitiaShieldSettings : ScriptableObject
    {
        [SerializeField, Min(1)] private int woodCost = 10;
        [SerializeField, Min(1)] private int damageReduction = 2;
        [Header("Estate shield research")]
        [SerializeField, Min(1)] private int researchWood = 20;
        [SerializeField, Min(1)] private int researchFood = 8;
        [SerializeField, Min(1)] private float researchSeconds = 12f;
        [SerializeField, Min(1)] private int researchBonus = 1;
        public int ResearchWood => Mathf.Clamp(researchWood, 1, 100000);
        public int ResearchFood => Mathf.Clamp(researchFood, 1, 100000);
        public float ResearchSeconds => Mathf.Max(1f, researchSeconds);
        public int ResearchBonus => Mathf.Clamp(researchBonus, 1, 100);
        public int WoodCost => Mathf.Clamp(woodCost, 1, 100000);
        public int DamageReduction => Mathf.Clamp(damageReduction, 1, 100);
    }
}
