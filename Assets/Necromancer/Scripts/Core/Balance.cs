using System;

namespace Necro
{
    /// <summary>
    /// Every scaling curve in one place, so tuning run length is a matter of editing numbers here.
    /// The rule of thumb from the design doc: enemies and rewards grow exponentially with depth,
    /// soul costs grow exponentially with level, so a minion can always grow but must be fed.
    /// </summary>
    public static class Balance
    {
        // --- Depth ---
        public const double EnemyGrowth = 1.13;     // enemy power per floor
        public const double CorpseVigorGrowth = 1.11; // deeper bodies are intrinsically stronger
        public const double RewardGrowth = 1.15;    // essence / materials per floor, slightly ahead of enemies

        public static double EnemyPower(int floor, double dread) =>
            Math.Pow(EnemyGrowth, floor - 1) * (1.0 + dread / 200.0) * EarlyEase(floor);

        /// <summary>Softens the first floors while the legion is tiny: x0.65, x0.75, x0.85, x0.95, then x1.</summary>
        public static double EarlyEase(int floor) => Math.Min(1.0, 0.55 + 0.1 * floor);

        /// <summary>Boss HP and Attack multipliers ramp up with depth so the first bosses are beatable.</summary>
        public static double BossHpMult(int floor) => Math.Min(10.0, 3.0 + floor * 0.25);
        public static double BossAtkMult(int floor) => Math.Min(2.2, 1.2 + floor * 0.03);

        public static double CorpseVigor(int floor) => Math.Pow(CorpseVigorGrowth, floor - 1);

        public static double RewardScale(int floor) => Math.Pow(RewardGrowth, floor - 1);

        public static int EnemyCount(int floor) => Math.Min(26, 2 + (int)Math.Round(floor * 0.7));

        // --- Soul level (uncapped) ---
        public const double SoulCostBase = 6;
        public const double SoulCostGrowth = 1.10;
        public const double SoulPowerGrowth = 1.05;

        /// <summary>Essence needed to go from level L to L+1.</summary>
        public static double SoulCost(int level) => SoulCostBase * Math.Pow(SoulCostGrowth, level);

        /// <summary>Multiplier on HP and Attack from soul level. Never caps.</summary>
        public static double SoulPower(int level) => Math.Pow(SoulPowerGrowth, level) * (1.0 + 0.01 * level);

        // --- Corpse grades ---
        public static double GradeMult(CorpseGrade g)
        {
            switch (g)
            {
                case CorpseGrade.Rotten: return 0.8;
                case CorpseGrade.Fresh: return 1.0;
                case CorpseGrade.Pristine: return 1.25;
                case CorpseGrade.Heroic: return 1.6;
                default: return 2.2;
            }
        }

        public static int GradeWildSockets(CorpseGrade g) => Math.Max(0, (int)g - 1);
        public static int GradeStability(CorpseGrade g) => Math.Max(0, (int)g - 1);

        public static CorpseGrade RollGrade(Random rng, int floor, double dread, CorpseGrade min)
        {
            double f = floor + dread / 10.0;
            double[] w =
            {
                50 * Math.Pow(0.93, f),
                35,
                12 * Math.Pow(1.03, f),
                2.5 * Math.Pow(1.06, f),
                0.5 * Math.Pow(1.08, f),
            };
            for (int i = 0; i < (int)min; i++) w[i] = 0;
            double total = 0;
            foreach (var x in w) total += x;
            double r = rng.NextDouble() * total;
            for (int i = 0; i < w.Length; i++)
            {
                r -= w[i];
                if (r <= 0) return (CorpseGrade)i;
            }
            return CorpseGrade.Mythic;
        }

        // --- Necromancer ---
        // HP and bolt grow 30% per level while cost grows 40%: roughly keeps pace with materials (x1.15 per floor).
        public static double NecroHP(int vitality) => 140 * Math.Pow(1.3, vitality);
        public static double NecroBolt(int spell) => 9 * Math.Pow(1.3, spell);
        public static double NecroUpgradeCost(int level) => 12 * Math.Pow(1.4, level);
        public static double CartUpgradeCost(int level) => 25 * Math.Pow(1.7, level);

        // --- Command ---
        public const double BaseCommand = 5;

        /// <summary>Chance that any one doctrine rule check is ignored, by load ratio (load / command).</summary>
        public static double RuleFailChance(double ratio) => Math.Max(0, Math.Min(0.85, (ratio - 1.0) * 0.6));

        // --- Dread ---
        public const double DreadPerSecond = 0.25;
        public const double DreadDecayPerFloor = 0.55; // multiply on descend
    }
}
