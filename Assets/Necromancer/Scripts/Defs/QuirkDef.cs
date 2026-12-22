using UnityEngine;

namespace Necro
{
    [CreateAssetMenu(menuName = "Necro/Quirk")]
    public class QuirkDef : DefBase
    {
        [Tooltip("Mutations come from going over the Stability budget instead of being rolled at creation.")]
        public bool isMutation;
        public bool isPositive = true;
        [Tooltip("Ascension boons are offered every 25 Soul Levels.")]
        public bool isBoon;
        public int extraWildSockets;
        public int extraStability;
        public int extraRuleSlots;
    }
}
