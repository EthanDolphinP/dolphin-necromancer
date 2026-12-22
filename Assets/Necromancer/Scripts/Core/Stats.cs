using System;
using System.Collections.Generic;

namespace Necro
{
    [Serializable]
    public struct StatModifier
    {
        public Stat stat;
        public ModType type;
        public double value;

        public StatModifier(Stat stat, ModType type, double value)
        {
            this.stat = stat;
            this.type = type;
            this.value = value;
        }

        public static StatModifier Flat(Stat s, double v) => new StatModifier(s, ModType.Flat, v);
        public static StatModifier Pct(Stat s, double v) => new StatModifier(s, ModType.Percent, v);
        public static StatModifier Mul(Stat s, double v) => new StatModifier(s, ModType.Multiply, v);

        public override string ToString()
        {
            string n = StatSheet.Name(stat);
            switch (type)
            {
                case ModType.Flat: return (value >= 0 ? "+" : "") + Num.F(value) + (StatSheet.IsPercentStat(stat) ? "%" : "") + " " + n;
                case ModType.Percent: return (value >= 0 ? "+" : "") + value.ToString("0") + "% " + n;
                default: return "x" + value.ToString("0.##") + " " + n;
            }
        }
    }

    public class StatSheet
    {
        readonly double[] v = new double[(int)Stat.Count];

        public double this[Stat s]
        {
            get => v[(int)s];
            set => v[(int)s] = value;
        }

        public StatSheet Clone()
        {
            var c = new StatSheet();
            Array.Copy(v, c.v, v.Length);
            return c;
        }

        public static bool IsPercentStat(Stat s) =>
            s == Stat.Armor || s == Stat.Crit || s == Stat.Dodge || s == Stat.Lifesteal || s == Stat.Regen;

        public static string Name(Stat s)
        {
            switch (s)
            {
                case Stat.MaxHP: return "HP";
                case Stat.Attack: return "Attack";
                case Stat.AttackSpeed: return "Atk Speed";
                case Stat.MoveSpeed: return "Move";
                case Stat.Range: return "Range";
                case Stat.Armor: return "Armor";
                case Stat.Crit: return "Crit";
                case Stat.Dodge: return "Dodge";
                case Stat.Lifesteal: return "Lifesteal";
                case Stat.Regen: return "Regen/s";
                default: return s.ToString();
            }
        }

        /// <summary>Applies modifiers in the fixed order: flat adds, then summed percent adds, then multipliers.</summary>
        public void Apply(List<StatModifier> mods)
        {
            foreach (var m in mods) if (m.type == ModType.Flat) this[m.stat] += m.value;
            var pct = new double[(int)Stat.Count];
            foreach (var m in mods) if (m.type == ModType.Percent) pct[(int)m.stat] += m.value;
            for (int i = 0; i < pct.Length; i++) v[i] *= Math.Max(0.05, 1.0 + pct[i] / 100.0);
            foreach (var m in mods) if (m.type == ModType.Multiply) this[m.stat] *= m.value;
        }

        public void Clamp()
        {
            this[Stat.Armor] = Math.Min(80, Math.Max(0, this[Stat.Armor]));
            this[Stat.Dodge] = Math.Min(60, Math.Max(0, this[Stat.Dodge]));
            this[Stat.Crit] = Math.Min(100, Math.Max(0, this[Stat.Crit]));
            this[Stat.Lifesteal] = Math.Min(60, Math.Max(0, this[Stat.Lifesteal]));
            this[Stat.Regen] = Math.Min(10, this[Stat.Regen]);
            this[Stat.AttackSpeed] = Math.Min(6, Math.Max(0.15, this[Stat.AttackSpeed]));
            this[Stat.MoveSpeed] = Math.Min(9, Math.Max(0.4, this[Stat.MoveSpeed]));
            this[Stat.Range] = Math.Min(9, Math.Max(0.6, this[Stat.Range]));
            this[Stat.MaxHP] = Math.Max(1, this[Stat.MaxHP]);
            this[Stat.Attack] = Math.Max(0.1, this[Stat.Attack]);
        }
    }
}
