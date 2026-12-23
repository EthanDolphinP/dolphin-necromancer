using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Necro
{
    /// <summary>
    /// Test helper, only active with the command-line flag  -necroShot &lt;folder&gt;.
    /// Plays a short scripted session (menu, map, a fight with every spell) and saves screenshots,
    /// then quits. Used to check the art, effects and skin in a real build without anyone clicking.
    /// </summary>
    public class NecroAutoShot : MonoBehaviour
    {
        string dir;
        float worst, worstEver;

        // frame-time watchdog: logs any frame over 100 ms with the screen it happened on
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Time.frameCount < 10) return;
            worst = Mathf.Max(worst, dt);
            worstEver = Mathf.Max(worstEver, dt);
            if (dt > 0.1f && GameManager.I != null) Debug.Log("NecroAutoShot: slow frame " + (dt * 1000f).ToString("0") + " ms on " + GameManager.I.screen);
        }

        public static void StartIfRequested(GameObject host)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "-necroShot") continue;
                var shot = host.AddComponent<NecroAutoShot>();
                shot.dir = args[i + 1];
                return;
            }
        }

        int errors;

        void OnEnable() => Application.logMessageReceived += CountErrors;
        void OnDisable() => Application.logMessageReceived -= CountErrors;

        void CountErrors(string msg, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            errors++;
            Debug.Log("NecroAutoShot: ERROR seen: " + msg);
        }

        static object Field(object o, string name) => o.GetType().GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(o);
        static void SetField(object o, string name, object v) => o.GetType().GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(o, v);

        static string Stats(Resolved r) =>
            "HP " + r.stats[Stat.MaxHP].ToString("0.0") + " Atk " + r.stats[Stat.Attack].ToString("0.0") + " Move " + r.stats[Stat.MoveSpeed].ToString("0.00") +
            " Dodge " + r.stats[Stat.Dodge].ToString("0.0") + " Power " + r.Power.ToString("0.0");

        /// <summary>-necroSpecies: species, fits, grafting multipliers, every school's start, and one battle.</summary>
        IEnumerator SpeciesTest()
        {
            var gm = GameManager.I;
            var ui = FindObjectOfType<GameUI>();
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Snap("s1-menu");

            // every school starts cleanly
            foreach (School s in Enum.GetValues(typeof(School)))
            {
                gm.chosenSchool = s;
                if (s == School.Warlord) { yield return null; yield return Snap("s1b-menu-warlord"); }
                gm.StartRun();
                var run = gm.run;
                Debug.Log("NecroAutoShot: school " + s + ": legion [" + string.Join(", ", run.legion.Select(r => r.name + " (" + r.Describe + ", fit " + ContentLibrary.FitLabel(StatResolver.Resolve(r).fit) + ", slots " + r.TotalRuleSlots() + ", " + Stats(StatResolver.Resolve(r)) + ")")) +
                          "], cart " + run.cart.Count + " (" + string.Join(", ", run.cart.Select(c => c.Species.Name)) + ") cap " + run.CartCapacity +
                          ", command " + run.Command + ", types " + string.Join("/", run.unlockedTypes) + ", bone " + run.bone + " flesh " + run.flesh + " ichor " + run.ichor + " essence " + run.essence +
                          ", parts " + run.parts.Values.Sum() + ", infuse x" + Crafting.InfuseMult + ", skeleton cost " + Crafting.CostText(ContentLibrary.GetType("skeleton")) + ", zombie cost " + Crafting.CostText(ContentLibrary.GetType("zombie")));
                yield return null;
                gm.BackToMenu();
                yield return null;
            }

            // a Bonecaller run with a spider and an ogre
            gm.chosenSchool = School.Bonecaller;
            gm.StartRun();
            var rn = gm.run;
            foreach (var ty in ContentLibrary.Types.Values) if (!ty.hidden) rn.unlockedTypes.Add(ty.Id);
            rn.bone = rn.flesh = rn.ichor = rn.essence = 500;
            var spiderC = new Corpse { speciesId = "spider", grade = CorpseGrade.Fresh, vigor = 1, floor = 1 };
            var ogreC = new Corpse { speciesId = "ogre", grade = CorpseGrade.Fresh, vigor = 1, floor = 1 };
            rn.cart.Add(spiderC); rn.cart.Add(ogreC);

            // Raise tab with the ogre corpse selected and Lich chosen: shows the Poor fit
            gm.OpenWorkbench(false);
            SetField(ui, "tab", Enum.Parse(Field(ui, "tab").GetType(), "Raise"));
            SetField(ui, "selectedCorpse", rn.cart.IndexOf(ogreC));
            SetField(ui, "selectedType", "lich");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Snap("s2-raise-ogre-lich");

            Debug.Log("NecroAutoShot: " + Crafting.Raise(spiderC, ContentLibrary.GetType("ghoul")));
            var spider = rn.legion[rn.legion.Count - 1];
            Debug.Log("NecroAutoShot: " + Crafting.Raise(ogreC, ContentLibrary.GetType("lich")));
            var ogre = rn.legion[rn.legion.Count - 1];
            var human = rn.legion[0];
            foreach (var r in new[] { spider, ogre, human })
            {
                var res = StatResolver.Resolve(r);
                Debug.Log("NecroAutoShot: fit " + r.Describe + " = " + res.fit + " (" + ContentLibrary.FitLabel(res.fit) + "), archetype " + res.archetype + ", perks " + string.Join("/", res.perks) +
                          ", abilities " + string.Join("/", res.abilities.Keys.Select(a => a + " x" + res.Pot(a).ToString("0.##"))) + ", " + Stats(res) + "; nature: " + ContentLibrary.NatureLine(r.Species) + "; fits: " + ContentLibrary.FitsLine(r.Species));
            }

            // the same spider legs on the spider and on a human
            rn.AddPart("spider_legs", 3);
            rn.AddPart("ogre_fist", 2);
            rn.AddPart("extra_skull", 1);
            var legs = ContentLibrary.GetGraft("spider_legs");
            var sBefore = StatResolver.Resolve(spider);
            var hBefore = StatResolver.Resolve(human);
            Debug.Log("NecroAutoShot: graft on spider -> " + Crafting.AddGraft(spider, "spider_legs"));
            Debug.Log("NecroAutoShot: graft on human -> " + Crafting.AddGraft(human, "spider_legs"));
            var sAfter = StatResolver.Resolve(spider);
            var hAfter = StatResolver.Resolve(human);
            Debug.Log("NecroAutoShot: spider legs on spider (mult " + StatResolver.PartMult(spider, legs).ToString("0.##") + "): move " + sBefore.stats[Stat.MoveSpeed].ToString("0.00") + " -> " + sAfter.stats[Stat.MoveSpeed].ToString("0.00") +
                      ", dodge " + sBefore.stats[Stat.Dodge].ToString("0.0") + " -> " + sAfter.stats[Stat.Dodge].ToString("0.0") + ", poison x" + sBefore.Pot(Ability.Poison).ToString("0.##") + " -> x" + sAfter.Pot(Ability.Poison).ToString("0.##"));
            Debug.Log("NecroAutoShot: spider legs on human (mult " + StatResolver.PartMult(human, legs).ToString("0.##") + "): move " + hBefore.stats[Stat.MoveSpeed].ToString("0.00") + " -> " + hAfter.stats[Stat.MoveSpeed].ToString("0.00") +
                      ", dodge " + hBefore.stats[Stat.Dodge].ToString("0.0") + " -> " + hAfter.stats[Stat.Dodge].ToString("0.0"));
            var fist = ContentLibrary.GetGraft("ogre_fist");
            Debug.Log("NecroAutoShot: ogre fist mult on ogre " + StatResolver.PartMult(ogre, fist).ToString("0.##") + ", on human " + StatResolver.PartMult(human, fist).ToString("0.##") +
                      "; extra skull mult on ogre " + StatResolver.PartMult(ogre, ContentLibrary.GetGraft("extra_skull")).ToString("0.##"));

            // Graft tab for the spider, sorted by Move, then filtered to Arm
            SetField(ui, "selectedUid", spider.uid);
            SetField(ui, "tab", Enum.Parse(Field(ui, "tab").GetType(), "Graft"));
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Snap("s3-graft-spider");
            SetField(ui, "partSort", Enum.Parse(Field(ui, "partSort").GetType(), "Stat"));
            SetField(ui, "sortStat", 4);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Snap("s4-graft-sorted-move");
            SetField(ui, "socketFilter", (int)Socket.Arm);
            SetField(ui, "partSearch", "fist");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Snap("s5-graft-filtered");
            SetField(ui, "socketFilter", -1);
            SetField(ui, "partSearch", "");
            SetField(ui, "partSort", Enum.Parse(Field(ui, "partSort").GetType(), "Name"));
            SetField(ui, "selectedUid", ogre.uid);
            SetField(ui, "tab", Enum.Parse(Field(ui, "tab").GetType(), "Enchant"));
            SetField(ui, "legionSort", Enum.Parse(Field(ui, "legionSort").GetType(), "Power"));
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Snap("s6-enchant-ogre");
            SetField(ui, "legionSort", Enum.Parse(Field(ui, "legionSort").GetType(), "Order"));

            // fights in three biomes with a mixed legion, so every archetype and many perks get used on both sides
            int fightNo = 0;
            foreach (var floor in new[] { 14, 44, 54 })
            {
                fightNo++;
                rn.legion.Clear();
                rn.legion.Add(spider); rn.legion.Add(ogre);
                double vig = Balance.EnemyPower(floor, 0) * 1.4;
                foreach (var sp in new[] { "rat", "rat", "rat", "goblin", "goblin", "goblin", "wolf", "troll", "yeti", "bat", "harpy", "drake", "deep_one", "kraken_spawn", "eyestalker", "angel", "paladin", "scorpion", "ice_mantis" })
                {
                    var r = Crafting.NewRecipe(sp, sp == "eyestalker" || sp == "angel" ? "lich" : sp == "paladin" ? "revenant" : "skeleton", CorpseGrade.Pristine, vig, rn.rng);
                    r.soulLevel = floor / 3;
                    rn.legion.Add(r);
                }
                spider.vigor = ogre.vigor = vig; spider.soulLevel = ogre.soulLevel = floor / 3;
                rn.floor = floor; rn.dread = 0; rn.commandLevel = 10;
                gm.scavenge.Clear(); gm.nodeReport.Clear();
                gm.ChooseNode(fightNo == 2 ? NodeType.Elite : NodeType.Fight);
                yield return new WaitForSecondsRealtime(1.5f);
                var b = gm.battle;
                if (b != null)
                {
                    var arches = b.legion.Where(u => !u.isNecro).GroupBy(u => u.arch).Select(g => g.Key + " " + g.Count());
                    Debug.Log("NecroAutoShot: fight " + fightNo + " floor " + floor + " legion archetypes: " + string.Join(", ", arches) + "; enemies: " + string.Join(", ", b.enemies.Select(e => e.recipe.Species.Name + "/" + e.arch)));
                }
                gm.SetSpeed(2f);
                float t = 0;
                while (gm.screen == GameScreen.Battle && t < 75f)
                {
                    t += 0.5f;
                    yield return new WaitForSecondsRealtime(0.5f);
                    if (Mathf.Approximately(t, 3f)) yield return Snap("s7-battle-" + fightNo);
                }
                gm.SetSpeed(1f);
                Debug.Log("NecroAutoShot: fight " + fightNo + " ended on " + gm.screen + " after " + t + "s real (" + (b != null ? b.time.ToString("0") : "?") + "s game), legion " + rn.legion.Count + ", report: " + string.Join(" | ", gm.nodeReport) + ", errors so far " + errors);
                if (gm.screen == GameScreen.GameOver) break;
                if (gm.screen == GameScreen.Battle && b != null) { b.over = true; b.victory = true; gm.OnBattleEnd(b); }
                yield return new WaitForSecondsRealtime(0.5f);
                if (fightNo == 1 && gm.screen == GameScreen.Scavenge) yield return Snap("s9-scavenge");
                if (gm.screen == GameScreen.Scavenge) gm.LeaveScavenge();
            }

            Debug.Log("NecroAutoShot: species test done, errors " + errors);
            Debug.Log("NecroAutoShot done");
            Application.Quit();
        }

        /// <summary>-necroFallen: a minion dies in a real fight, then its remains are scrapped from the Fallen list.</summary>
        IEnumerator FallenTest()
        {
            var gm = GameManager.I;
            var ui = FindObjectOfType<GameUI>();
            yield return new WaitForSecondsRealtime(2.5f);
            gm.chosenSchool = School.Bonecaller;
            gm.StartRun();
            var rn = gm.run;
            for (int k = 0; k < 6; k++) rn.legion.Add(Crafting.NewRecipe("human", "skeleton", CorpseGrade.Heroic, 3, rn.rng));
            var victim = Crafting.NewRecipe("spider", "zombie", CorpseGrade.Fresh, 1, rn.rng);
            victim.name = "Testvictim";
            victim.grafts.Add("spider_legs"); victim.grafts.Add("rat_tail");
            victim.runes.Add("hunger"); victim.runes.Add("marrow");
            victim.enchants.Add("plague");
            victim.essenceInvested = 100; victim.soulLevel = 8;
            rn.legion.Add(victim);
            gm.ChooseNode(NodeType.Fight);
            yield return new WaitForSecondsRealtime(1f);
            var b = gm.battle;
            var vu = b.legion.FirstOrDefault(u => u.recipe == victim);
            var foe = b.enemies.FirstOrDefault();
            if (vu != null) vu.TakeDamage(1e9, foe);
            gm.SetSpeed(4f);
            float t = 0;
            while (gm.screen == GameScreen.Battle && t < 40f) { t += 0.25f; yield return new WaitForSecondsRealtime(0.25f); }
            gm.SetSpeed(1f);
            if (gm.screen == GameScreen.Scavenge) gm.LeaveScavenge();
            var remains = rn.fallen.FirstOrDefault(c => c.remains == victim);
            Debug.Log("NecroAutoShot: fallen after fight: " + string.Join(", ", rn.fallen.Select(c => c.remains.name)) + "; victim in fallen " + (remains != null) + ", in legion " + rn.legion.Contains(victim) + ", in soul list " + gm.StorableSouls().Contains(victim));
            if (remains == null) { Debug.Log("NecroAutoShot: victim was not in Fallen (destroyed?), adding it by hand"); remains = new Corpse { speciesId = victim.speciesId, grade = victim.grade, vigor = victim.vigor, floor = rn.floor, remains = victim }; rn.legion.Remove(victim); rn.fallen.Add(remains); }
            // two more fallen for Scrap all
            for (int k = 0; k < 2; k++)
            {
                var r = Crafting.NewRecipe("rat", "skeleton", CorpseGrade.Fresh, 1, rn.rng);
                r.essenceInvested = 20;
                rn.fallen.Add(new Corpse { speciesId = r.speciesId, grade = r.grade, vigor = r.vigor, floor = rn.floor, remains = r });
            }
            gm.OpenWorkbench(false);
            SetField(ui, "leftScroll", new Vector2(0, 5000));
            yield return null;
            yield return Snap("f1-fallen-list");
            SetField(ui, "fallenArmed", remains);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Snap("f2-fallen-confirm");
            Debug.Log("NecroAutoShot: preview: " + Crafting.FallenScrapPreview(victim).Replace("\n", " | "));
            string before = "bone " + rn.bone.ToString("0.0") + " flesh " + rn.flesh.ToString("0.0") + " ichor " + rn.ichor.ToString("0.0") + " essence " + rn.essence.ToString("0.0") + " plague " + rn.Elem(Element.Plague).ToString("0.0") + " parts " + rn.parts.Values.Sum() + " runes " + rn.runes.Values.Sum();
            string msg = Crafting.ScrapFallen(remains);
            string after = "bone " + rn.bone.ToString("0.0") + " flesh " + rn.flesh.ToString("0.0") + " ichor " + rn.ichor.ToString("0.0") + " essence " + rn.essence.ToString("0.0") + " plague " + rn.Elem(Element.Plague).ToString("0.0") + " parts " + rn.parts.Values.Sum() + " runes " + rn.runes.Values.Sum();
            SetField(ui, "fallenArmed", null);
            Debug.Log("NecroAutoShot: scrap fallen -> " + msg);
            Debug.Log("NecroAutoShot: before [" + before + "] after [" + after + "]; victim in fallen " + rn.fallen.Contains(remains) + ", in soul list " + gm.StorableSouls().Contains(victim) + ", fallen left " + rn.fallen.Count);
            // compare: living scrap of an identical undead
            var twin = victim.Clone(); twin.uid = rn.nextUid++; rn.legion.Add(twin);
            Debug.Log("NecroAutoShot: living scrap would give " + Crafting.ScrapText(Crafting.ScrapValue(twin)) + " vs fallen " + Crafting.ScrapText(Crafting.FallenScrapValue(victim)));
            rn.legion.Remove(twin);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Snap("f3-after-scrap");
            SetField(ui, "fallenAllArmed", true);
            SetField(ui, "leftScroll", new Vector2(0, 5000));
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Snap("f4-scrap-all-confirm");
            int n = 0;
            foreach (var f in rn.fallen.ToList()) { Crafting.ScrapFallen(f); n++; }
            SetField(ui, "fallenAllArmed", false);
            Debug.Log("NecroAutoShot: scrap all -> " + n + " scrapped, fallen left " + rn.fallen.Count);
            gm.EndRun("test");
            Debug.Log("NecroAutoShot: soul list at game over: " + string.Join(", ", gm.StorableSouls().Select(r => r.name)));
            yield return Snap("f5-gameover");
            Debug.Log("NecroAutoShot: fallen test done, errors " + errors);
            Debug.Log("NecroAutoShot done");
            Application.Quit();
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-necroFallen") >= 0) { yield return FallenTest(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-necroMenuOnly") >= 0)
            {
                yield return new WaitForSecondsRealtime(2.5f);
                var m = GameManager.I.meta;
                Debug.Log("NecroAutoShot: product " + Application.productName + ", phylactery: " + string.Join(", ", m.phylactery.Select(r => r.name)) + ", best floor " + m.bestFloor + ", runs " + m.totalRuns + ", codex " + m.codex.Count);
                yield return Snap("menu");
                Debug.Log("NecroAutoShot done");
                Application.Quit();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-necroSpecies") >= 0) { yield return SpeciesTest(); yield break; }
            var gm = GameManager.I;
            yield return new WaitForSecondsRealtime(2.5f);
            Shot("1-menu");
            yield return new WaitForSecondsRealtime(0.5f);

            gm.StartRun();
            yield return new WaitForSecondsRealtime(1.5f);
            Shot("2-map");
            yield return new WaitForSecondsRealtime(0.5f);

            // a fight with a bigger legion so there is plenty on screen
            for (int k = 0; k < 18; k++)
                gm.run.legion.Add(Crafting.NewRecipe(k % 2 == 0 ? "human" : "rat", "skeleton", CorpseGrade.Pristine, 2, gm.run.rng));
            gm.ChooseNode(NodeType.Fight);
            yield return new WaitForSecondsRealtime(2.2f);
            Shot("3-battle");

            var b = gm.battle;
            if (b != null)
            {
                b.mana = b.maxMana;
                b.CastRally();
                b.CastBoneShield();
                yield return new WaitForSecondsRealtime(0.35f);
                Shot("4-spells");
                float wait = 0;
                while (b != null && b.corpses.Count < 2 && wait < 12f) { wait += 0.25f; yield return new WaitForSecondsRealtime(0.25f); }
                if (b != null)
                {
                    b.mana = b.maxMana;
                    b.CastRaiseFallen();
                    yield return new WaitForSecondsRealtime(0.6f);
                    Shot("5-raise");
                    b.mana = b.maxMana;
                    b.CastCorpseExplosion();
                    yield return new WaitForSecondsRealtime(0.25f);
                    Shot("6-explosion");
                }
            }
            Debug.Log("NecroAutoShot: live effects " + FxSpawner.LiveCount + ", music " + (AudioManager.I != null ? "on" : "off"));
            yield return new WaitForSecondsRealtime(6f);
            Shot("7-later");
            yield return new WaitForSecondsRealtime(0.5f);

            // finish the fight, then the after-fight screens and a few timed descents
            for (int floor = 0; floor < 6; floor++)
            {
                if (gm.screen == GameScreen.Map) { gm.ChooseNode(NodeType.Fight); }
                float t = 0;
                gm.SetSpeed(4f);
                while (gm.screen == GameScreen.Battle && t < 60f) { t += 0.25f; yield return new WaitForSecondsRealtime(0.25f); }
                gm.SetSpeed(1f);
                if (gm.screen == GameScreen.GameOver) { Debug.Log("NecroAutoShot: run ended"); break; }
                if (gm.screen == GameScreen.Scavenge)
                {
                    yield return new WaitForSecondsRealtime(0.8f);
                    if (floor == 0) Shot("8-scavenge");
                    yield return new WaitForSecondsRealtime(0.3f);
                    gm.LeaveScavenge();
                }
                if (gm.screen == GameScreen.Workbench)
                {
                    yield return new WaitForSecondsRealtime(0.8f);
                    if (floor == 0) Shot("9-workbench");
                    yield return new WaitForSecondsRealtime(0.3f);
                    if (floor == 0)
                    {
                        // time every workbench tab, and the stat resolver on its own
                        var ui = FindObjectOfType<GameUI>();
                        var f = typeof(GameUI).GetField("tab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (ui != null && f != null)
                        {
                            foreach (var v in Enum.GetValues(f.FieldType))
                            {
                                f.SetValue(ui, v);
                                yield return null;
                                worst = 0f;
                                yield return new WaitForSecondsRealtime(1f);
                                Debug.Log("NecroAutoShot: tab " + v + " worst frame " + (worst * 1000f).ToString("0") + " ms");
                                if (v.ToString() == "Doctrine") Shot("9b-doctrine");
                                if (v.ToString() == "Graft") Shot("9c-graft");
                            }
                            // scrap test: dress up the selected minion, preview, arm, then scrap
                            var run = gm.run;
                            var victim = run.legion[0];
                            foreach (var g in ContentLibrary.Grafts.Keys.Take(2)) victim.grafts.Add(g);
                            foreach (var x in ContentLibrary.Runes.Keys.Take(2)) victim.runes.Add(x);
                            foreach (var x in ContentLibrary.Enchants.Keys.Take(1)) victim.enchants.Add(x);
                            victim.essenceInvested = 60; victim.soulLevel = 5;
                            typeof(GameUI).GetField("selectedUid", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(ui, victim.uid);
                            f.SetValue(ui, Enum.Parse(f.FieldType, "Scrap"));
                            yield return new WaitForSecondsRealtime(0.5f);
                            Shot("9d-scrap");
                            typeof(GameUI).GetField("scrapArmedUid", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(ui, victim.uid);
                            yield return new WaitForSecondsRealtime(0.5f);
                            Shot("9e-scrap-confirm");
                            int legionBefore = run.legion.Count;
                            string before = "bone " + run.bone.ToString("0.0") + " flesh " + run.flesh.ToString("0.0") + " ichor " + run.ichor.ToString("0.0") + " essence " + run.essence.ToString("0.0") + " parts " + run.parts.Values.Sum();
                            string msg = Crafting.Scrap(victim);
                            string after = "bone " + run.bone.ToString("0.0") + " flesh " + run.flesh.ToString("0.0") + " ichor " + run.ichor.ToString("0.0") + " essence " + run.essence.ToString("0.0") + " parts " + run.parts.Values.Sum();
                            Debug.Log("NecroAutoShot: scrap -> " + msg);
                            Debug.Log("NecroAutoShot: scrap before [" + before + "] after [" + after + "] legion " + legionBefore + " -> " + run.legion.Count + ", still in legion: " + run.legion.Contains(victim));
                            yield return new WaitForSecondsRealtime(0.5f);
                            Shot("9f-after-scrap");
                            f.SetValue(ui, Enum.GetValues(f.FieldType).GetValue(0));
                        }
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        for (int k = 0; k < 100; k++) foreach (var r in gm.run.legion) StatResolver.Resolve(r);
                        Debug.Log("NecroAutoShot: Resolve x" + (100 * gm.run.legion.Count) + " took " + sw.ElapsedMilliseconds + " ms");
                    }
                    if (Array.IndexOf(Environment.GetCommandLineArgs(), "-necroClickTest") >= 0)
                    {
                        // wait for a real click on the Descend button (sent from outside), and time it
                        Debug.Log("NecroAutoShot: waiting for click");
                        float r0 = Time.realtimeSinceStartup;
                        int f0 = Time.frameCount;
                        worst = 0f;
                        while (gm.screen == GameScreen.Workbench && Time.realtimeSinceStartup - r0 < 25f) yield return null;
                        Debug.Log("NecroAutoShot: click test, screen " + gm.screen + " after " + (Time.realtimeSinceStartup - r0).ToString("0.00") + " s, worst frame " + (worst * 1000f).ToString("0") + " ms");
                        worst = 0f;
                        yield return new WaitForSecondsRealtime(3f);
                        Debug.Log("NecroAutoShot: click test, worst frame in the 3 s after " + (worst * 1000f).ToString("0") + " ms, fps " + ((Time.frameCount - f0) / (Time.realtimeSinceStartup - r0)).ToString("0"));
                        Shot("11-after-click");
                        yield return new WaitForSecondsRealtime(0.5f);
                        Application.Quit();
                        yield break;
                    }
                    float t0 = Time.realtimeSinceStartup;
                    gm.CloseWorkbench();
                    float call = Time.realtimeSinceStartup - t0;
                    worst = 0f;
                    yield return new WaitForSecondsRealtime(2f);
                    Debug.Log("NecroAutoShot: descend to floor " + gm.run.floor + " took " + (call * 1000f).ToString("0") + " ms, worst frame after " + (worst * 1000f).ToString("0") + " ms, screen " + gm.screen + ", legion " + gm.run.legion.Count);
                    if (floor == 0) Shot("10-map");
                }
                if (gm.screen != GameScreen.Map) { Debug.Log("NecroAutoShot: stopped at " + gm.screen); break; }
            }
            Debug.Log("NecroAutoShot: worst frame overall " + (worstEver * 1000f).ToString("0") + " ms");
            Debug.Log("NecroAutoShot done");
            Application.Quit();
        }

        IEnumerator Snap(string name)
        {
            Shot(name);
            yield return new WaitForEndOfFrame();
            yield return null;
        }

        void Shot(string name)
        {
            var path = Path.Combine(dir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("NecroAutoShot: " + path);
        }
    }
}
