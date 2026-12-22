using UnityEngine;

namespace Necro
{
    [CreateAssetMenu(menuName = "Necro/Enchant")]
    public class EnchantDef : DefBase
    {
        public Element element;
        public double essenceCost = 5;
    }
}
