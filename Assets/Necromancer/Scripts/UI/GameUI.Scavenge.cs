using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Necro
{
    public partial class GameUI
    {
        Vector2 scavScroll, cartScroll;
        int altarSacrifice = -1, altarTarget = -1;

        string CorpseLine(Corpse c)
        {
            var sp = c.Species;
            string harvest = sp.harvestGrafts.Count > 0 ? string.Join(", ", sp.harvestGrafts.Select(g => ContentLibrary.GetGraft(g)?.Name ?? g)) : "nothing";
            return "<b>" + c.Label + "</b>  " + Col("(weight " + c.Weight + ")", Muted) +
                   "\nBody strength x" + Num.F(Balance.GradeMult(c.grade) * c.vigor) + "   Stability " + (sp.stability + Balance.GradeStability(c.grade)) +
                   "   Parts: " + harvest +
                   "\n" + Col(ContentLibrary.NatureLine(sp), Gold) + "\n" + Col(ContentLibrary.FitsLine(sp), Muted);
        }

        void DrawScavenge()
        {
            float top = 80;
            GUI.Label(new Rect(40, top, 900, 40), "Scavenge the field", h1);
            GUI.Label(new Rect(40, top + 38, 900, 24), "Take, harvest, render or burn. Whatever you leave behind rots.", small);

            // report
            var rep = new Rect(W - 540, top, 500, 220);
            GUI.Box(rep, string.Join("\n", gm.nodeReport), box);

            // corpses on the field
            var listRect = new Rect(40, top + 70, W - 620, H - top - 170);
            GUI.Box(listRect, "", panel);
            GUILayout.BeginArea(new Rect(listRect.x + 10, listRect.y + 10, listRect.width - 20, listRect.height - 20));
            scavScroll = GUILayout.BeginScrollView(scavScroll);
            if (gm.scavenge.Count == 0) GUILayout.Label("Nothing left on the field.", label);
            foreach (var c in gm.scavenge.ToList())
            {
                GUILayout.BeginHorizontal(box);
                TipLabel(CorpseLine(c), ContentLibrary.NatureTip(c.Species), rich, GUILayout.Width(listRect.width - 500));
                GUI.enabled = run.CartFits(c);
                if (GUILayout.Button("Take", button, GUILayout.Width(100), GUILayout.Height(48)))
                {
                    run.cart.Add(c);
                    gm.scavenge.Remove(c);
                    Changed();
                }
                GUI.enabled = true;
                if (GUILayout.Button("Harvest", button, GUILayout.Width(100), GUILayout.Height(48)))
                {
                    gm.scavenge.Remove(c);
                    run.cart.Add(c);
                    Toast(Crafting.Harvest(c));
                }
                if (GUILayout.Button("Render", button, GUILayout.Width(100), GUILayout.Height(48)))
                {
                    gm.scavenge.Remove(c);
                    run.cart.Add(c);
                    Toast(Crafting.Render(c));
                }
                if (GUILayout.Button("Burn\n+" + Num.F(Crafting.BurnValue(c)), button, GUILayout.Width(100), GUILayout.Height(48)))
                {
                    gm.scavenge.Remove(c);
                    run.cart.Add(c);
                    Toast(Crafting.Burn(c));
                }
                GUILayout.EndHorizontal();
            }
            CatchTip();
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // cart
            var cartRect = new Rect(W - 540, top + 230, 500, H - top - 330);
            GUI.Box(cartRect, "", panel);
            GUILayout.BeginArea(new Rect(cartRect.x + 10, cartRect.y + 10, cartRect.width - 20, cartRect.height - 20));
            GUILayout.Label("Bone Cart " + run.CartUsed + "/" + run.CartCapacity, h2);
            cartScroll = GUILayout.BeginScrollView(cartScroll);
            foreach (var c in run.cart.ToList())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(c.Label, label, GUILayout.Width(220));
                if (GUILayout.Button("Render", button, GUILayout.Width(110))) Toast(Crafting.Render(c));
                if (GUILayout.Button("Burn", button, GUILayout.Width(110))) Toast(Crafting.Burn(c));
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            float by = H - 86;
            if (GUI.Button(new Rect(40, by, 300, 50), "Render everything left", button))
            {
                foreach (var c in gm.scavenge.ToList())
                {
                    run.cart.Add(c);
                    Crafting.Render(c);
                }
                int n = gm.scavenge.Count;
                gm.scavenge.Clear();
                Toast("Rendered " + n + " corpses.");
            }
            if (GUI.Button(new Rect(360, by, 300, 50), "Dig deeper (+12 Dread)", button)) { gm.DigDeeper(); Changed(); }
            if (GUI.Button(new Rect(W - 380, by, 340, 50), gm.scavenge.Count > 0 ? "To the Workbench (rest rots)" : "To the Workbench", bigButton))
            { gm.LeaveScavenge(); Changed(); }
        }

        // ---------------- events ----------------
        void DrawEvent()
        {
            float top = 90;
            var node = run.currentNode;
            GUI.Label(new Rect(40, top, 900, 40), Crafting.NodeName(node), h1);
            GUI.Label(new Rect(40, top + 40, 1200, 26), Crafting.NodeDescription(node), label);
            float y = top + 90;

            switch (node)
            {
                case NodeType.Shrine:
                {
                    float x = W / 2 - 560;
                    foreach (var r in gm.shrineChoices)
                    {
                        if (GUI.Button(new Rect(x, y, 360, 200), "<size=22><b>" + r.Name + "</b></size>\n\n" + r.description + "\n\nStability cost " + r.stabilityCost + "\nRarity " + r.rarity, button))
                        {
                            gm.TakeShrineRune(r);
                            Changed();
                        }
                        x += 380;
                    }
                    break;
                }
                case NodeType.Ossuary:
                {
                    float x = W / 2 - 600;
                    foreach (var r in gm.ossuaryChoices)
                    {
                        var res = StatResolver.Resolve(r);
                        string txt = "<size=20><b>" + r.name + "</b></size>\n" + r.Describe + "\nSoul Level " + r.soulLevel +
                                     "   " + Col(ContentLibrary.FitLabel(res.fit) + " fit", ContentLibrary.FitColor(res.fit)) + "   " + res.archetype + (r.Species.perks.Count > 0 ? ", " + string.Join(", ", r.Species.perks.Select(ContentLibrary.PerkName)) : "") +
                                     "\n\n" + StatsBlock(res) +
                                     "\n\nGrafts: " + (r.grafts.Count == 0 ? "none" : string.Join(", ", r.grafts.Select(g => ContentLibrary.GetGraft(g)?.Name))) +
                                     "\nRunes: " + (r.runes.Count == 0 ? "none" : string.Join(", ", r.runes.Select(g => ContentLibrary.GetRune(g)?.Name))) +
                                     "\nQuirks: " + string.Join(", ", r.quirks.Select(q => ContentLibrary.GetQuirk(q)?.Name));
                        if (GUI.Button(new Rect(x, y, 390, 380), txt, button))
                        {
                            gm.TakeOssuary(r);
                            Changed();
                        }
                        x += 410;
                    }
                    break;
                }
                case NodeType.Altar: DrawAltar(y); break;
                case NodeType.Market: DrawMarket(y); break;
            }

            if (GUI.Button(new Rect(W - 380, H - 86, 340, 50), "Leave", bigButton))
            { gm.OpenWorkbench(true); Changed(); }
        }

        void DrawAltar(float y)
        {
            GUI.Label(new Rect(40, y, 1200, 50), "Pick a minion to sacrifice, then one to receive its essence. The receiver mutates (usually for the better) and gains part of the sacrifice's soul.", wrap);
            y += 60;
            if (run.legion.Count < 2)
            {
                GUI.Label(new Rect(40, y, 900, 30), "You need at least two undead to use the altar.", label);
                return;
            }
            GUI.Label(new Rect(40, y, 500, 28), "Sacrifice", h2);
            GUI.Label(new Rect(W / 2 + 20, y, 500, 28), "Receiver", h2);
            y += 32;
            for (int i = 0; i < run.legion.Count && i < 10; i++)
            {
                var r = run.legion[i];
                if (GUI.Button(new Rect(40, y + i * 62, 520, 56), (altarSacrifice == i ? Col("> ", Gold) : "") + ShortCard(r), altarSacrifice == i ? tabOn : button)) { altarSacrifice = i; Changed(); }
                if (GUI.Button(new Rect(W / 2 + 20, y + i * 62, 520, 56), (altarTarget == i ? Col("> ", Gold) : "") + ShortCard(r), altarTarget == i ? tabOn : button)) { altarTarget = i; Changed(); }
            }
            bool ok = altarSacrifice >= 0 && altarTarget >= 0 && altarSacrifice != altarTarget && altarSacrifice < run.legion.Count && altarTarget < run.legion.Count;
            GUI.enabled = ok;
            if (GUI.Button(new Rect(W / 2 - 170, H - 150, 340, 54), "Spill the blood", bigButton))
            {
                var sac = run.legion[altarSacrifice];
                var tgt = run.legion[altarTarget];
                var muts = ContentLibrary.Quirks.Values.Where(q => q.isMutation && !tgt.quirks.Contains(q.Id)).ToList();
                var good = muts.Where(m => m.isPositive).ToList();
                var pickFrom = (run.school == School.Fleshsculptor || run.rng.NextDouble() < 0.7) && good.Count > 0 ? good : muts;
                string msg;
                if (sac.HasQuirk("remembers")) msg = sac.name + " remembers its name and refuses the altar.";
                else
                {
                    msg = Crafting.Fuse(tgt, sac);
                    if (pickFrom.Count > 0)
                    {
                        var m = pickFrom.Pick(run.rng);
                        tgt.quirks.Add(m.Id);
                        msg += " It mutates: " + m.Name + ".";
                    }
                }
                altarSacrifice = altarTarget = -1;
                gm.OpenWorkbench(true);
                Toast(msg);
            }
            GUI.enabled = true;
        }

        void DrawMarket(float y)
        {
            double s = Balance.RewardScale(run.floor);
            float x = 40;
            void Trade(string text, bool can, Action act)
            {
                GUI.enabled = can;
                if (GUI.Button(new Rect(x, y, 460, 64), text, button)) act();
                GUI.enabled = true;
                y += 72;
            }

            double partCost = 25 * s, fragCost = 20 * s, tomeCost = 18 * s, scrollCost = 15 * s, corpseCost = 30 * s, essCost = 20 * s;
            var allParts = ContentLibrary.Grafts.Values.ToList();
            Trade("<b>Random graft part</b>\n" + Num.F(partCost) + " Bone", run.bone >= partCost, () =>
            {
                run.bone -= partCost;
                var g = allParts.Pick(run.rng);
                run.AddPart(g.Id);
                Toast("Bought a " + g.Name + ".");
            });
            Trade("<b>Rune fragment</b>\n" + Num.F(fragCost) + " Flesh", run.flesh >= fragCost, () =>
            {
                run.flesh -= fragCost;
                run.runeFragments++;
                Toast("Bought a rune fragment.");
            });
            Trade("<b>Forbidden tome</b> (unlock an undead type)\n" + Num.F(tomeCost) + " Ichor", run.ichor >= tomeCost, () =>
            {
                run.ichor -= tomeCost;
                Toast(Crafting.UnlockRandomType());
            });
            Trade("<b>Doctrine scroll</b> (+1 rule slot to your strongest minion)\n" + Num.F(scrollCost) + " Ichor", run.ichor >= scrollCost && run.legion.Count > 0, () =>
            {
                run.ichor -= scrollCost;
                var best = run.legion.OrderByDescending(r => StatResolver.Resolve(r).Power).First();
                best.ruleSlots++;
                Toast(best.name + " can now follow " + best.TotalRuleSlots() + " rules.");
            });
            Trade("<b>Fresh corpse</b> (Pristine, this biome)\n" + Num.F(corpseCost) + " Bone + " + Num.F(corpseCost) + " Flesh", run.bone >= corpseCost && run.flesh >= corpseCost, () =>
            {
                var sp = ContentLibrary.SpeciesForFloor(run.floor).Pick(run.rng);
                var c = new Corpse { speciesId = sp.Id, grade = Crafting.BumpGrade(Balance.RollGrade(run.rng, run.floor, run.dread, CorpseGrade.Pristine), run), vigor = Balance.CorpseVigor(run.floor), floor = run.floor };
                if (!run.CartFits(c)) { Toast("No room in the cart."); return; }
                run.bone -= corpseCost; run.flesh -= corpseCost;
                run.cart.Add(c);
                Toast("Bought a " + c.Label + ".");
            });
            Trade("<b>Soul essence</b>\n" + Num.F(essCost) + " Flesh for " + Num.F(essCost * 0.8) + " essence", run.flesh >= essCost, () =>
            {
                run.flesh -= essCost;
                run.essence += essCost * 0.8;
                Toast("Traded flesh for essence.");
            });
        }
    }
}
