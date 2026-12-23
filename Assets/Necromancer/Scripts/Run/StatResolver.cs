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
        public Dictionary<Ability, double> potency = new Dictionary<Ability, double>();
        public List<Synergy> synergies = new List<Synergy>();
        public HashSet<Perk> perks = new HashSet<Perk>();
        public Archetype archetype = Archetype.Brawler;
        public float fit = 1f;
        public int stabilityUsed;
        public int stabilityMax;
        public float size = 1f;
        public bool ranged;
        public double commandLoad;

        public bool Has(Ability a) => abilities.ContainsKey(a);
        public int Count(Ability a) => abilities.TryGetValue(a, out var n) ? n : 0;
        /// <summary>Summed strength of an ability: each source adds its own multiplier (species socket and tag affinities, school).</summary>
        public double Pot(Ability a) => potency.TryGetValue(a, out var p) ? p : 0;
        public bool HasTag(Tag t) => (tags & t) != 0;
        public bool HasPerk(Perk p) => perks.Contains(p);
        public double Power => stats[Stat.Attack] * stats[Stat.AttackSpeed] * Math.Sqrt(stats[Stat.MaxHP]);
    }

    /// <summary>One place that turns a recipe into numbers. Every layer adds modifiers; order is fixed.</summary>
    public static class StatResolver
    {
        static readonly Tag[] AllTags = (Tag[])Enum.GetValues(typeof(Tag));

        /// <summary>The school's rules only touch the player's undead, never living enemies.</summary>
        public static School? SchoolFor(UndeadRecipe r)
        {
            var run = GameManager.I != null ? GameManager.I.run : null;
            if (run == null || r.typeId == ContentLibrary.LivingType) return null;
            return run.school;
        }

        /// <summary>How strongly a graft, rune or enchant takes on this body: socket multiplier x tag affinities x school.</summary>
        public static double PartMult(UndeadRecipe r, DefBase part)
        {
            var sp = r.Species;
            double m = sp.TagMult(part.tags);
            if (part is GraftDef g) m *= sp.SocketMult(g.socket);
            if (SchoolFor(r) == School.Beastmaster && (part.tags & Tag.Beast) != 0) m *= 1.5;
            return Math.Max(0.25, Math.Min(2.0, m)); // a body can at most double or quarter a part
        }

        /// <summary>Scales a modifier's strength: Flat and Percent directly, Multiply around 1.</summary>
        public static StatModifier Scale(StatModifier m, double k)
        {
            if (Math.Abs(k - 1) < 1e-6) return m;
            return m.type == ModType.Multiply ? new StatModifier(m.stat, m.type, 1 + (m.value - 1) * k) : new StatModifier(m.stat, m.type, m.value * k);
        }

        /// <summary>Type fit: a good fit gets more of the type's upsides and less of its downsides; a poor fit the reverse.</summary>
        static StatModifier ScaleFit(StatModifier m, double fit)
        {
            bool good = m.type == ModType.Multiply ? m.value > 1 : m.value > 0;
            double k = good ? fit : Math.Max(0.3, 2 - fit);
            return Scale(m, k);
        }

        public static Resolved Resolve(UndeadRecipe r)
        {
            var res = new Resolved();
            var sp = r.Species;
            var ty = r.Type;
            var school = SchoolFor(r);
            bool living = ty.Id == ContentLibrary.LivingType;
            res.archetype = sp.archetype;
            foreach (var p in sp.perks) res.perks.Add(p);
            res.fit = living ? 1f : sp.FitFor(ty.Id);

            // every part with the strength it takes on this body (0 species, 1 type, 2 graft/rune/enchant, 3 quirk/boon)
            var parts = new List<(DefBase d, double k, int kind)> { (sp, 1, 0), (ty, res.fit, 1) };
            foreach (var id in r.grafts) { var g = ContentLibrary.GetGraft(id); if (g != null) parts.Add((g, PartMult(r, g), 2)); }
            foreach (var id in r.runes) { var x = ContentLibrary.GetRune(id); if (x != null) parts.Add((x, PartMult(r, x), 2)); }
            foreach (var id in r.enchants) { var x = ContentLibrary.GetEnchant(id); if (x != null) parts.Add((x, PartMult(r, x), 2)); }
            int mutations = 0;
            foreach (var id in r.quirks) { var x = ContentLibrary.GetQuirk(id); if (x != null) { parts.Add((x, 1, 3)); if (x.isMutation) mutations++; } }
            foreach (var id in r.boons) { var x = ContentLibrary.GetQuirk(id); if (x != null) parts.Add((x, 1, 3)); }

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
            foreach (var (p, k, kind) in parts)
            {
                res.tags |= p.tags;
                foreach (var t in AllTags)
                {
                    if (t == Tag.None) continue;
                    if ((p.tags & t) == 0) continue;
                    int add = t == Tag.Spirit && school == School.Spiritcaller ? 2 : 1;
                    res.tagCounts[t] = (res.tagCounts.TryGetValue(t, out var n) ? n : 0) + add;
                }
                foreach (var a in p.abilities) AddAbility(res, a, kind == 2 ? k : 1);
            }

            // Synergies read the tag counts
            var mods = new List<StatModifier>();
            foreach (var (p, k, kind) in parts)
                foreach (var m in p.modifiers) mods.Add(kind == 1 ? ScaleFit(m, k) : kind == 2 ? Scale(m, k) : m);
            if (!living && Math.Abs(res.fit - 1f) > 0.001f)
            {
                double b = (res.fit - 1) * 25; // a great fit is about +10% HP and Attack, a poor one -10%
                mods.Add(StatModifier.Pct(Stat.MaxHP, b));
                mods.Add(StatModifier.Pct(Stat.Attack, b));
            }
            SchoolMods(r, sp, school, mutations, mods, res);
            foreach (var syn in ContentLibrary.Synergies)
            {
                if (!syn.test(res.tagCounts)) continue;
                res.synergies.Add(syn);
                mods.AddRange(syn.mods);
                foreach (var a in syn.abilities) AddAbility(res, a, 1);
            }

            s.Apply(mods);
            if (res.HasPerk(Perk.Regenerator) && s[Stat.Regen] > 0) s[Stat.Regen] *= 2;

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

        static void SchoolMods(UndeadRecipe r, SpeciesDef sp, School? school, int mutations, List<StatModifier> mods, Resolved res)
        {
            void Both(double pct) { mods.Add(StatModifier.Pct(Stat.MaxHP, pct)); mods.Add(StatModifier.Pct(Stat.Attack, pct)); }
            switch (school)
            {
                case School.Plaguelord:
                    AddAbility(res, Ability.Poison, 0.5);
                    break;
                case School.Fleshsculptor:
                    if (mutations > 0) Both(6 * mutations);
                    break;
                case School.Gravewarden:
                {
                    var run = GameManager.I.run;
                    var kinds = new HashSet<string>();
                    foreach (var x in run.legion) kinds.Add(x.speciesId);
                    kinds.Add(r.speciesId);
                    Both(4 * kinds.Count);
                    break;
                }
                case School.Beastmaster:
                    if ((sp.tags & Tag.Beast) != 0) Both(25);
                    else if ((sp.tags & Tag.Humanoid) != 0) Both(-10);
                    break;
            }
        }

        static void AddAbility(Resolved res, Ability a, double strength)
        {
            if (a == Ability.None) return;
            res.abilities[a] = (res.abilities.TryGetValue(a, out var n) ? n : 0) + 1;
            res.potency[a] = (res.potency.TryGetValue(a, out var p) ? p : 0) + strength;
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
