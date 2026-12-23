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

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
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

        void Shot(string name)
        {
            var path = Path.Combine(dir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("NecroAutoShot: " + path);
        }
    }
}
