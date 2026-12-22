using System;
using System.Collections.Generic;

namespace Necro
{
    public class Resolved
    {
        public StatSheet stats = new StatSheet();
        public Tag tags;
        public Dictionary<Tag, int> tagCounts = new Dictionary<Tag, int>();
        public Dictionary<Ability, int> abilities = new Dictionary<Ability, int>();
        public List<Synergy> synergies = new List<Synergy>();
        public int stabilityUsed;
        public int stabilityMax;
        public float size = 1f;
        public bool ranged;
        public double commandLoad;

        public bool Has(Ability a) => abilities.ContainsKey(a);
        public int Count(Ability a) => abilities.TryGetValue(a, out var n) ? n : 0;
        public bool HasTag(Tag t) => (tags & t) != 0;
        public double Power => stats[Stat.Attack] * stats[Stat.AttackSpeed] * Math.Sqrt(stats[Stat.MaxHP]);
    }

    /// <summary>One place that turns a recipe into numbers. Every layer adds modifiers; order is fixed.</summary>
    public static class StatResolver
    {
        static readonly Tag[] AllTags = (Tag[])Enum.GetValues(typeof(Tag));

        public static Resolved Resolve(UndeadRecipe r)
        {
            var res = new Resolved();
            var sp = r.Species;
            var ty = r.Type;
            var parts = new List<DefBase> { sp, ty };
            foreach (var id in r.grafts) { var g = ContentLibrary.GetGraft(id); if (g != null) parts.Add(g); }
            foreach (var id in r.runes) { var x = ContentLibrary.GetRune(id); if (x != null) parts.Add(x); }
            foreach (var id in r.enchants) { var x = ContentLibrary.GetEnchant(id); if (x != null) parts.Add(x); }
            foreach (var id in r.quirks) { var x = ContentLibrary.GetQuirk(id); if (x != null) parts.Add(x); }
            foreach (var id in r.boons) { var x = ContentLibrary.GetQuirk(id); if (x != null) parts.Add(x); }

            // Base stats from the body
            var s = res.stats;
            double body = Balance.GradeMult(r.grade) * r.vigor;
            s[Stat.MaxHP] = sp.hp * body;
            s[Stat.Attack] = sp.attack * body;
            s[Stat.AttackSpeed] = sp.attackSpeed;
            s[Stat.MoveSpeed] = sp.moveSpeed;
            s[Stat.Range] = sp.range;
            s[Stat.Armor] = sp.armor;
            res.ranged = sp.ranged;

            // Tags and abilities
            foreach (var p in parts)
            {
                res.tags |= p.tags;
                foreach (var t in AllTags)
                {
                    if (t == Tag.None) continue;
                    if ((p.tags & t) != 0) res.tagCounts[t] = (res.tagCounts.TryGetValue(t, out var n) ? n : 0) + 1;
                }
                foreach (var a in p.abilities) AddAbility(res, a);
            }

            // Synergies read the tag counts
            var mods = new List<StatModifier>();
            foreach (var p in parts) mods.AddRange(p.modifiers);
            foreach (var syn in ContentLibrary.Synergies)
            {
                if (!syn.test(res.tagCounts)) continue;
                res.synergies.Add(syn);
                mods.AddRange(syn.mods);
                foreach (var a in syn.abilities) AddAbility(res, a);
            }

            s.Apply(mods);

            // Unbounded growth: soul level and Hunger scale the core stats
            double soul = Balance.SoulPower(r.soulLevel);
            double hunger = 1.0 + 0.01 * r.hungerStacks;
            s[Stat.MaxHP] *= soul * hunger;
            s[Stat.Attack] *= soul * hunger;
            if (res.Has(Ability.Ranged)) res.ranged = true;
            if (res.ranged) s[Stat.Range] = Math.Max(s[Stat.Range], 3.0);
            s.Clamp();

            res.stabilityUsed = StabilityUsed(r);
            res.stabilityMax = StabilityMax(r);
            res.size = sp.size * ty.sizeMult;
            res.commandLoad = sp.commandLoad * (ty.sizeMult > 1.1f ? 1.5 : 1.0) + r.soulLevel / 25.0;
            if (res.Has(Ability.Leadership)) res.commandLoad = Math.Max(0, res.commandLoad - 1);
            return res;
        }

        static void AddAbility(Resolved res, Ability a)
        {
            if (a == Ability.None) return;
            res.abilities[a] = (res.abilities.TryGetValue(a, out var n) ? n : 0) + 1;
        }

        public static int StabilityUsed(UndeadRecipe r)
        {
            int used = 0;
            foreach (var id in r.grafts) used += ContentLibrary.GetGraft(id)?.stabilityCost ?? 0;
            foreach (var id in r.runes) used += ContentLibrary.GetRune(id)?.stabilityCost ?? 0;
            foreach (var id in r.enchants) used += ContentLibrary.GetEnchant(id)?.stabilityCost ?? 0;
            return used;
        }

        /// <summary>Budget grows slowly with soul level, so even a goblin's slot count is never truly fixed.</summary>
        public static int StabilityMax(UndeadRecipe r)
        {
            int max = r.Species.stability + r.Type.stabilityBonus + Balance.GradeStability(r.grade) + r.soulLevel / 10;
            foreach (var b in r.boons) max += ContentLibrary.GetQuirk(b)?.extraStability ?? 0;
            if (GameManager.I != null && GameManager.I.run != null && GameManager.I.run.school == School.Fleshweaver) max += 2;
            return max;
        }

        public static int SocketCapacity(UndeadRecipe r, Socket s)
        {
            if (s != Socket.Wild) return r.Species.SocketCount(s);
            int wild = Balance.GradeWildSockets(r.grade);
            foreach (var b in r.boons) wild += ContentLibrary.GetQuirk(b)?.extraWildSockets ?? 0;
            return wild;
        }

        /// <summary>Returns true if the graft fits in its own socket type or a free wild socket.</summary>
        public static bool CanFitGraft(UndeadRecipe r, GraftDef g)
        {
            int usedSame = 0;
            foreach (var id in r.grafts) if (ContentLibrary.GetGraft(id)?.socket == g.socket) usedSame++;
            int capSame = SocketCapacity(r, g.socket);
            int overflow = 0; // grafts living in wild sockets
            foreach (Socket s in Enum.GetValues(typeof(Socket)))
            {
                if (s == Socket.Wild) continue;
                int used = 0;
                foreach (var id in r.grafts) if (ContentLibrary.GetGraft(id)?.socket == s) used++;
                overflow += Math.Max(0, used - SocketCapacity(r, s));
            }
            if (usedSame < capSame) return true;
            return overflow < SocketCapacity(r, Socket.Wild);
        }
    }
}
