using System;
using System.Collections.Generic;
using System.Linq;

namespace Necro
{
    /// <summary>All workbench and scavenging verbs. UI calls these; they return a message for the log.</summary>
    public static class Crafting
    {
        static RunState Run => GameManager.I.run;
        static System.Random Rng => Run.rng;

        static readonly string[] NameA = { "Rattle", "Grim", "Marrow", "Gut", "Skull", "Rot", "Hollow", "Gore", "Ash", "Bile", "Crypt", "Dread", "Flay", "Gnash", "Wither", "Mourn", "Sinew", "Carrion", "Blight", "Splinter" };
        static readonly string[] NameB = { "bones", "jaw", "gristle", "maw", "shank", "rib", "tooth", "hide", "grin", "eye", "claw", "spine", "knuckle", "skull", "gut", "fang", "hook", "wretch" };

        public static string RandomName(System.Random rng) => NameA[rng.Next(NameA.Length)] + NameB[rng.Next(NameB.Length)];

        public static T Pick<T>(this IList<T> list, System.Random rng) => list[rng.Next(list.Count)];

        // ---------------- Raising ----------------
        public static double RaiseCostMult(UndeadTypeDef t)
        {
            double m = 1;
            if (Run.school == School.Bonecaller && t.Id == "skeleton") m = 0.5;
            if (Run.school == School.Spiritcaller && (t.tags & Tag.Flesh) != 0) m = 2;
            return m;
        }

        /// <summary>Gravewarden: a quarter of the corpses you find come one grade better.</summary>
        public static CorpseGrade BumpGrade(CorpseGrade g, RunState run)
        {
            if (run == null || run.school != School.Gravewarden || g >= CorpseGrade.Mythic) return g;
            return run.rng.NextDouble() < 0.25 ? g + 1 : g;
        }

        public static bool CanAffordRaise(UndeadTypeDef t)
        {
            double m = RaiseCostMult(t);
            return Run.bone >= t.costBone * m && Run.flesh >= t.costFlesh * m && Run.ichor >= t.costIchor * m && Run.essence >= t.costEssence * m;
        }

        public static string CostText(UndeadTypeDef t)
        {
            double m = RaiseCostMult(t);
            var parts = new List<string>();
            if (t.costBone > 0) parts.Add(Num.F(t.costBone * m) + " Bone");
            if (t.costFlesh > 0) parts.Add(Num.F(t.costFlesh * m) + " Flesh");
            if (t.costIchor > 0) parts.Add(Num.F(t.costIchor * m) + " Ichor");
            if (t.costEssence > 0) parts.Add(Num.F(t.costEssence * m) + " Essence");
            return parts.Count == 0 ? "free" : string.Join(", ", parts);
        }

        public static UndeadRecipe NewRecipe(string speciesId, string typeId, CorpseGrade grade, double vigor, System.Random rng)
        {
            var r = new UndeadRecipe
            {
                uid = GameManager.I != null && GameManager.I.run != null ? GameManager.I.run.nextUid++ : rng.Next(1, 1 << 30),
                name = RandomName(rng),
                speciesId = speciesId,
                typeId = typeId,
                grade = grade,
                vigor = vigor,
            };
            var personality = ContentLibrary.Quirks.Values.Where(q => !q.isMutation && !q.isBoon).ToList();
            if (personality.Count > 0)
            {
                r.quirks.Add(personality.Pick(rng).Id);
                if (rng.NextDouble() < 0.25)
                {
                    var q2 = personality.Pick(rng).Id;
                    if (!r.quirks.Contains(q2)) r.quirks.Add(q2);
                }
            }
            return r;
        }

        static void Sfx(Func<NecroAssets, UnityEngine.AudioClip[]> pick, float volume = 0.8f, float maxDuration = 0f)
        {
            var a = NecroAssets.I;
            if (a != null) AudioManager.Play(pick(a), volume, 0.08f, maxDuration);
        }

