using UnityEngine;

namespace Necro
{
    [CreateAssetMenu(menuName = "Necro/Undead Type")]
    public class UndeadTypeDef : DefBase
    {
        public double costBone = 10, costFlesh = 0, costIchor = 0, costEssence = 0;
        public int stabilityBonus;
        public float sizeMult = 1f;
        public bool startUnlocked;
        [Tooltip("Not offered at the workbench (used for living enemies).")]
        public bool hidden;
        [Tooltip("Names at Ascension tiers 1, 2, 3...; past the list it becomes 'Ascended N'.")]
        public string[] evolutionNames = new string[0];

        public string TitleFor(int tier)
        {
            if (tier <= 0) return Name;
            if (tier - 1 < evolutionNames.Length) return evolutionNames[tier - 1];
            return "Ascended " + tier + " " + (evolutionNames.Length > 0 ? evolutionNames[evolutionNames.Length - 1] : Name);
        }
    }
}
