using UnityEngine;

namespace ProjectF.Combat
{
    [CreateAssetMenu(menuName = "Project F/Militia Shield Settings")]
    public sealed class MilitiaShieldSettings : ScriptableObject
    {
        [SerializeField, Min(1)] private int woodCost = 10;
        [SerializeField, Min(1)] private int damageReduction = 2;
        public int WoodCost => Mathf.Clamp(woodCost, 1, 100000);
        public int DamageReduction => Mathf.Clamp(damageReduction, 1, 100);
    }
}