        public static string Raise(Corpse c, UndeadTypeDef t)
        {
            if (!CanAffordRaise(t)) { Sfx(a => a.sfxDenied, 0.6f); return "Not enough materials."; }
            double m = RaiseCostMult(t);
            Run.bone -= t.costBone * m; Run.flesh -= t.costFlesh * m; Run.ichor -= t.costIchor * m; Run.essence -= t.costEssence * m;
            Run.cart.Remove(c);
            var r = NewRecipe(c.speciesId, t.Id, c.grade, c.vigor, Rng);
            Run.legion.Add(r);
            GameManager.I.meta.Discover("type:" + t.Id);
            Sfx(a => a.sfxRaise, 0.8f, 1.1f);
            return r.name + " rises: " + r.Describe + ".";
        }

        public static double RebuildCost(Corpse c) => 8 * Balance.RewardScale(Run.floor) * 0.5;

        public static string Rebuild(Corpse c)
        {
            double cost = RebuildCost(c);
            if (Run.bone < cost) return "Need " + Num.F(cost) + " Bone to rebuild.";
            Run.bone -= cost;
            Run.fallen.Remove(c);
            var r = c.remains;
            int lost = (int)Math.Ceiling(r.soulLevel * 0.1);
            r.soulLevel = Math.Max(0, r.soulLevel - lost);
            Run.legion.Add(r);
            Sfx(a => a.sfxCraft);
            return r.name + " is stitched back together" + (lost > 0 ? " (lost " + lost + " Soul Levels)." : ".");
        }

        // ---------------- Grafts, runes, enchants ----------------
        static string RollMutation(UndeadRecipe r)
        {
            int over = StatResolver.StabilityUsed(r) - StatResolver.StabilityMax(r);
            if (over <= 0) return "";
            bool sculptor = Run.school == School.Fleshsculptor;
            double chance = Math.Min(sculptor ? 0.95 : 0.9, (sculptor ? 0.4 : 0.2) * over);
            if (Rng.NextDouble() >= chance) return " The body strains (" + over + " over Stability)...";
            var muts = ContentLibrary.Quirks.Values.Where(q => q.isMutation && !r.quirks.Contains(q.Id)).ToList();
            if (muts.Count == 0) return "";
            // Slightly favour good mutations so overloading is a gamble, not a trap
            var good = muts.Where(m => m.isPositive).ToList();
            var bad = muts.Where(m => !m.isPositive).ToList();
            var pickFrom = (Rng.NextDouble() < (sculptor ? 0.8 : 0.55) && good.Count > 0) || bad.Count == 0 ? good : bad;
            var mut = pickFrom.Pick(Rng);
            r.quirks.Add(mut.Id);
            Sfx(a => a.sfxMutation, 0.9f);
            return " MUTATION: " + mut.Name + " (" + mut.description + ")";
        }

        public static string AddGraft(UndeadRecipe r, string graftId)
        {
            var g = ContentLibrary.GetGraft(graftId);
            if (g == null) return "Unknown part.";
            if (!StatResolver.CanFitGraft(r, g)) return "No free " + g.socket + " or wild socket on " + r.name + ".";
            if (!Run.TakePart(graftId)) return "You have no " + g.Name + ".";
            r.grafts.Add(graftId);
            Sfx(a => a.sfxCraft);
            return r.name + " gains " + g.Name + "." + RollMutation(r);
        }

        public static string RemoveGraft(UndeadRecipe r, string graftId)
        {
            if (!r.grafts.Remove(graftId)) return "";
            Run.AddPart(graftId);
            return "Ripped the " + ContentLibrary.GetGraft(graftId)?.Name + " off " + r.name + ".";
        }

        public static string CarveRune(UndeadRecipe r, string runeId)
        {
            var rd = ContentLibrary.GetRune(runeId);
            if (rd == null) return "Unknown rune.";
            if (r.runes.Contains(runeId)) return r.name + " already bears that rune.";
            if (!Run.TakeRune(runeId)) return "You have no " + rd.Name + ".";
            r.runes.Add(runeId);
            Sfx(a => a.sfxCraft);
            return "Carved " + rd.Name + " into " + r.name + "." + RollMutation(r);
        }

        public static double EnchantCost(UndeadRecipe r, EnchantDef e) => e.essenceCost * (1 + r.enchants.Count) * Math.Max(1, Balance.RewardScale(Run.floor) * 0.3);

