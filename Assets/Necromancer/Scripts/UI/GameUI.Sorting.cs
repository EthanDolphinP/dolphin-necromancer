using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Necro
{
    /// <summary>Workbench quality of life: sorting, filters, search and "what would this do to my undead" deltas.</summary>
    public partial class GameUI
    {
        enum PartSort { Name, Socket, Stability, Rarity, Cost, Tag, Stat }
        enum LegionSort { Order, Power, Level, Species, Grade }
        enum CartSort { Order, Species, Grade, Strength }

        PartSort partSort = PartSort.Name;
        int sortStat;                 // index into SortStatNames (0 = Power)
        int socketFilter = -1;        // -1 = all sockets
        Tag tagFilter = Tag.None;     // None = all tags
        bool fitsOnly;
        string partSearch = "";
        LegionSort legionSort = LegionSort.Order;
        CartSort cartSort = CartSort.Order;
        string cartSpecies;           // null = all species

        static readonly Stat[] DeltaStats = { Stat.MaxHP, Stat.Attack, Stat.AttackSpeed, Stat.MoveSpeed, Stat.Range, Stat.Armor, Stat.Crit, Stat.Dodge, Stat.Lifesteal, Stat.Regen };
        static readonly string[] SortStatNames = { "Power", "HP", "Attack", "Atk Speed", "Move", "Range", "Armor", "Crit", "Dodge", "Lifesteal", "Regen" };
        static readonly Color BadRed = new Color(1f, 0.45f, 0.4f);

        static double StatValue(Resolved r, int idx) => idx == 0 ? r.Power : r.stats[DeltaStats[idx - 1]];

        // ---------------- previews (cached for the frame: OnGUI runs several passes) ----------------
        readonly Dictionary<string, Resolved> previewCache = new Dictionary<string, Resolved>();
        int previewFrame = -1;

        Resolved PreviewWith(UndeadRecipe m, string key, Action<UndeadRecipe> change)
        {
            if (previewFrame != Time.frameCount) { previewCache.Clear(); previewFrame = Time.frameCount; }
            key = m.uid + "|" + key;
            if (previewCache.TryGetValue(key, out var r)) return r;
            var c = m.Clone();
            change?.Invoke(c);
            r = StatResolver.Resolve(c);
            previewCache[key] = r;
            return r;
        }

        Resolved Current(UndeadRecipe m) => PreviewWith(m, "now", null);

        /// <summary>Green and red changes from a to b: Power first, then each stat, new or stronger abilities, synergies gained or lost.</summary>
        string DeltaText(Resolved a, Resolved b)
        {
            var bits = new List<string>();
            double pp = a.Power > 0 ? (b.Power / a.Power - 1) * 100 : 0;
            if (Math.Abs(pp) >= 0.5) bits.Add(Col("Power " + (pp > 0 ? "+" : "") + pp.ToString("0") + "%", pp > 0 ? Gold : BadRed));
            foreach (var st in DeltaStats)
            {
                double before = a.stats[st], d = b.stats[st] - before;
                bool big = st == Stat.MaxHP || st == Stat.Attack;
                double eps = big ? Math.Max(0.05, Math.Abs(before) * 0.003) : 0.005;
                if (Math.Abs(d) < eps) continue;
                string v = big ? Num.F(Math.Abs(d)) : StatSheet.IsPercentStat(st) ? Math.Abs(d).ToString("0.#") + "%" : Math.Abs(d).ToString("0.00");
                bits.Add(Col((d > 0 ? "+" : "-") + v + " " + StatSheet.Name(st), d > 0 ? Sickly : BadRed));
            }
            foreach (var kv in b.potency)
            {
                double pa = a.Pot(kv.Key);
                if (kv.Value - pa < 0.01) continue;
                bits.Add(Col(pa <= 0 ? "+" + kv.Key + (Math.Abs(kv.Value - 1) > 0.01 ? " x" + kv.Value.ToString("0.##") : "") : kv.Key + " x" + pa.ToString("0.##") + " > x" + kv.Value.ToString("0.##"), Sickly));
            }
            foreach (var syn in b.synergies) if (!a.synergies.Contains(syn)) bits.Add(Col("unlocks " + syn.name + "!", Gold));
            foreach (var syn in a.synergies) if (!b.synergies.Contains(syn)) bits.Add(Col("loses " + syn.name, BadRed));
            return bits.Count == 0 ? Col("no stat change", Muted) : string.Join("  ", bits);
        }

        /// <summary>"x0.5 on this Crypt Spider", shown when a species or school scales a part.</summary>
        string MultNote(UndeadRecipe m, DefBase part)
        {
            double k = StatResolver.PartMult(m, part);
            if (Math.Abs(k - 1) < 0.01) return "";
            return "  " + Col("x" + k.ToString("0.##") + " on this " + m.Species.Name, k > 1 ? Sickly : BadRed);
        }

        /// <summary>Hover text explaining a part's tags and abilities.</summary>
        static string PartTip(DefBase d)
        {
            var lines = new List<string>();
            foreach (Tag t in Enum.GetValues(typeof(Tag)))
                if (t != Tag.None && (d.tags & t) != 0) lines.Add(ContentLibrary.TagDesc(t));
            foreach (var a in d.abilities) lines.Add(a + ": " + ContentLibrary.AbilityDesc(a));
            return string.Join("\n", lines);
        }

        static IEnumerable<Tag> SingleTags(Tag t)
        {
            foreach (Tag x in Enum.GetValues(typeof(Tag)))
                if (x != Tag.None && (t & x) != 0) yield return x;
        }

        static string FirstTagName(Tag t)
        {
            foreach (var x in SingleTags(t)) return x.ToString();
            return "~";
        }

        // ---------------- toolbars ----------------
        void SortBar(params PartSort[] allowed)
        {
            if (Array.IndexOf(allowed, partSort) < 0) partSort = PartSort.Name;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Sort", small, GUILayout.Width(36));
            foreach (var ps in allowed)
            {
                bool on = partSort == ps;
                string name = ps == PartSort.Stat ? "By " + SortStatNames[sortStat] : ps.ToString();
                var content = new GUIContent(name, ps == PartSort.Stat ? "Sort by what each one would add to the selected undead. Click again to pick another stat." : "");
                if (GUILayout.Button(content, on ? tinyOn : tiny, GUILayout.Height(24)))
                {
                    if (ps == PartSort.Stat && on) sortStat = (sortStat + 1) % SortStatNames.Length;
                    partSort = ps;
                    Changed();
                }
            }
            GUILayout.EndHorizontal();
        }

        void FilterBar(bool sockets, bool fits, IEnumerable<Tag> present, string fitsLabel = "Fits only")
        {
            var tags = present.Distinct().OrderBy(t => t.ToString()).ToList();
            if (tagFilter != Tag.None && !tags.Contains(tagFilter)) tagFilter = Tag.None;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Show", small, GUILayout.Width(36));
            if (sockets)
            {
                string sn = socketFilter < 0 ? "All" : ((Socket)socketFilter).ToString();
                if (GUILayout.Button("Socket: " + sn, socketFilter >= 0 ? tinyOn : tiny, GUILayout.Width(112), GUILayout.Height(24)))
                {
                    socketFilter = socketFilter >= (int)Socket.Tail ? -1 : socketFilter + 1;
                    Changed();
                }
            }
            if (GUILayout.Button("Tag: " + (tagFilter == Tag.None ? "All" : tagFilter.ToString()), tagFilter != Tag.None ? tinyOn : tiny, GUILayout.Width(112), GUILayout.Height(24)))
            {
                var cycle = new List<Tag> { Tag.None };
                cycle.AddRange(tags);
                tagFilter = cycle[(cycle.IndexOf(tagFilter) + 1) % cycle.Count];
                Changed();
            }
            if (fits && GUILayout.Button(fitsLabel, fitsOnly ? tinyOn : tiny, GUILayout.Width(86), GUILayout.Height(24)))
            { fitsOnly = !fitsOnly; Changed(); }
            partSearch = GUILayout.TextField(partSearch ?? "", 20, GUILayout.Height(24), GUILayout.MinWidth(80));
            if (!string.IsNullOrEmpty(partSearch) && GUILayout.Button("x", tiny, GUILayout.Width(24), GUILayout.Height(24))) { partSearch = ""; Changed(); }
            GUILayout.EndHorizontal();
        }

        bool PassFilters(DefBase d)
        {
            if (tagFilter != Tag.None && (d.tags & tagFilter) == 0) return false;
            if (!string.IsNullOrEmpty(partSearch))
            {
                string q = partSearch.Trim();
                bool hit = d.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                           (d.description ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                           d.tags.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                           d.abilities.Any(a => a.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) ||
                           d.modifiers.Any(x => x.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!hit) return false;
            }
            return true;
        }

        /// <summary>Orders parts by the chosen sort. after(d) is the selected undead's preview with that part added (may be null).</summary>
        List<T> SortParts<T>(List<T> items, Func<T, Resolved> after, Func<T, double> cost = null) where T : DefBase
        {
            switch (partSort)
            {
                case PartSort.Socket: return items.OrderBy(d => d is GraftDef g ? (int)g.socket : 0).ThenBy(d => d.Name).ToList();
                case PartSort.Stability: return items.OrderBy(d => d.stabilityCost).ThenBy(d => d.Name).ToList();
                case PartSort.Rarity: return items.OrderByDescending(d => d is RuneDef r ? r.rarity : 0).ThenBy(d => d.Name).ToList();
                case PartSort.Cost: return cost == null ? items : items.OrderBy(cost).ThenBy(d => d.Name).ToList();
                case PartSort.Tag: return items.OrderBy(d => FirstTagName(d.tags)).ThenBy(d => d.Name).ToList();
                case PartSort.Stat:
                    if (after == null) return items;
                    return items.OrderByDescending(d => { var r = after(d); return r == null ? double.MinValue : StatValue(r, sortStat); }).ToList();
                default: return items.OrderBy(d => d.Name).ToList();
            }
        }

        // ---------------- legion and cart ----------------
        List<UndeadRecipe> SortedLegion()
        {
            var l = run.legion.ToList();
            switch (legionSort)
            {
                case LegionSort.Power: return l.OrderByDescending(r => StatResolver.Resolve(r).Power).ToList();
                case LegionSort.Level: return l.OrderByDescending(r => r.soulLevel).ThenBy(r => r.name).ToList();
                case LegionSort.Species: return l.OrderBy(r => r.Species.Name).ThenBy(r => r.Type.Name).ToList();
                case LegionSort.Grade: return l.OrderByDescending(r => r.grade).ThenByDescending(r => r.vigor).ToList();
            }
            return l;
        }

        List<Corpse> SortedCart()
        {
            if (cartSpecies != null && !run.cart.Any(c => c.speciesId == cartSpecies)) cartSpecies = null;
            var l = run.cart.Where(c => cartSpecies == null || c.speciesId == cartSpecies).ToList();
            switch (cartSort)
            {
                case CartSort.Species: return l.OrderBy(c => c.Species.Name).ThenByDescending(c => c.grade).ToList();
                case CartSort.Grade: return l.OrderByDescending(c => c.grade).ThenByDescending(c => c.vigor).ToList();
                case CartSort.Strength: return l.OrderByDescending(c => Balance.GradeMult(c.grade) * c.vigor).ToList();
            }
            return l;
        }

        static T Next<T>(T v) where T : Enum
        {
            var all = (T[])Enum.GetValues(typeof(T));
            return all[(Array.IndexOf(all, v) + 1) % all.Length];
        }

        void CycleCartSpecies()
        {
            var ids = run.cart.Select(c => c.speciesId).Distinct().OrderBy(x => ContentLibrary.GetSpecies(x).Name).ToList();
            int i = cartSpecies == null ? -1 : ids.IndexOf(cartSpecies);
            cartSpecies = i + 1 < ids.Count ? ids[i + 1] : null;
        }
    }
}
