using UnityEngine;

namespace Necro
{
    [CreateAssetMenu(menuName = "Necro/Rune")]
    public class RuneDef : DefBase
    {
        [Range(1, 3)] public int rarity = 1;
    }
}