        public static string Enchant(UndeadRecipe r, EnchantDef e)
        {
            if (r.enchants.Contains(e.Id)) return "Already enchanted with " + e.Name + ".";
            double cost = EnchantCost(r, e);
            if (Run.Elem(e.element) < cost) return "Need " + Num.F(cost) + " " + e.element + " essence.";
            Run.elements[e.element] = Run.Elem(e.element) - cost;
            r.enchants.Add(e.Id);
            GameManager.I.meta.Discover("enchant:" + e.Id);
            Sfx(a => a.sfxCraft);
            return r.name + " is wreathed in " + e.Name + "." + RollMutation(r);
        }

        // ---------------- Soul ----------------
        public static double InfuseMult => Run.school == School.Soulbinder ? 0.8 : Run.school == School.Warlord ? 1.15 : 1.0;
        public static double NextLevelCost(UndeadRecipe r) => Balance.SoulCost(r.soulLevel) * InfuseMult;

        public static string Infuse(UndeadRecipe r, int maxLevels)
        {
            int gained = 0;
            while (gained < maxLevels)
            {
                double cost = NextLevelCost(r);
                if (Run.essence < cost) break;
                Run.essence -= cost;
                r.essenceInvested += cost;
                LevelUp(r);
                gained++;
            }
            Sfx(a => gained == 0 ? a.sfxDenied : a.sfxInfuse, gained == 0 ? 0.6f : 0.8f);
            return gained == 0 ? "Not enough soul essence." : r.name + " absorbs " + gained + " Soul Level" + (gained > 1 ? "s" : "") + " (now " + r.soulLevel + ").";
        }

        static void LevelUp(UndeadRecipe r)
        {
            r.soulLevel++;
            if (r.soulLevel % 25 == 0) r.pendingAscensions++;
        }

        public static List<QuirkDef> AscensionChoices(UndeadRecipe r, int seed)
        {
            var rng = new System.Random(r.uid * 7919 + r.soulLevel * 31 + seed);
            var boons = ContentLibrary.Quirks.Values.Where(q => q.isBoon).ToList();
            var picks = new List<QuirkDef>();
            while (picks.Count < 3 && boons.Count > 0)
            {
                var b = boons.Pick(rng);
                boons.Remove(b);
                picks.Add(b);
            }
            return picks;
        }

        public static string Ascend(UndeadRecipe r, QuirkDef boon)
        {
            if (r.pendingAscensions <= 0) return "";
            r.pendingAscensions--;
            r.boons.Add(boon.Id);
            Sfx(a => a.sfxAscend, 1f);
            return r.name + " ascends to " + r.Title + " and gains " + boon.Name + "!";
        }

        // ---------------- Transmigration and fusion ----------------
        public static string Transmigrate(UndeadRecipe r, Corpse c)
        {
            if (c.remains != null) return "That body still holds a soul.";
            foreach (var g in r.grafts) Run.AddPart(g);
            string old = r.Species.Name;
            Render(new Corpse { speciesId = r.speciesId, grade = r.grade, vigor = r.vigor, floor = Run.floor }, false);
            r.grafts.Clear();
            r.speciesId = c.speciesId;
            r.grade = c.grade;
            r.vigor = c.vigor;
            Run.cart.Remove(c);
            Sfx(a => a.sfxInfuse);
            return r.name + "'s soul leaves the " + old + " for a " + c.Label + ". Its grafts are back in your satchel.";
        }

