using System;
using System.Collections.Generic;

namespace Necro
{
    /// <summary>
    /// The build: a saved list of ingredient ids plus the soul's growth. This is what gets fused,
    /// transmigrated and stored in the Phylactery. It never holds runtime combat state.
    /// </summary>
    [Serializable]
    public class UndeadRecipe
    {
        public int uid;
        public string name;
        public string speciesId = "human";
        public string typeId = "skeleton";
        public CorpseGrade grade = CorpseGrade.Fresh;
        public double vigor = 1;              // how strong the body was from its depth
        public List<string> grafts = new List<string>();
        public List<string> runes = new List<string>();
        public List<string> enchants = new List<string>();
        public List<string> quirks = new List<string>();     // personality + mutations
        public List<string> boons = new List<string>();      // ascension picks
        public int soulLevel;
        public double essenceInvested;
        public int kills;
        public int hungerStacks;
        public int pendingAscensions;
        public int ruleSlots = 2;
        public List<Rule> doctrine = new List<Rule> { Rule.ProtectNecromancer, Rule.AttackNearest };
        public bool fromPhylactery;
        public int runsSurvived;

        public SpeciesDef Species => ContentLibrary.GetSpecies(speciesId);
        public UndeadTypeDef Type => ContentLibrary.GetType(typeId);
        public int AscensionTier => soulLevel / 25;
        public string Title => Type.TitleFor(AscensionTier);
        public string Describe => grade + " " + Species.Name + " " + Title;

        public UndeadRecipe Clone()
        {
            var json = UnityEngine.JsonUtility.ToJson(this);
            return UnityEngine.JsonUtility.FromJson<UndeadRecipe>(json);
        }

        public int TotalRuleSlots()
        {
            int n = ruleSlots;
            var run = GameManager.I != null ? GameManager.I.run : null;
            if (run != null && (run.school == School.Bonecaller || run.school == School.Warlord) && typeId != ContentLibrary.LivingType) n++;
            foreach (var b in boons)
            {
                var q = ContentLibrary.GetQuirk(b);
                if (q != null) n += q.extraRuleSlots;
            }
            return Math.Min(n, 8);
        }

        public bool HasQuirk(string id) => quirks.Contains(id);
    }

    [Serializable]
    public class Corpse
    {
        public string speciesId;
        public CorpseGrade grade;
        public double vigor = 1;
        public int floor = 1;
        public UndeadRecipe remains; // set when this is a fallen minion's body

        public SpeciesDef Species => ContentLibrary.GetSpecies(speciesId);
        public string Label => remains != null ? "Remains of " + remains.name : grade + " " + Species.Name;
        public int Weight => Species.CartWeight;
    }
}
