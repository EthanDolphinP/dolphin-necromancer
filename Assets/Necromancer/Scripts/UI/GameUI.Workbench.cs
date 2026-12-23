using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Necro
{
    public partial class GameUI
    {
        enum WbTab { Raise, Graft, Runes, Enchant, Infuse, Doctrine, Transmigrate, Fuse, Necromancer, Scrap }
        int scrapArmedUid = -1; // two-step confirm: the uid of the undead whose Scrap was pressed once
        Corpse fallenArmed;      // two-step confirm for scrapping one fallen undead's remains
        bool fallenAllArmed;

        WbTab tab = WbTab.Raise;
        int selectedUid = -1;
        int selectedCorpse = -1;
        string selectedType = "skeleton";
        Vector2 leftScroll, cardScroll, rightScroll;

        UndeadRecipe Selected
        {
            get
            {
                var r = run.FindByUid(selectedUid);
                if (r == null && run.legion.Count > 0) { r = run.legion[0]; selectedUid = r.uid; }
                return r;
            }
        }

        void DrawWorkbench()
        {
            float top = 70;
            float bottom = H - 80;
            float leftW = 360, midW = 560;
            var left = new Rect(20, top, leftW, bottom - top);
            var mid = new Rect(left.xMax + 14, top, midW, bottom - top);
            var right = new Rect(mid.xMax + 14, top, W - mid.xMax - 34, bottom - top);

            DrawWbLeft(left);
            DrawWbCard(mid);
            DrawWbRight(right);

            GUI.Label(new Rect(20, H - 70, W - 420, 60), run.log.Count > 0 ? run.log[run.log.Count - 1] : "", wrap);
            string next = gm.nodeDone ? "Descend to floor " + (run.floor + 1) : "Back to the map";
            if (GUI.Button(new Rect(W - 380, H - 70, 360, 56), next, bigButton)) { gm.CloseWorkbench(); Changed(); }
        }

        // ---------------- left: legion, fallen, cart ----------------
        void DrawWbLeft(Rect r)
        {
            GUI.Box(r, "", panel);
            GUILayout.BeginArea(new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 16));
            leftScroll = GUILayout.BeginScrollView(leftScroll);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Legion (" + run.legion.Count + ")", h2);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Sort: " + legionSort, legionSort != LegionSort.Order ? tinyOn : tiny, GUILayout.Width(118), GUILayout.Height(24))) { legionSort = Next(legionSort); Changed(); }
            GUILayout.EndHorizontal();
            foreach (var m in SortedLegion())
            {
                bool on = m.uid == selectedUid;
                if (GUILayout.Button((on ? Col("> ", Gold) : "") + ShortCard(m), on ? tabOn : button, GUILayout.Height(70)))
                { selectedUid = m.uid; Changed(); }
            }
            if (run.legion.Count == 0) GUILayout.Label("No undead. Raise one from a corpse in your cart.", wrap);

            if (run.fallen.Count > 0)
            {
                GUILayout.Space(10);
                GUILayout.Label("Fallen (" + run.fallen.Count + ")", h2);
                foreach (var c in run.fallen.ToList())
                {
                    var rr = c.remains;
                    GUILayout.BeginHorizontal(box);
                    TipLabel(rr.name + "\n" + Col("Lv " + rr.soulLevel + " " + rr.Title, Muted) + (rr.fromPhylactery ? Col(" *", Gold) : ""), Crafting.FallenScrapPreview(rr), rich, GUILayout.Width(128));
                    if (fallenArmed == c)
                    {
                        if (GUILayout.Button(new GUIContent(Col("Confirm\nscrap", Color.red), Crafting.FallenScrapPreview(rr)), button, GUILayout.Width(84), GUILayout.Height(44)))
                        { fallenArmed = null; Toast(Crafting.ScrapFallen(c)); }
                        if (GUILayout.Button("Keep", button, GUILayout.Width(62), GUILayout.Height(44))) { fallenArmed = null; Changed(); }
                    }
                    else
                    {
                        if (GUILayout.Button("Rebuild\n" + Num.F(Crafting.RebuildCost(c)) + " Bone", button, GUILayout.Width(84), GUILayout.Height(44))) { fallenArmed = null; Toast(Crafting.Rebuild(c)); }
                        if (GUILayout.Button(new GUIContent("Scrap", Crafting.FallenScrapPreview(rr)), button, GUILayout.Width(62), GUILayout.Height(44))) { fallenArmed = c; Changed(); }
                    }
                    GUILayout.EndHorizontal();
                    if (fallenArmed == c && rr.fromPhylactery) GUILayout.Label(Col("A Phylactery soul: scrapping it loses it forever.", Color.red), wrap);
                }
                if (run.fallen.Count > 1)
                {
                    if (!fallenAllArmed)
                    {
                        if (GUILayout.Button("Scrap all fallen", button, GUILayout.Height(30))) { fallenAllArmed = true; fallenArmed = null; Changed(); }
                    }
                    else
                    {
                        bool phyl = run.fallen.Any(f => f.remains.fromPhylactery);
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button(Col("Confirm: scrap all " + run.fallen.Count, Color.red), button, GUILayout.Height(30)))
                        {
                            fallenAllArmed = false;
                            int n = 0;
                            foreach (var f in run.fallen.ToList()) { Crafting.ScrapFallen(f); n++; }
                            Toast("Scrapped the remains of " + n + " fallen undead.");
                        }
                        if (GUILayout.Button("Keep", button, GUILayout.Width(70), GUILayout.Height(30))) { fallenAllArmed = false; Changed(); }
                        GUILayout.EndHorizontal();
                        if (phyl) GUILayout.Label(Col("This includes a Phylactery soul: it will be lost forever.", Color.red), wrap);
                    }
                }
            }

            GUILayout.Space(10);
            GUILayout.Label("Bone Cart " + run.CartUsed + "/" + run.CartCapacity, h2);
            if (run.cart.Count > 1)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Sort: " + cartSort, cartSort != CartSort.Order ? tinyOn : tiny, GUILayout.Height(24))) { cartSort = Next(cartSort); Changed(); }
                if (GUILayout.Button(cartSpecies == null ? "Species: All" : ContentLibrary.GetSpecies(cartSpecies).Name, cartSpecies != null ? tinyOn : tiny, GUILayout.Height(24))) { CycleCartSpecies(); Changed(); }
                GUILayout.EndHorizontal();
            }
            foreach (var c in SortedCart())
            {
                int i = run.cart.IndexOf(c);
                bool on = i == selectedCorpse;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(new GUIContent((on ? Col("> ", Gold) : "") + c.Label + "  " + Col("x" + Num.F(Balance.GradeMult(c.grade) * c.vigor), Muted),
                        c.Species.archetype + " · " + string.Join(", ", c.Species.perks.Select(ContentLibrary.PerkName)) + "\n" + ContentLibrary.FitsLine(c.Species)), on ? tabOn : button, GUILayout.Height(34)))
                { selectedCorpse = on ? -1 : i; Changed(); }
                if (GUILayout.Button("Render", button, GUILayout.Width(70), GUILayout.Height(34))) { selectedCorpse = -1; Toast(Crafting.Render(c)); }
                GUILayout.EndHorizontal();
            }
            if (run.cart.Count == 0) GUILayout.Label("Empty.", small);

            CatchTip();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        Corpse SelectedCorpse => selectedCorpse >= 0 && selectedCorpse < run.cart.Count ? run.cart[selectedCorpse] : null;

        // ---------------- middle: the stat card ----------------
        void DrawWbCard(Rect r)
        {
            GUI.Box(r, "", panel);
            var m = Selected;
            GUILayout.BeginArea(new Rect(r.x + 12, r.y + 10, r.width - 24, r.height - 20));
            cardScroll = GUILayout.BeginScrollView(cardScroll);
            if (m == null)
            {
                GUILayout.Label("Select or raise an undead.", label);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                return;
            }
            var res = StatResolver.Resolve(m);
            foreach (var s in res.synergies) gm.meta.Discover("synergy:" + s.id);

            GUILayout.BeginHorizontal();
            m.name = GUILayout.TextField(m.name, 24, GUILayout.Width(260), GUILayout.Height(30));
            GUILayout.Label(Col("  " + m.kills + " kills", Muted), rich);
            GUILayout.EndHorizontal();
            GUILayout.Label("<b>" + m.Describe + "</b>" + (m.fromPhylactery ? Col("  (Phylactery soul)", Gold) : ""), rich);
            var sp = m.Species;
            TipLabel(Col("Nature: ", Gold) + ContentLibrary.NatureLine(sp), ContentLibrary.NatureTip(sp), rich);
            TipLabel("Fit as " + m.Type.Name + ": " + Col(ContentLibrary.FitLabel(res.fit) + " (x" + res.fit.ToString("0.00") + ")", ContentLibrary.FitColor(res.fit)) + "   " + Col(ContentLibrary.FitsLine(sp), Muted),
                "A good fit gets more of the undead type's upsides, less of its downsides, and a little extra HP and Attack. A poor fit the reverse.", rich);
            GUILayout.Label(Col("Soul Level " + m.soulLevel, Sickly) + "    Next level: " + Num.F(Crafting.NextLevelCost(m)) + " essence    Soul power x" + Num.F(Balance.SoulPower(m.soulLevel)) +
                            (m.hungerStacks > 0 ? "    Hunger x" + (1 + 0.01 * m.hungerStacks).ToString("0.00") : ""), rich);

            if (m.pendingAscensions > 0)
            {
                GUILayout.Space(6);
                GUILayout.Label(Col("ASCENSION! Choose a boon (" + m.pendingAscensions + " pending)", Gold), h2);
                foreach (var b in Crafting.AscensionChoices(m, m.pendingAscensions))
                {
                    if (GUILayout.Button("<b>" + b.Name + "</b>: " + b.description, button, GUILayout.Height(36)))
                        Toast(Crafting.Ascend(m, b));
                }
            }

            GUILayout.Space(6);
            GUILayout.Label(StatsBlock(res), box);

            // stability
            GUILayout.Space(4);
            var sr = GUILayoutUtility.GetRect(r.width - 40, 22);
            float frac = res.stabilityMax <= 0 ? 1 : (float)res.stabilityUsed / res.stabilityMax;
            Bar(sr, Mathf.Min(1, frac), res.stabilityUsed > res.stabilityMax ? Color.red : new Color(0.6f, 0.5f, 0.9f));
            GUI.Label(new Rect(sr.x + 6, sr.y + 2, sr.width, sr.height), Col("Stability ", Color.white) + Col(res.stabilityUsed + " / " + res.stabilityMax, Color.white) + (res.stabilityUsed > res.stabilityMax ? Col("  OVER: each new part may mutate it", Color.white) : ""), small);

            // sockets
            var sockets = new List<string>();
            foreach (Socket s in Enum.GetValues(typeof(Socket)))
            {
                int cap = StatResolver.SocketCapacity(m, s);
                int used = m.grafts.Count(g => ContentLibrary.GetGraft(g)?.socket == s);
                if (cap > 0 || used > 0) sockets.Add(s + " " + used + "/" + cap);
            }
            GUILayout.Label("Sockets: " + string.Join("   ", sockets), small);

            TipLabel("Tags: " + string.Join(", ", res.tagCounts.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + (kv.Value > 1 ? " x" + kv.Value : ""))),
                string.Join("\n", res.tagCounts.Keys.Select(ContentLibrary.TagDesc)), wrap);
            if (res.synergies.Count > 0)
                GUILayout.Label(Col("Synergies: ", Gold) + string.Join("; ", res.synergies.Select(s => "<b>" + s.name + "</b> (" + s.description + ")")), rich);
            if (res.abilities.Count > 0)
                TipLabel("Abilities: " + string.Join(", ", res.abilities.Select(kv => { double p = res.Pot(kv.Key); return kv.Key + (Math.Abs(p - 1) > 0.01 ? " x" + p.ToString("0.##") : ""); })),
                    string.Join("\n", res.abilities.Keys.Select(a => a + ": " + ContentLibrary.AbilityDesc(a))) + "\nThe number is its strength: more sources, and species or school multipliers, make it hit harder.", wrap);
            if (sp.perks.Count > 0)
                TipLabel("Perks: " + string.Join(", ", sp.perks.Select(ContentLibrary.PerkName)), string.Join("\n", sp.perks.Select(x => ContentLibrary.PerkName(x) + ": " + ContentLibrary.PerkDesc(x))), wrap);
            GUILayout.Label("Command load: " + res.commandLoad.ToString("0.0"), small);

            GUILayout.Space(6);
            GUILayout.Label("Grafts", h2);
            if (m.grafts.Count == 0) GUILayout.Label("None", small);
            foreach (var gid in m.grafts.ToList())
            {
                var g = ContentLibrary.GetGraft(gid);
                if (g == null) continue;
                GUILayout.BeginHorizontal();
                double k = StatResolver.PartMult(m, g);
                TipLabel("<b>" + g.Name + "</b> [" + g.socket + "] " + Col(string.Join(", ", g.modifiers.Select(x => StatResolver.Scale(x, k).ToString())), Muted) + MultNote(m, g), PartTip(g), rich, GUILayout.Width(r.width - 160));
                if (GUILayout.Button("Rip out", button, GUILayout.Width(90))) Toast(Crafting.RemoveGraft(m, gid));
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("Runes", h2);
            GUILayout.Label(m.runes.Count == 0 ? "None" : string.Join("\n", m.runes.Select(x => { var d = ContentLibrary.GetRune(x); return d == null ? x : "<b>" + d.Name + "</b>: " + d.description; })), rich);
            GUILayout.Label("Enchants", h2);
            GUILayout.Label(m.enchants.Count == 0 ? "None" : string.Join(", ", m.enchants.Select(x => ContentLibrary.GetEnchant(x)?.Name ?? x)), wrap);
            GUILayout.Label("Quirks and mutations", h2);
            GUILayout.Label(string.Join("\n", m.quirks.Select(x => { var q = ContentLibrary.GetQuirk(x); return q == null ? x : Col(q.Name, q.isMutation ? (q.isPositive ? Sickly : Color.red) : Bone) + ": " + q.description; })), rich);
            if (m.boons.Count > 0)
            {
                GUILayout.Label("Ascension boons", h2);
                GUILayout.Label(string.Join(", ", m.boons.Select(x => ContentLibrary.GetQuirk(x)?.Name ?? x)), wrap);
            }

            CatchTip();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ---------------- right: actions ----------------
        void DrawWbRight(Rect r)
        {
            GUI.Box(r, "", panel);
            var tabs = (WbTab[])Enum.GetValues(typeof(WbTab));
            float tw = (r.width - 16) / 5f;
            for (int i = 0; i < tabs.Length; i++)
            {
                var tr = new Rect(r.x + 8 + (i % 5) * tw, r.y + 8 + (i / 5) * 40, tw - 4, 36);
                if (GUI.Button(tr, tabs[i].ToString(), tab == tabs[i] ? tabOn : tabOff)) { tab = tabs[i]; Changed(); }
            }

            GUILayout.BeginArea(new Rect(r.x + 12, r.y + 96, r.width - 24, r.height - 106));
            rightScroll = GUILayout.BeginScrollView(rightScroll);
            var m = Selected;
            switch (tab)
            {
                case WbTab.Raise: TabRaise(); break;
                case WbTab.Graft: if (Need(m)) TabGraft(m); break;
                case WbTab.Runes: TabRunes(m); break;
                case WbTab.Enchant: if (Need(m)) TabEnchant(m); break;
                case WbTab.Infuse: if (Need(m)) TabInfuse(m); break;
                case WbTab.Doctrine: if (Need(m)) TabDoctrine(m); break;
                case WbTab.Transmigrate: if (Need(m)) TabTransmigrate(m); break;
                case WbTab.Fuse: if (Need(m)) TabFuse(m); break;
                case WbTab.Necromancer: TabNecro(); break;
                case WbTab.Scrap: if (Need(m)) TabScrap(m); break;
            }
            CatchTip();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        bool Need(UndeadRecipe m)
        {
            if (m != null) return true;
            GUILayout.Label("Select an undead on the left first.", label);
            return false;
        }

        void TabRaise()
        {
            GUILayout.Label("Raise a new undead", h2);
            var c = SelectedCorpse;
            if (c == null)
            {
                GUILayout.Label("Pick a corpse in your Bone Cart (left), then a ritual below.", wrap);
                return;
            }
            GUILayout.Label("Body: <b>" + c.Label + "</b>", rich);
            if (c.remains != null) { GUILayout.Label("These are remains. Rebuild them from the Fallen list.", wrap); return; }
            TipLabel(Col("Nature: ", Gold) + ContentLibrary.NatureLine(c.Species), ContentLibrary.NatureTip(c.Species), rich);

            foreach (var t in ContentLibrary.Types.Values.Where(t => !t.hidden))
            {
                bool unlocked = run.unlockedTypes.Contains(t.Id);
                bool on = selectedType == t.Id;
                GUI.enabled = unlocked;
                float fit = c.Species.FitFor(t.Id);
                string txt = "<b>" + t.Name + "</b>  " + Col(ContentLibrary.FitLabel(fit) + " fit", ContentLibrary.FitColor(fit)) + "  " + Col(unlocked ? Crafting.CostText(t) : "locked: find a tome", unlocked ? Muted : Color.gray) + "\n" + t.description;
                if (GUILayout.Button((on ? Col("> ", Gold) : "") + txt, on ? tabOn : button, GUILayout.Height(50))) { selectedType = t.Id; Changed(); }
                GUI.enabled = true;
            }

            var ty = ContentLibrary.GetType(selectedType);
            var preview = new UndeadRecipe { speciesId = c.speciesId, typeId = ty.Id, grade = c.grade, vigor = c.vigor, name = "preview" };
            GUILayout.Space(6);
            GUILayout.Label("Preview: " + preview.Describe, h2);
            var pres = StatResolver.Resolve(preview);
            GUILayout.Label("Fit: " + Col(ContentLibrary.FitLabel(pres.fit) + " (x" + pres.fit.ToString("0.00") + ")", ContentLibrary.FitColor(pres.fit)) + "   " + Col(ContentLibrary.FitsLine(c.Species), Muted), rich);
            GUILayout.Label(StatsBlock(pres), box);
            GUI.enabled = run.unlockedTypes.Contains(ty.Id) && Crafting.CanAffordRaise(ty);
            if (GUILayout.Button("RAISE (" + Crafting.CostText(ty) + ")", bigButton, GUILayout.Height(50)))
            {
                var msg = Crafting.Raise(c, ty);
                if (run.legion.Count > 0) selectedUid = run.legion[run.legion.Count - 1].uid;
                selectedCorpse = -1;
                Toast(msg);
            }
            GUI.enabled = true;
        }

        void TabGraft(UndeadRecipe m)
        {
            GUILayout.Label("Graft body parts onto " + m.name, h2);
            GUILayout.Label("Parts fill their socket type, then spare wild sockets (from grade and boons). The last line shows what each part would change on " + m.name + ".", small);
            if (run.parts.Count == 0) { GUILayout.Label("You carry no parts. Harvest corpses to get some.", label); return; }
            var all = run.parts.Keys.Select(ContentLibrary.GetGraft).Where(g => g != null).ToList();
            SortBar(PartSort.Name, PartSort.Socket, PartSort.Stability, PartSort.Tag, PartSort.Stat);
            FilterBar(true, true, all.SelectMany(g => SingleTags(g.tags)));
            var now = Current(m);
            Resolved After(GraftDef g) => PreviewWith(m, "g:" + g.Id, c => c.grafts.Add(g.Id));
            var list = all.Where(g => PassFilters(g) && (socketFilter < 0 || (int)g.socket == socketFilter) && (!fitsOnly || StatResolver.CanFitGraft(m, g))).ToList();
            list = SortParts(list, After);
            if (list.Count == 0) GUILayout.Label("Nothing matches the filters.", small);
            foreach (var g in list)
            {
                int n = run.parts.TryGetValue(g.Id, out var cnt) ? cnt : 0;
                bool fits = StatResolver.CanFitGraft(m, g);
                GUILayout.BeginHorizontal(box);
                GUILayout.BeginVertical();
                GUILayout.Label("<b>" + g.Name + "</b> x" + n + "  [" + g.socket + ", " + g.stabilityCost + " Stability]" + MultNote(m, g), rich);
                TipLabel(g.description + "\n" + Col(string.Join(", ", g.modifiers.Select(x => x.ToString()).Concat(g.abilities.Select(a => a.ToString()))) + "   Tags: " + g.tags, Muted), PartTip(g), rich);
                GUILayout.Label(DeltaText(now, After(g)), rich);
                GUILayout.EndVertical();
                GUI.enabled = fits;
                if (GUILayout.Button(fits ? "Graft" : "No socket", button, GUILayout.Width(100), GUILayout.Height(56))) Toast(Crafting.AddGraft(m, g.Id));
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        void TabRunes(UndeadRecipe m)
        {
            GUILayout.Label("Carve runes", h2);
            GUILayout.Label("Runes are permanent. They follow the soul through transmigration and into the Phylactery.", small);
            GUI.enabled = run.runeFragments >= 3;
            if (GUILayout.Button("Fuse 3 fragments into a random rune (" + run.runeFragments + " owned)", button, GUILayout.Height(36))) Toast(Crafting.RuneFromFragments());
            GUI.enabled = true;
            if (run.runes.Count == 0) { GUILayout.Label("You carry no runes.", label); return; }
            var all = run.runes.Keys.Select(ContentLibrary.GetRune).Where(x => x != null).ToList();
            SortBar(PartSort.Name, PartSort.Stability, PartSort.Rarity, PartSort.Tag, PartSort.Stat);
            FilterBar(false, m != null, all.SelectMany(x => SingleTags(x.tags)), "New only");
            var now = m != null ? Current(m) : null;
            Resolved After(RuneDef x) => m == null ? null : PreviewWith(m, "r:" + x.Id, c => { if (!c.runes.Contains(x.Id)) c.runes.Add(x.Id); });
            var list = all.Where(x => PassFilters(x) && (!fitsOnly || m == null || !m.runes.Contains(x.Id))).ToList();
            list = SortParts(list, After);
            if (list.Count == 0) GUILayout.Label("Nothing matches the filters.", small);
            foreach (var rd in list)
            {
                int n = run.runes.TryGetValue(rd.Id, out var cnt) ? cnt : 0;
                bool has = m != null && m.runes.Contains(rd.Id);
                GUILayout.BeginHorizontal(box);
                GUILayout.BeginVertical();
                GUILayout.Label("<b>" + rd.Name + "</b> x" + n + "  [" + rd.stabilityCost + " Stability, rarity " + rd.rarity + "]" + (m != null ? MultNote(m, rd) : ""), rich);
                TipLabel(rd.description + (rd.tags != Tag.None ? "  " + Col("Tags: " + rd.tags, Muted) : ""), PartTip(rd), rich);
                if (m != null) GUILayout.Label(has ? Col(m.name + " already bears it", Muted) : DeltaText(now, After(rd)), rich);
                GUILayout.EndVertical();
                GUI.enabled = m != null && !has;
                if (GUILayout.Button("Carve", button, GUILayout.Width(100), GUILayout.Height(48))) Toast(Crafting.CarveRune(m, rd.Id));
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        void TabEnchant(UndeadRecipe m)
        {
            GUILayout.Label("Enchant " + m.name, h2);
            GUILayout.Label("Paid in elemental essence, rendered from corpses of that element.", small);
            var all = ContentLibrary.Enchants.Values.ToList();
            SortBar(PartSort.Name, PartSort.Cost, PartSort.Tag, PartSort.Stat);
            FilterBar(false, true, all.SelectMany(e => SingleTags(e.tags)), "Affordable");
            var now = Current(m);
            Resolved After(EnchantDef e) => PreviewWith(m, "e:" + e.Id, c => { if (!c.enchants.Contains(e.Id)) c.enchants.Add(e.Id); });
            var list = all.Where(e => PassFilters(e) && (!fitsOnly || (!m.enchants.Contains(e.Id) && run.Elem(e.element) >= Crafting.EnchantCost(m, e)))).ToList();
            list = SortParts(list, After, e => Crafting.EnchantCost(m, e) - run.Elem(e.element));
            if (fitsOnly) GUILayout.Label("Showing only enchants you can afford now.", small);
            if (list.Count == 0) GUILayout.Label("Nothing matches the filters.", small);
            foreach (var e in list)
            {
                double cost = Crafting.EnchantCost(m, e);
                bool has = m.enchants.Contains(e.Id);
                GUILayout.BeginHorizontal(box);
                GUILayout.BeginVertical();
                GUILayout.Label("<b>" + e.Name + "</b>  " + Col(Num.F(cost) + " " + e.element + " (have " + Num.F(run.Elem(e.element)) + ")", Muted) + MultNote(m, e), rich);
                TipLabel(e.description, PartTip(e), rich);
                GUILayout.Label(has ? Col("Applied", Muted) : DeltaText(now, After(e)), rich);
                GUILayout.EndVertical();
                GUI.enabled = !has && run.Elem(e.element) >= cost;
                if (GUILayout.Button(has ? "Applied" : "Enchant", button, GUILayout.Width(100), GUILayout.Height(48))) Toast(Crafting.Enchant(m, e));
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        void TabInfuse(UndeadRecipe m)
        {
            GUILayout.Label("Infuse soul essence", h2);
            GUILayout.Label("Soul Level has no cap. Each level costs more, but deeper floors drop far more essence. Every 25 levels: Ascension. Every 10 levels: +1 Stability.", wrap);
            GUILayout.Label("Essence: " + Num.F(run.essence) + "    Next level: " + Num.F(Crafting.NextLevelCost(m)), label);
            var next = m.Clone();
            next.soulLevel += 1;
            GUILayout.Label("At level " + next.soulLevel + ": HP " + Num.F(StatResolver.Resolve(next).stats[Stat.MaxHP]) + ", Attack " + Num.F(StatResolver.Resolve(next).stats[Stat.Attack]), small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1", bigButton, GUILayout.Height(50))) Toast(Crafting.Infuse(m, 1));
            if (GUILayout.Button("+10", bigButton, GUILayout.Height(50))) Toast(Crafting.Infuse(m, 10));
            if (GUILayout.Button("Max", bigButton, GUILayout.Height(50))) Toast(Crafting.Infuse(m, 100000));
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            if (GUILayout.Button("Spread essence evenly across the legion", button, GUILayout.Height(36)))
            {
                int total = 0;
                bool any = true;
                while (any)
                {
                    any = false;
                    foreach (var r in run.legion.OrderBy(x => x.soulLevel).ToList())
                    {
                        if (run.essence >= Crafting.NextLevelCost(r)) { Crafting.Infuse(r, 1); total++; any = true; break; }
                    }
                }
                Toast(total == 0 ? "Not enough soul essence." : "Spread " + total + " Soul Levels across the legion.");
            }
        }

        void TabDoctrine(UndeadRecipe m)
        {
            GUILayout.Label("Doctrine for " + m.name, h2);
            GUILayout.Label("Rules are checked top to bottom every moment of a fight. The first rule that finds a target wins. When the legion is over its Command, each check can fail.", wrap);
            int slots = m.TotalRuleSlots();
            var rules = (Rule[])Enum.GetValues(typeof(Rule));
            for (int i = 0; i < m.doctrine.Count; i++)
            {
                GUILayout.BeginHorizontal(box);
                bool active = i < slots;
                GUILayout.Label((i + 1) + ". " + (active ? "" : Col("(no slot) ", Color.red)) + "<b>" + RuleText(m.doctrine[i]) + "</b>", rich, GUILayout.Width(330));
                if (GUILayout.Button("<", button, GUILayout.Width(34))) { m.doctrine[i] = rules[(Array.IndexOf(rules, m.doctrine[i]) + rules.Length - 1) % rules.Length]; Changed(); }
                if (GUILayout.Button(">", button, GUILayout.Width(34))) { m.doctrine[i] = rules[(Array.IndexOf(rules, m.doctrine[i]) + 1) % rules.Length]; Changed(); }
                GUI.enabled = i > 0;
                if (GUILayout.Button("Up", button, GUILayout.Width(44))) { var t = m.doctrine[i]; m.doctrine[i] = m.doctrine[i - 1]; m.doctrine[i - 1] = t; Changed(); }
                GUI.enabled = m.doctrine.Count > 1;
                if (GUILayout.Button("X", button, GUILayout.Width(34))) { m.doctrine.RemoveAt(i); GUI.enabled = true; Changed(); }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("Rule slots: " + m.doctrine.Count + " / " + slots + " (more from Iron Will boons and doctrine scrolls)", small);
            GUI.enabled = m.doctrine.Count < slots;
            if (GUILayout.Button("Add rule", button, GUILayout.Height(34))) { m.doctrine.Add(Rule.AttackNearest); GUI.enabled = true; Changed(); }
            GUI.enabled = true;
            GUILayout.Space(8);
            if (GUILayout.Button("Copy this doctrine to the whole legion", button, GUILayout.Height(34)))
            {
                foreach (var r in run.legion)
                {
                    if (r == m) continue;
                    r.doctrine = m.doctrine.Take(Math.Max(1, r.TotalRuleSlots())).ToList();
                }
                Toast("Doctrine copied to the legion.");
            }
            GUILayout.Space(8);
            GUILayout.Label("Rules", h2);
            foreach (var rule in rules) GUILayout.Label("<b>" + RuleText(rule) + "</b>: " + RuleHelp(rule), rich);
        }

        static string RuleText(Rule r)
        {
            switch (r)
            {
                case Rule.AttackNearest: return "Attack the nearest enemy";
                case Rule.AttackWeakest: return "Attack the lowest-HP enemy";
                case Rule.AttackStrongest: return "Attack the most dangerous enemy";
                case Rule.AttackCasters: return "Hunt ranged enemies";
                case Rule.ProtectNecromancer: return "Protect the necromancer";
                case Rule.GuardWeakAlly: return "Guard a hurt ally";
                case Rule.RetreatWhenLow: return "Retreat below 30% HP";
                case Rule.FocusElites: return "Focus bosses and elites";
            }
            return r.ToString();
        }

        static string RuleHelp(Rule r)
        {
            switch (r)
            {
                case Rule.AttackNearest: return "always finds a target.";
                case Rule.AttackWeakest: return "finishes kills, can wander.";
                case Rule.AttackStrongest: return "goes for the biggest threat.";
                case Rule.AttackCasters: return "skips if no ranged enemy exists.";
                case Rule.ProtectNecromancer: return "attacks enemies within 4.5 of you; skips otherwise.";
                case Rule.GuardWeakAlly: return "attacks whatever is hitting an ally under 40%.";
                case Rule.RetreatWhenLow: return "falls back to you to regenerate (Bloodthirsty minions ignore it).";
                case Rule.FocusElites: return "skips if none are present.";
            }
            return "";
        }

        void TabTransmigrate(UndeadRecipe m)
        {
            GUILayout.Label("Transmigrate " + m.name, h2);
            GUILayout.Label("Move this soul into a better body from your cart. It keeps Soul Level, runes, enchants, quirks, boons, name and kills. Species, grade and depth strength come from the new body. Its grafts return to your satchel; the old body is rendered.", wrap);
            var c = SelectedCorpse;
            if (c == null || c.remains != null)
            {
                GUILayout.Label("Select a corpse in your Bone Cart (left).", label);
                return;
            }
            var preview = m.Clone();
            preview.speciesId = c.speciesId; preview.grade = c.grade; preview.vigor = c.vigor; preview.grafts.Clear();
            var now = StatResolver.Resolve(m);
            var after = StatResolver.Resolve(preview);
            GUILayout.Label("Now: " + m.Describe + "  Power " + Num.F(now.Power), label);
            GUILayout.Label("After: " + preview.Describe + "  Power " + Num.F(after.Power), label);
            GUILayout.Label(StatsBlock(after), box);
            if (GUILayout.Button("TRANSMIGRATE", bigButton, GUILayout.Height(50)))
            {
                selectedCorpse = -1;
                Toast(Crafting.Transmigrate(m, c));
            }
        }

        void TabFuse(UndeadRecipe m)
        {
            GUILayout.Label("Fuse into " + m.name, h2);
            bool binder = run.school == School.Soulbinder;
            GUILayout.Label("Sacrifice another undead. " + m.name + " absorbs " + (binder ? "90%" : "60%") + " of the essence spent on it (as Soul Levels) and inherits " + (binder ? "two" : "one") + " of its runes or grafts. Other grafts return to your satchel.", wrap);
            foreach (var o in run.legion.ToList())
            {
                if (o == m) continue;
                GUILayout.BeginHorizontal(box);
                GUILayout.Label(ShortCard(o), rich);
                GUI.enabled = !o.HasQuirk("remembers");
                if (GUILayout.Button("Devour", button, GUILayout.Width(100), GUILayout.Height(56))) Toast(Crafting.Fuse(m, o));
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        void TabScrap(UndeadRecipe m)
        {
            GUILayout.Label("Scrap " + m.name, h2);
            GUILayout.Label("Break this undead down for materials. Half its raising cost and the soul essence you infused come back, plus some of what its enchants cost. Each graft has a " +
                            (int)(Crafting.ScrapGraftChance * 100) + "% chance to survive and each rune " + (int)(Crafting.ScrapRuneChance * 100) + "%; the rest break. The body is rendered.", wrap);
            GUILayout.Space(6);
            GUILayout.Label("<b>Guaranteed:</b> " + Crafting.ScrapText(Crafting.ScrapValue(m)) + ", and the rendered body.", rich);
            var chance = new List<string>();
            foreach (var g in m.grafts) chance.Add(ContentLibrary.GetGraft(g)?.Name + " (" + (int)(Crafting.ScrapGraftChance * 100) + "%)");
            foreach (var x in m.runes) chance.Add(ContentLibrary.GetRune(x)?.Name + " (" + (int)(Crafting.ScrapRuneChance * 100) + "%)");
            GUILayout.Label("<b>By chance:</b> " + (chance.Count == 0 ? "nothing, it has no grafts or runes" : string.Join(", ", chance)), rich);
            GUILayout.Label("<b>Lost:</b> Soul Level " + m.soulLevel + ", quirks, boons and its " + m.kills + " kills." +
                            (m.fromPhylactery ? Col(" This soul came from the Phylactery and will be gone forever.", Color.red) : ""), rich);
            GUILayout.Space(10);

            var blocked = Crafting.ScrapBlocked(m);
            if (blocked != null) { GUILayout.Label(blocked, wrap); return; }
            if (scrapArmedUid != m.uid)
            {
                if (GUILayout.Button("Scrap", button, GUILayout.Width(160), GUILayout.Height(44))) { scrapArmedUid = m.uid; Changed(); }
                return;
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Col("Confirm scrap " + m.name, Color.red), button, GUILayout.Height(44)))
            {
                scrapArmedUid = -1;
                string msg = Crafting.Scrap(m);
                selectedUid = run.legion.Count > 0 ? run.legion[0].uid : -1;
                Toast(msg);
            }
            if (GUILayout.Button("Keep it", button, GUILayout.Width(120), GUILayout.Height(44))) { scrapArmedUid = -1; Changed(); }
            GUILayout.EndHorizontal();
        }

        void TabNecro()
        {
            GUILayout.Label("The necromancer", h2);
            GUILayout.Label("Max HP " + Num.F(run.NecroMaxHP) + "    Bolt " + Num.F(Balance.NecroBolt(run.spellLevel)) + "    Command " + Num.F(run.Command) + " (load " + Num.F(run.Load) + ")", label);
            GUILayout.Label("If your necromancer dies, the run ends. Hunters drawn by Dread go straight for you.", small);
            void Up(string id, string name, string res, string desc)
            {
                double cost = Crafting.NecroCost(id);
                GUILayout.BeginHorizontal(box);
                GUILayout.Label("<b>" + name + "</b>  " + Col(Num.F(cost) + " " + res, Muted) + "\n" + desc, rich);
                if (GUILayout.Button("Upgrade", button, GUILayout.Width(100), GUILayout.Height(48))) Toast(Crafting.UpgradeNecro(id));
                GUILayout.EndHorizontal();
            }
            Up("vitality", "Vitality " + run.vitality, "Flesh", "+30% max HP.");
            Up("command", "Command " + run.commandLevel, "Ichor", "+2 Command: control a bigger legion without rules failing.");
            Up("spell", "Spellcraft " + run.spellLevel, "Bone", "+30% bolt damage, stronger Corpse Explosion, faster mana.");
            Up("cart", "Bone Cart " + run.cartLevel, "Bone", "+3 cart capacity.");
        }
    }
}