        public static string Fuse(UndeadRecipe target, UndeadRecipe sac)
        {
            if (target == sac) return "";
            if (sac.HasQuirk("remembers")) return sac.name + " remembers its name and refuses to be consumed.";
            bool binder = Run.school == School.Soulbinder;
            double pool = sac.essenceInvested * (binder ? 0.9 : 0.6) + 4 * Balance.RewardScale(Run.floor);
            int gained = 0;
            while (pool >= Balance.SoulCost(target.soulLevel))
            {
                pool -= Balance.SoulCost(target.soulLevel);
                target.essenceInvested += Balance.SoulCost(target.soulLevel);
                LevelUp(target);
                gained++;
            }
            Run.essence += pool;
            var got = new List<string>();
            for (int k = 0; k < (binder ? 2 : 1); k++)
            {
                var options = new List<string>();
                foreach (var x in sac.runes) if (!target.runes.Contains(x)) options.Add("rune:" + x);
                foreach (var x in sac.grafts) { var gd = ContentLibrary.GetGraft(x); if (gd != null && StatResolver.CanFitGraft(target, gd)) options.Add("graft:" + x); }
                if (options.Count == 0) break;
                var pick = options.Pick(Rng);
                var id = pick.Substring(pick.IndexOf(':') + 1);
                if (pick.StartsWith("rune:")) { target.runes.Add(id); got.Add(ContentLibrary.GetRune(id).Name); }
                else { target.grafts.Add(id); sac.grafts.Remove(id); got.Add(ContentLibrary.GetGraft(id).Name); }
            }
            string inherited = got.Count > 0 ? " and inherits " + string.Join(" and ", got) : "";
            foreach (var g in sac.grafts) Run.AddPart(g);
            target.kills += sac.kills;
            Run.legion.Remove(sac);
            Sfx(a => a.sfxInfuse);
            return target.name + " devours " + sac.name + ", gaining " + gained + " Soul Levels" + inherited + ".";
        }

        // ---------------- Scrapping ----------------
        public const double ScrapGraftChance = 0.6, ScrapRuneChance = 0.4;
        const double ScrapEnchantRefund = 0.4, ScrapSoulRefund = 0.5, ScrapRaiseRefund = 0.5;

        /// <summary>The guaranteed part of scrapping: half the raise cost and soul essence, 40% of each enchant's cost.</summary>
        public class ScrapRefund
        {
            public double bone, flesh, ichor, essence;
            public Dictionary<Element, double> elements = new Dictionary<Element, double>();
        }

        public static ScrapRefund ScrapValue(UndeadRecipe r)
        {
            var v = new ScrapRefund();
            var t = r.Type;
            double m = RaiseCostMult(t) * ScrapRaiseRefund;
            v.bone = t.costBone * m; v.flesh = t.costFlesh * m; v.ichor = t.costIchor * m;
            v.essence = t.costEssence * m + r.essenceInvested * ScrapSoulRefund;
            double scale = Math.Max(1, Balance.RewardScale(Run.floor) * 0.3);
            for (int k = 0; k < r.enchants.Count; k++)
            {
                var e = ContentLibrary.GetEnchant(r.enchants[k]);
                if (e == null || e.element == Element.None) continue;
                double refund = e.essenceCost * (1 + k) * scale * ScrapEnchantRefund; // what it cost when it was the (k+1)th enchant
                v.elements[e.element] = (v.elements.TryGetValue(e.element, out var x) ? x : 0) + refund;
            }
            return v;
        }

        public static string ScrapText(ScrapRefund v)
        {
            var parts = new List<string>();
            if (v.bone > 0.05) parts.Add(Num.F(v.bone) + " Bone");
            if (v.flesh > 0.05) parts.Add(Num.F(v.flesh) + " Flesh");
            if (v.ichor > 0.05) parts.Add(Num.F(v.ichor) + " Ichor");
            if (v.essence > 0.05) parts.Add(Num.F(v.essence) + " soul essence");
            foreach (var kv in v.elements) parts.Add(Num.F(kv.Value) + " " + kv.Key + " essence");
            return parts.Count == 0 ? "nothing" : string.Join(", ", parts);
        }

        /// <summary>Why this undead can't be scrapped, or null if it can.</summary>
        public static string ScrapBlocked(UndeadRecipe r)
        {
            if (r == null || !Run.legion.Contains(r)) return "Select an undead first.";
            if (Run.legion.Count <= 1) return "It is your last servant. You would face the dark alone.";
            return null;
        }

