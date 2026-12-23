using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Necro
{
    public enum GameScreen { Menu, Map, Battle, Scavenge, Event, Workbench, GameOver }

    /// <summary>Owns the run and moves between screens: Map > node > Scavenge/Event > Workbench > Descend.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;

        public MetaSave meta;
        public RunState run;
        public GameScreen screen = GameScreen.Menu;
        public BattleManager battle;

        // menu choices
        public School chosenSchool = School.Bonecaller;
        public int chosenSoul = -1;

        // per-node state
        public bool nodeDone;
        public readonly List<Corpse> scavenge = new List<Corpse>();
        public readonly List<string> nodeReport = new List<string>();
        public List<RuneDef> shrineChoices = new List<RuneDef>();
        public List<UndeadRecipe> ossuaryChoices = new List<UndeadRecipe>();
        bool graveyardPending;

        // game over
        public bool soulStored;
        public string gameOverText = "";

        Camera cam;

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            ContentLibrary.Init();
            meta = MetaSave.Load();
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.transform.position = new Vector3(0, 0.4f, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.03f, 0.04f);
            if (GetComponent<GameUI>() == null) gameObject.AddComponent<GameUI>();
            AudioManager.Ensure(gameObject);
            HitchLog.Ensure(gameObject);
            NecroAutoShot.StartIfRequested(gameObject);
        }

        // ---------------- run lifecycle ----------------
        public void StartRun()
        {
            run = new RunState
            {
                school = chosenSchool,
                rng = new System.Random(Environment.TickCount),
            };
            foreach (var t in ContentLibrary.Types.Values) if (t.startUnlocked) run.unlockedTypes.Add(t.Id);

            run.bone = 25; run.flesh = 15; run.ichor = 4; run.essence = 20;

            var starter = Crafting.NewRecipe("human", "skeleton", CorpseGrade.Fresh, 1, run.rng);
            starter.name = "Rattlebones";
            run.legion.Add(starter);

            if (chosenSoul >= 0 && chosenSoul < meta.phylactery.Count)
            {
                var soul = meta.phylactery[chosenSoul];
                meta.phylactery.RemoveAt(chosenSoul);
                meta.Save();
                soul.uid = run.nextUid++;
                soul.speciesId = "human";
                soul.grade = CorpseGrade.Fresh;
                soul.vigor = 1;
                soul.grafts.Clear();
                soul.fromPhylactery = true;
                run.legion.Add(soul);
                run.Log(soul.name + " is drawn from the Phylactery into a fresh body. If it is lost this run, it is gone forever.");
            }
            chosenSoul = -1;

            run.cart.Add(new Corpse { speciesId = "human", grade = CorpseGrade.Fresh, vigor = 1, floor = 1 });
            run.cart.Add(new Corpse { speciesId = "rat", grade = CorpseGrade.Fresh, vigor = 1, floor = 1 });

            switch (run.school)
            {
                case School.Bonecaller: run.bone += 25; break;
                case School.Plaguelord:
                    starter.enchants.Add("plague");
                    run.AddElem(Element.Plague, 15);
                    break;
                case School.Soulbinder: run.essence += 40; break;
                case School.Fleshweaver:
                    var g = ContentLibrary.Grafts.Values.ToList();
                    run.AddPart(g.Pick(run.rng).Id);
                    run.AddPart(g.Pick(run.rng).Id);
                    break;
            }

            meta.totalRuns++;
            meta.Save();
            run.Log("Your descent begins. Floor 1: " + ContentLibrary.BiomeName(1) + ".");
            run.choices = Crafting.RollChoices(1, run.rng);
            nodeDone = false;
            screen = GameScreen.Map;
        }

        public void ChooseNode(NodeType n)
        {
            run.currentNode = n;
            nodeReport.Clear();
            scavenge.Clear();
            switch (n)
            {
                case NodeType.Fight:
                case NodeType.Elite:
                case NodeType.Boss:
                    StartBattle(n, 1.0);
                    break;
                case NodeType.Graveyard:
                    graveyardPending = true;
                    if (run.rng.NextDouble() < 0.3)
                    {
                        nodeReport.Add("The graveyard's guardians wake!");
                        StartBattle(NodeType.Fight, 0.6);
                    }
                    else FinishGraveyard();
                    break;
                case NodeType.Shrine:
                    shrineChoices = new List<RuneDef>();
                    for (int i = 0; i < 3; i++) shrineChoices.Add(Crafting.RandomRune(run.rng));
                    screen = GameScreen.Event;
                    break;
                case NodeType.Ossuary:
                    ossuaryChoices = new List<UndeadRecipe>();
                    for (int i = 0; i < 3; i++) ossuaryChoices.Add(MakeOssuaryUndead());
                    screen = GameScreen.Event;
                    break;
                default:
                    screen = GameScreen.Event;
                    break;
            }
        }

        UndeadRecipe MakeOssuaryUndead()
        {
            var sp = ContentLibrary.SpeciesForFloor(run.floor).Pick(run.rng);
            var types = ContentLibrary.Types.Values.Where(t => !t.hidden).ToList();
            var grade = Balance.RollGrade(run.rng, run.floor + 3, run.dread, CorpseGrade.Fresh);
            var r = Crafting.NewRecipe(sp.Id, types.Pick(run.rng).Id, grade, Balance.CorpseVigor(run.floor), run.rng);
            r.uid = 0;
            r.soulLevel = run.floor / 2 + run.rng.Next(0, 3);
            if (sp.harvestGrafts.Count > 0 && run.rng.NextDouble() < 0.7)
            {
                var g = ContentLibrary.GetGraft(sp.harvestGrafts.Pick(run.rng));
                if (g != null && StatResolver.CanFitGraft(r, g)) r.grafts.Add(g.Id);
            }
            if (run.rng.NextDouble() < 0.3) r.runes.Add(Crafting.RandomRune(run.rng).Id);
            return r;
        }

        public void TakeOssuary(UndeadRecipe r)
        {
            r.uid = run.nextUid++;
            run.legion.Add(r);
            run.Log("You claim " + r.name + ", a " + r.Describe + ".");
            meta.Discover("type:" + r.typeId);
            OpenWorkbench(true);
        }

        public void TakeShrineRune(RuneDef r)
        {
            run.AddRune(r.Id);
            run.Log("The shrine yields a " + r.Name + ".");
            OpenWorkbench(true);
        }

        void FinishGraveyard()
        {
            graveyardPending = false;
            int n = 3 + (int)(run.dread / 25);
            var pool = ContentLibrary.SpeciesForFloor(run.floor);
            for (int i = 0; i < n; i++)
            {
                var sp = pool.Pick(run.rng);
                scavenge.Add(new Corpse
                {
                    speciesId = sp.Id,
                    grade = Balance.RollGrade(run.rng, run.floor, run.dread, CorpseGrade.Rotten),
                    vigor = Balance.CorpseVigor(run.floor),
                    floor = run.floor,
                });
            }
            run.dread += 5;
            nodeReport.Add("You dig up " + n + " bodies.");
            screen = GameScreen.Scavenge;
        }

        public void StartBattle(NodeType n, double countMult)
        {
            var specs = new List<Crafting.EnemySpec>();
            int count = Math.Max(1, (int)Math.Round(Balance.EnemyCount(run.floor) * countMult));
            if (n == NodeType.Elite)
            {
                int elites = 1 + run.floor / 12;
                for (int i = 0; i < elites; i++) specs.Add(Crafting.MakeEnemy(run.floor, run.dread, true, false, false, run.rng));
                count = Math.Max(1, count / 2);
            }
            if (n == NodeType.Boss)
            {
                specs.Add(Crafting.MakeEnemy(run.floor, run.dread, false, true, false, run.rng));
                count = Math.Max(2, count / 2);
            }
            for (int i = 0; i < count; i++) specs.Add(Crafting.MakeEnemy(run.floor, run.dread, false, false, false, run.rng));

            var go = new GameObject("Battle");
            battle = go.AddComponent<BattleManager>();
            battle.Begin(run, n, specs);
            Time.timeScale = 1f;
            screen = GameScreen.Battle;
        }

        public void OnBattleEnd(BattleManager b)
        {
            Time.timeScale = 1f;
            if (!b.victory)
            {
                foreach (var r in b.fallenRecipes)
                {
                    run.legion.Remove(r);
                    run.fallen.Add(new Corpse { speciesId = r.speciesId, grade = r.grade, vigor = r.vigor, floor = run.floor, remains = r });
                }
                foreach (var r in b.destroyed) run.legion.Remove(r);
                EndRun("Your necromancer was torn apart on floor " + run.floor + ".");
                Destroy(b.gameObject);
                battle = null;
                return;
            }

            b.CollapseTemps();
            foreach (var fc in b.corpses) scavenge.Add(fc.data);
            foreach (var r in b.fallenRecipes)
            {
                run.legion.Remove(r);
                run.fallen.Add(new Corpse { speciesId = r.speciesId, grade = r.grade, vigor = r.vigor, floor = run.floor, remains = r });
                nodeReport.Add(r.name + " fell. Its remains are carried back for rebuilding.");
            }
            foreach (var r in b.destroyed)
            {
                run.legion.Remove(r);
                nodeReport.Add(r.name + "'s body was destroyed. Its soul is lost forever.");
            }
            nodeReport.Insert(0, "Victory in " + b.time.ToString("0") + "s. +" + Num.F(b.essenceGained) + " soul essence.");

            if (b.node == NodeType.Boss)
            {
                run.bossesKilled++;
                run.bonusCommand += 1;
                var rune = Crafting.RandomRune(run.rng);
                run.AddRune(rune.Id);
                nodeReport.Add("The boss drops a " + rune.Name + ". Your Command grows by 1.");
                nodeReport.Add(Crafting.UnlockRandomType());
                run.runeFragments += 1;
            }
            else if (b.node == NodeType.Elite)
            {
                if (run.rng.NextDouble() < 0.5) nodeReport.Add(Crafting.UnlockRandomType());
                run.runeFragments += 1;
                nodeReport.Add("+1 rune fragment.");
            }

            Destroy(b.gameObject);
            battle = null;
            if (graveyardPending) FinishGraveyard();
            else screen = GameScreen.Scavenge;
        }

        public void LeaveScavenge()
        {
            int rotted = scavenge.Count;
            scavenge.Clear();
            if (rotted > 0) run.Log(rotted + " corpses were left to rot.");
            OpenWorkbench(true);
        }

        public void DigDeeper()
        {
            run.dread += 12;
            var sp = ContentLibrary.SpeciesForFloor(run.floor).Pick(run.rng);
            var c = new Corpse { speciesId = sp.Id, grade = Balance.RollGrade(run.rng, run.floor, run.dread, CorpseGrade.Rotten), vigor = Balance.CorpseVigor(run.floor), floor = run.floor };
            scavenge.Add(c);
            nodeReport.Add("You dig deeper and find a " + c.Label + ". Dread rises.");
        }

        public void OpenWorkbench(bool afterNode)
        {
            nodeDone = afterNode;
            screen = GameScreen.Workbench;
        }

        public void CloseWorkbench()
        {
            if (nodeDone) Descend();
            else screen = GameScreen.Map;
        }

        public void Descend()
        {
            run.floor++;
            run.dread *= Balance.DreadDecayPerFloor;
            meta.bestFloor = Math.Max(meta.bestFloor, run.floor);
            meta.Save();
            if ((run.floor - 1) % 10 == 0) run.Log("You enter " + ContentLibrary.BiomeName(run.floor) + ".");
            run.choices = Crafting.RollChoices(run.floor, run.rng);
            nodeDone = false;
            screen = GameScreen.Map;
        }

        // ---------------- end of run ----------------
        public void EndRun(string why)
        {
            gameOverText = why;
            soulStored = false;
            meta.bestFloor = Math.Max(meta.bestFloor, run.floor);
            meta.lastRunSummary = "Floor " + run.floor + ", " + run.kills + " kills, " + run.bossesKilled + " bosses";
            meta.Save();
            screen = GameScreen.GameOver;
        }

        public double SoulSurvivalChance => Math.Min(0.95, 0.35 + run.floor * 0.02);

        public List<UndeadRecipe> StorableSouls()
        {
            var list = new List<UndeadRecipe>(run.legion);
            foreach (var c in run.fallen) if (c.remains != null) list.Add(c.remains);
            return list.Distinct().ToList();
        }

        public string StoreSoul(UndeadRecipe r)
        {
            soulStored = true;
            if (run.rng.NextDouble() > SoulSurvivalChance)
            {
                meta.Save();
                return r.name + "'s soul shatters as it is pulled into the Phylactery. It is gone.";
            }
            var copy = r.Clone();
            copy.runsSurvived++;
            copy.pendingAscensions = Math.Max(0, copy.pendingAscensions);
            meta.phylactery.Add(copy);
            while (meta.phylactery.Count > MetaSave.PhylacterySlots) meta.phylactery.RemoveAt(0);
            meta.Save();
            return r.name + " (Soul Level " + r.soulLevel + ") is sealed in the Phylactery.";
        }

        public void BackToMenu()
        {
            run = null;
            screen = GameScreen.Menu;
            if (cam != null) cam.backgroundColor = new Color(0.05f, 0.03f, 0.04f);
        }

        public void SetSpeed(float s) => Time.timeScale = s;
    }
}