        /// <summary>Breaks an undead down. Raise cost, soul essence and enchants come back in part; grafts and runes may survive; the body is rendered.</summary>
        public static string Scrap(UndeadRecipe r)
        {
            var blocked = ScrapBlocked(r);
            if (blocked != null) { Sfx(a => a.sfxDenied, 0.6f); return blocked; }

            var v = ScrapValue(r);
            Run.bone += v.bone; Run.flesh += v.flesh; Run.ichor += v.ichor; Run.essence += v.essence;
            foreach (var kv in v.elements) Run.AddElem(kv.Key, kv.Value);

            var saved = new List<string>();
            int lost = 0;
            foreach (var g in r.grafts)
            {
                if (Rng.NextDouble() < ScrapGraftChance) { Run.AddPart(g); saved.Add(ContentLibrary.GetGraft(g)?.Name ?? g); }
                else lost++;
            }
            foreach (var id in r.runes)
            {
                if (Rng.NextDouble() < ScrapRuneChance) { Run.AddRune(id); saved.Add(ContentLibrary.GetRune(id)?.Name ?? id); }
                else lost++;
            }

            string body = Render(new Corpse { speciesId = r.speciesId, grade = r.grade, vigor = r.vigor, floor = Run.floor }, false);
            Run.legion.Remove(r);
            Sfx(a => a.sfxRender, 0.8f);

            string msg = "Scrapped " + r.name + ": " + ScrapText(v) + ".";
            if (saved.Count > 0) msg += " Salvaged " + string.Join(", ", saved) + ".";
            if (lost > 0) msg += " " + lost + " part" + (lost > 1 ? "s" : "") + " broke.";
            msg += " " + body.Replace("Rendered", "The body:");
            if (r.fromPhylactery) msg += " Its soul is gone from the Phylactery forever.";
            return msg;
        }

        // ---------------- Scrapping the fallen (worse: the body is broken) ----------------
        public const double FallenGraftChance = 0.3, FallenRuneChance = 0.15;
        const double FallenSoulRefund = 0.2, FallenEnchantRefund = 0.15, FallenBodyValue = 0.5;

        /// <summary>The guaranteed part of scrapping remains: 20% of infused essence and 15% of enchant costs. No raise-cost refund.</summary>
        public static ScrapRefund FallenScrapValue(UndeadRecipe r)
        {
            var v = new ScrapRefund { essence = r.essenceInvested * FallenSoulRefund };
            double scale = Math.Max(1, Balance.RewardScale(Run.floor) * 0.3);
            for (int k = 0; k < r.enchants.Count; k++)
            {
                var e = ContentLibrary.GetEnchant(r.enchants[k]);
                if (e == null || e.element == Element.None) continue;
                double refund = e.essenceCost * (1 + k) * scale * FallenEnchantRefund;
                v.elements[e.element] = (v.elements.TryGetValue(e.element, out var x) ? x : 0) + refund;
            }
            return v;
        }

        /// <summary>Breaks down a fallen undead's remains for a poor return, removing it from the Fallen list for good.</summary>
        public static string ScrapFallen(Corpse c)
        {
            if (c == null || c.remains == null || !Run.fallen.Contains(c)) { Sfx(a => a.sfxDenied, 0.6f); return "Those remains are gone."; }
            var r = c.remains;
            var v = FallenScrapValue(r);
            Run.essence += v.essence;
            foreach (var kv in v.elements) Run.AddElem(kv.Key, kv.Value);

            var saved = new List<string>();
            int lost = 0;
            foreach (var g in r.grafts)
            {
                if (Rng.NextDouble() < FallenGraftChance) { Run.AddPart(g); saved.Add(ContentLibrary.GetGraft(g)?.Name ?? g); }
                else lost++;
            }
            foreach (var id in r.runes)
            {
                if (Rng.NextDouble() < FallenRuneChance) { Run.AddRune(id); saved.Add(ContentLibrary.GetRune(id)?.Name ?? id); }
                else lost++;
            }

            // the broken body renders at half value
            double b0 = Run.bone, f0 = Run.flesh, i0 = Run.ichor;
            var ev = new Dictionary<Element, double>(Run.elements);
            Render(new Corpse { speciesId = r.speciesId, grade = r.grade, vigor = r.vigor, floor = Run.floor }, false);
            Run.bone = b0 + (Run.bone - b0) * FallenBodyValue;
            Run.flesh = f0 + (Run.flesh - f0) * FallenBodyValue;
            Run.ichor = i0 + (Run.ichor - i0) * FallenBodyValue;
            foreach (var kv in Run.elements.ToList())
            {
                double before = ev.TryGetValue(kv.Key, out var x) ? x : 0;
                Run.elements[kv.Key] = before + (kv.Value - before) * FallenBodyValue;
            }
            double gb = Run.bone - b0, gf = Run.flesh - f0, gi = Run.ichor - i0;

            Run.fallen.Remove(c);
            Sfx(a => a.sfxRender, 0.7f);
            string msg = "Scrapped the remains of " + r.name + ": " + ScrapText(v) + ".";
            if (saved.Count > 0) msg += " Salvaged " + string.Join(", ", saved) + ".";
            if (lost > 0) msg += " " + lost + " part" + (lost > 1 ? "s" : "") + " broke.";
            msg += " The body: +" + Num.F(gb) + " Bone, +" + Num.F(gf) + " Flesh, +" + Num.F(gi) + " Ichor.";
            if (r.fromPhylactery) msg += " Its soul is gone from the Phylactery forever.";
            return msg;
        }

        public static string FallenScrapPreview(UndeadRecipe r)
        {
            var chance = new List<string>();
            foreach (var g in r.grafts) chance.Add((ContentLibrary.GetGraft(g)?.Name ?? g) + " " + (int)(FallenGraftChance * 100) + "%");
            foreach (var x in r.runes) chance.Add((ContentLibrary.GetRune(x)?.Name ?? x) + " " + (int)(FallenRuneChance * 100) + "%");
            return "Scrap the remains (worse than scrapping a living undead: the body is broken).\n" +
                   "Guaranteed: " + ScrapText(FallenScrapValue(r)) + ", and the body rendered at half value.\n" +
                   "By chance: " + (chance.Count == 0 ? "nothing, no grafts or runes" : string.Join(", ", chance)) + ".\n" +
                   "Lost: Soul Level " + r.soulLevel + ", quirks, boons, the rest." + (r.fromPhylactery ? "\nThis is a Phylactery soul: it will be gone forever." : "");
        }

        // ---------------- Scavenging ----------------
        public static string Render(Corpse c, bool removeFromCart = true)
        {
            var sp = c.Species;
            double scale = Balance.GradeMult(c.grade) * Math.Max(1, c.vigor) / Math.Max(1, Balance.CorpseVigor(1));
            double rs = Math.Max(scale, Balance.RewardScale(c.floor) * Balance.GradeMult(c.grade));
            double b = sp.renderBone * rs * (Run.school == School.Bonecaller ? 1.5 : 1.0);
            double f = sp.renderFlesh * rs;
            double i = sp.renderIchor * rs;
            Run.bone += b; Run.flesh += f; Run.ichor += i;
            if (sp.dropElement != Element.None) Run.AddElem(sp.dropElement, 1.5 * rs);
            if (removeFromCart) { Run.cart.Remove(c); Sfx(a => a.sfxRender, 0.7f); }
            return "Rendered " + c.Label + ": +" + Num.F(b) + " Bone, +" + Num.F(f) + " Flesh, +" + Num.F(i) + " Ichor.";
        }

        public static double BurnValue(Corpse c) => 4 * Balance.RewardScale(c.floor) * Balance.GradeMult(c.grade) * c.Species.size;

        public static string Burn(Corpse c)
        {
            double e = BurnValue(c);
            Run.essence += e;
            Run.cart.Remove(c);
            Sfx(a => a.sfxBurn, 0.5f);
            return "Burned " + c.Label + " on the pyre: +" + Num.F(e) + " soul essence.";
        }

        public static string Harvest(Corpse c)
        {
            var sp = c.Species;
            if (sp.harvestGrafts.Count == 0) return Render(c);
            int n = c.grade >= CorpseGrade.Heroic ? 2 : 1;
            var got = new List<string>();
            for (int k = 0; k < n; k++)
            {
                var id = sp.harvestGrafts.Pick(Rng);
                if (ContentLibrary.GetGraft(id) == null) continue;
                Run.AddPart(id);
                got.Add(ContentLibrary.GetGraft(id).Name);
            }
            // leftovers render at half value
            Run.bone += sp.renderBone * 0.5 * Balance.RewardScale(c.floor);
            Run.flesh += sp.renderFlesh * 0.5 * Balance.RewardScale(c.floor);
            Run.cart.Remove(c);
            Sfx(a => a.sfxRender, 0.7f);
            return "Harvested " + string.Join(", ", got) + " from the " + c.Label + ".";
        }

        public static string RuneFromFragments()
        {
            if (Run.runeFragments < 3) return "Need 3 rune fragments.";
            Run.runeFragments -= 3;
            var r = RandomRune(Rng);
            Run.AddRune(r.Id);
            Sfx(a => a.sfxCraft);
            return "The fragments fuse into a " + r.Name + ".";
        }

        public static RuneDef RandomRune(System.Random rng)
        {
            var list = ContentLibrary.Runes.Values.ToList();
            double total = list.Sum(r => 4.0 - r.rarity);
            double x = rng.NextDouble() * total;
            foreach (var r in list)
            {
                x -= 4.0 - r.rarity;
                if (x <= 0) return r;
            }
            return list[0];
        }

        public static string UnlockRandomType()
        {
            var locked = ContentLibrary.Types.Values.Where(t => !t.hidden && !Run.unlockedTypes.Contains(t.Id)).ToList();
            if (locked.Count == 0)
            {
                Run.runeFragments += 2;
                return "A tome of rituals you already know. You tear out 2 rune fragments.";
            }
            var t = locked.Pick(Rng);
            Run.unlockedTypes.Add(t.Id);
            return "Tome found: you learn to raise the " + t.Name + "!";
        }

        // ---------------- Necromancer ----------------
        public static string UpgradeNecro(string which)
        {
            switch (which)
            {
                case "vitality":
                {
                    double c = NecroCost("vitality");
                    if (Run.flesh < c) return "Need " + Num.F(c) + " Flesh.";
                    Run.flesh -= c; Run.vitality++;
                    return "Your body hardens with stolen flesh (Vitality " + Run.vitality + ").";
                }
                case "command":
                {
                    double c = NecroCost("command");
                    if (Run.ichor < c) return "Need " + Num.F(c) + " Ichor.";
                    Run.ichor -= c; Run.commandLevel++;
                    return "Your will over the dead grows (Command " + Num.F(Run.Command) + ").";
                }
                case "spell":
                {
                    double c = NecroCost("spell");
                    if (Run.bone < c) return "Need " + Num.F(c) + " Bone.";
                    Run.bone -= c; Run.spellLevel++;
                    return "Your spells grow crueler (Spellcraft " + Run.spellLevel + ").";
                }
                case "cart":
                {
                    double c = NecroCost("cart");
                    if (Run.bone < c) return "Need " + Num.F(c) + " Bone.";
                    Run.bone -= c; Run.cartLevel++;
                    return "The Bone Cart grows (" + Run.CartCapacity + " slots).";
                }
            }
            return "";
        }

        public static double NecroCost(string which)
        {
            switch (which)
            {
                case "vitality": return Balance.NecroUpgradeCost(Run.vitality);
                case "command": return Balance.NecroUpgradeCost(Run.commandLevel) * 0.6;
                case "spell": return Balance.NecroUpgradeCost(Run.spellLevel);
                case "cart": return Balance.CartUpgradeCost(Run.cartLevel);
            }
            return 0;
        }

        // ---------------- Enemies ----------------
        public class EnemySpec
        {
            public UndeadRecipe recipe;
            public bool elite, boss, hunter;
            public double powerMult = 1;
        }

        public static EnemySpec MakeEnemy(int floor, double dread, bool elite, bool boss, bool hunter, System.Random rng)
        {
            var pool = ContentLibrary.SpeciesForFloor(floor);
            SpeciesDef sp;
            if (boss)
            {
                var big = pool.Where(s => s.size >= 1.2f).ToList();
                sp = big.Count > 0 ? big.Pick(rng) : pool.Pick(rng);
            }
            else sp = pool.Pick(rng);

            var min = boss ? (floor >= 10 ? CorpseGrade.Heroic : CorpseGrade.Pristine) : elite ? CorpseGrade.Pristine : CorpseGrade.Rotten;
            var grade = Balance.RollGrade(rng, floor, dread, min);
            var r = new UndeadRecipe
            {
                uid = -rng.Next(1, 1 << 30),
                name = sp.Name,
                speciesId = sp.Id,
                typeId = ContentLibrary.LivingType,
                grade = grade,
                vigor = Balance.EnemyPower(floor, dread),
            };
            int extras = (elite ? 1 : 0) + (boss ? (floor >= 10 ? 2 : 1) : 0) + (floor > 15 ? 1 : 0) + (floor > 35 ? 1 : 0);
            for (int i = 0; i < extras; i++)
            {
                if (rng.NextDouble() < 0.5 && sp.harvestGrafts.Count > 0)
                {
                    var g = sp.harvestGrafts.Pick(rng);
                    if (ContentLibrary.GetGraft(g) != null) r.grafts.Add(g);
                }
                else
                {
                    var e = ContentLibrary.Enchants.Values.ToList().Pick(rng);
                    if (!r.enchants.Contains(e.Id)) r.enchants.Add(e.Id);
                }
            }
            if (ContentLibrary.IsCorrupted(floor)) r.runes.Add(RandomRune(rng).Id);
            var spec = new EnemySpec { recipe = r, elite = elite, boss = boss, hunter = hunter };
            spec.powerMult = boss ? 1.0 : elite ? 1.0 : 1.0;
            if (hunter) r.name = "Dread Hunter " + sp.Name;
            if (elite) r.name = "Elite " + sp.Name;
            if (boss) r.name = BossName(rng) + " the " + sp.Name;
            return spec;
        }

        static readonly string[] BossNames = { "Gorvath", "Mother Skrell", "Ulgrim", "The Pale Warden", "Hask", "Vorna", "Old Gnaw", "Sister Ember", "Malkor", "Tidecaller Ysh" };
        static string BossName(System.Random rng) => BossNames[rng.Next(BossNames.Length)];

        // ---------------- Map ----------------
        public static List<NodeType> RollChoices(int floor, System.Random rng)
        {
            if (floor % 5 == 0) return new List<NodeType> { NodeType.Boss };
            var weights = new Dictionary<NodeType, double>
            {
                { NodeType.Fight, 40 }, { NodeType.Elite, floor >= 3 ? 12 : 0 }, { NodeType.Graveyard, 15 },
                { NodeType.Shrine, 9 }, { NodeType.Ossuary, 8 }, { NodeType.Altar, floor >= 2 ? 7 : 0 }, { NodeType.Market, 8 },
            };
            var result = new List<NodeType>();
            int guard = 0;
            while (result.Count < 3 && guard++ < 100)
            {
                double total = weights.Values.Sum();
                double x = rng.NextDouble() * total;
                foreach (var kv in weights)
                {
                    x -= kv.Value;
                    if (x > 0) continue;
                    if (!result.Contains(kv.Key) || kv.Key == NodeType.Fight) result.Add(kv.Key);
                    break;
                }
            }
            if (!result.Contains(NodeType.Fight) && !result.Contains(NodeType.Elite)) result[0] = NodeType.Fight;
            return result;
        }

        public static string NodeName(NodeType n)
        {
            switch (n)
            {
                case NodeType.Fight: return "Skirmish";
                case NodeType.Elite: return "Elite Hunt";
                case NodeType.Boss: return "Boss Lair";
                case NodeType.Graveyard: return "Graveyard";
                case NodeType.Shrine: return "Rune Shrine";
                case NodeType.Ossuary: return "Ossuary";
                case NodeType.Altar: return "Cursed Altar";
                case NodeType.Market: return "Bone Market";
            }
            return n.ToString();
        }

        public static string NodeDescription(NodeType n)
        {
            switch (n)
            {
                case NodeType.Fight: return "Fight the locals. Corpses for everyone.";
                case NodeType.Elite: return "Tough enemies. Pristine or better corpses, and maybe a tome.";
                case NodeType.Boss: return "A boss with its retinue. Guaranteed rune and a Pristine+ corpse (Heroic+ from floor 10).";
                case NodeType.Graveyard: return "Dig up bodies. Sometimes the guardians notice.";
                case NodeType.Shrine: return "Take one of three runes.";
                case NodeType.Ossuary: return "Claim one of three ready-made undead.";
                case NodeType.Altar: return "Sacrifice a minion to mutate another.";
                case NodeType.Market: return "Trade materials for parts, fragments and tomes.";
            }
            return "";
        }
    }
}
