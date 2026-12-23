using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Necro
{
    /// <summary>
    /// All screens, drawn with Unity's immediate-mode GUI so the game needs no prefabs or canvases.
    /// Swap for uGUI or UI Toolkit later; the game logic does not depend on this class.
    /// </summary>
    public partial class GameUI : MonoBehaviour
    {
        GameManager gm => GameManager.I;
        RunState run => gm.run;

        const float RefW = 1600, RefH = 900;
        float W, H, scale;

        GUIStyle title, h1, h2, label, small, wrap, button, bigButton, box, panel, tabOn, tabOff, centered, rich, schoolOn, schoolOff, tiny, tinyOn, tipStyle;
        Texture2D texPanel, texBox, texButton, texButtonHover, texBar, texWhite;
        bool stylesReady;
        bool showHelp;
        string lastMessage = "";
        float lastMessageT;

        static readonly Color Bone = new Color(0.92f, 0.88f, 0.78f);
        static readonly Color BloodRed = new Color(0.75f, 0.1f, 0.1f);
        static readonly Color Sickly = new Color(0.55f, 0.95f, 0.6f);
        static readonly Color Muted = new Color(0.6f, 0.55f, 0.52f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.35f);

        static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        void Styles()
        {
            if (stylesReady) return;
            stylesReady = true;
            texPanel = Tex(new Color(0.07f, 0.05f, 0.06f, 0.94f));
            texBox = Tex(new Color(0.13f, 0.09f, 0.1f, 0.95f));
            texButton = Tex(new Color(0.24f, 0.12f, 0.13f, 1f));
            texButtonHover = Tex(new Color(0.42f, 0.14f, 0.14f, 1f));
            texBar = Tex(new Color(0.18f, 0.18f, 0.18f, 1f));
            texWhite = Tex(Color.white);

            label = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true };
            label.normal.textColor = Bone;
            small = new GUIStyle(label) { fontSize = 13 };
            small.normal.textColor = Muted;
            wrap = new GUIStyle(label) { wordWrap = true, fontSize = 15 };
            rich = new GUIStyle(wrap) { richText = true };
            centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            title = new GUIStyle(label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = BloodRed;
            h1 = new GUIStyle(label) { fontSize = 28, fontStyle = FontStyle.Bold };
            h1.normal.textColor = Bone;
            h2 = new GUIStyle(label) { fontSize = 19, fontStyle = FontStyle.Bold };
            h2.normal.textColor = Gold;

            button = new GUIStyle(GUI.skin.button) { fontSize = 15, richText = true, wordWrap = true, padding = new RectOffset(8, 8, 4, 4) };
            button.normal.background = texButton;
            button.hover.background = texButtonHover;
            button.active.background = texButtonHover;
            button.normal.textColor = Bone;
            button.hover.textColor = Color.white;
            button.active.textColor = Color.white;

            // Imported GUI skin (Bloodlines UI), 9-sliced; the flat colours above stay as the fallback.
            var A = NecroAssets.I;
            bool skinned = A != null && A.uiButton != null;
            var border = skinned ? new RectOffset(A.uiBorder, A.uiBorder, A.uiBorder, A.uiBorder) : null;
            if (skinned)
            {
                button.normal.background = A.uiButton;
                button.hover.background = Or(A.uiButtonHover, texButtonHover);
                button.active.background = Or(A.uiButtonActive, texButtonHover);
                button.focused.background = A.uiButton;
                button.border = border;
                button.padding = new RectOffset(7, 7, 5, 5); // keep labels on one line in narrow buttons (the frame art is thinner than the 9-slice border)
            }
            bigButton = new GUIStyle(button) { fontSize = 22, fontStyle = FontStyle.Bold };
            tabOff = new GUIStyle(button) { fontSize = 14 };
            tabOn = new GUIStyle(tabOff);
            tabOn.normal.background = skinned ? Or(A.uiButtonOn, texButtonHover) : texButtonHover;
            tabOn.normal.textColor = Gold;
            schoolOff = new GUIStyle(button) { fontSize = 13, alignment = TextAnchor.UpperLeft, wordWrap = true, padding = new RectOffset(12, 10, 9, 6) };
            schoolOn = new GUIStyle(schoolOff);
            schoolOn.normal.background = tabOn.normal.background;
            schoolOn.normal.textColor = Bone;
            tiny = new GUIStyle(tabOff) { fontSize = 12, padding = new RectOffset(5, 5, 3, 3), wordWrap = false };
            tinyOn = new GUIStyle(tabOn) { fontSize = 12, padding = new RectOffset(5, 5, 3, 3), wordWrap = false };

            box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(10, 10, 8, 8), richText = true, alignment = TextAnchor.UpperLeft, wordWrap = true, fontSize = 15 };
            box.normal.background = texBox;
            box.normal.textColor = Bone;
            panel = new GUIStyle(box);
            panel.normal.background = texPanel;
            tipStyle = new GUIStyle(box) { fontSize = 14, wordWrap = true, padding = new RectOffset(10, 10, 7, 7) };
            tipStyle.normal.background = Tex(new Color(0.04f, 0.03f, 0.05f, 0.97f));

            if (skinned)
            {
                if (A.uiBox != null) { box.normal.background = A.uiBox; box.border = border; box.padding = new RectOffset(14, 14, 10, 10); }
                if (A.uiPanel != null) { panel.normal.background = A.uiPanel; panel.border = new RectOffset(10, 10, 10, 10); }
            }
            if (A != null && A.uiFont != null)
            {
                h1.font = A.uiFont;
                h2.font = A.uiFont;
                bigButton.font = A.uiFont;
                bigButton.fontStyle = FontStyle.Normal;
                bigButton.fontSize = 20;
            }
            if (A != null && (A.uiTitleFont != null || A.uiFont != null))
            {
                title.font = A.uiTitleFont != null ? A.uiTitleFont : A.uiFont;
                title.fontStyle = FontStyle.Normal;
                title.fontSize = 78;
            }
        }

        static Texture2D Or(Texture2D a, Texture2D b) => a != null ? a : b;

        void Toast(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            lastMessage = msg;
            lastMessageT = 6f;
            run?.Log(msg);
            Changed();
        }

        /// <summary>Data changed mid-frame: abort this GUI pass so layout and repaint agree next frame.</summary>
        static void Changed() => GUIUtility.ExitGUI();

        void Update()
        {
            lastMessageT -= Time.unscaledDeltaTime;
        }

        void OnGUI()
        {
            if (gm == null) return;
            GUI.enabled = true;
            GUI.color = Color.white;
            Styles();
            scale = Mathf.Min(Screen.width / RefW, Screen.height / RefH);
            W = Screen.width / scale;
            H = Screen.height / scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));

            // A mouse-up that some control consumed is a button press (or slider release): play the click.
            // finally, because many buttons end the GUI pass early with ExitGUI.
            bool mouseUp = Event.current.type == EventType.MouseUp;
            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint) hoverTip = null;
            try
            {
                switch (gm.screen)
                {
                    case GameScreen.Menu: DrawMenu(); break;
                    case GameScreen.Map: DrawTopBar(); DrawMap(); break;
                    case GameScreen.Battle: DrawBattle(); break;
                    case GameScreen.Scavenge: DrawTopBar(); DrawScavenge(); break;
                    case GameScreen.Event: DrawTopBar(); DrawEvent(); break;
                    case GameScreen.Workbench: DrawTopBar(); DrawWorkbench(); break;
                    case GameScreen.GameOver: DrawGameOver(); break;
                }
            }
            finally
            {
                if (mouseUp && Event.current.type == EventType.Used && NecroAssets.I != null)
                    AudioManager.Play(NecroAssets.I.sfxClick, 0.6f, 0.04f);
            }

            CatchTip();
            if (repaint && !string.IsNullOrEmpty(hoverTip)) DrawTip(hoverTip);

            if (lastMessageT > 0 && gm.screen != GameScreen.Menu)
            {
                var c = GUI.color;
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(lastMessageT));
                GUI.Box(new Rect(W / 2 - 420, H - 64, 840, 50), lastMessage, box);
                GUI.color = c;
            }
        }

        // ---------------- tooltips ----------------
        string hoverTip;

        /// <summary>Call before leaving any scroll view or area: remembers the tooltip of the control under the mouse.</summary>
        void CatchTip()
        {
            if (Event.current.type == EventType.Repaint && !string.IsNullOrEmpty(GUI.tooltip)) hoverTip = GUI.tooltip;
        }

        void DrawTip(string tip)
        {
            var mp = Event.current.mousePosition;
            var content = new GUIContent(tip);
            float w = 420;
            float h = tipStyle.CalcHeight(content, w);
            float x = Mathf.Min(mp.x + 18, W - w - 8);
            float y = mp.y + 22 + h > H - 8 ? mp.y - h - 8 : mp.y + 22;
            GUI.Box(new Rect(x, y, w, h), content, tipStyle);
        }

        /// <summary>A layout label with a hover tooltip.</summary>
        void TipLabel(string text, string tip, GUIStyle st, params GUILayoutOption[] opts) => GUILayout.Label(new GUIContent(text, tip), st, opts);

        // ---------------- shared ----------------
        void Bar(Rect r, float frac, Color c)
        {
            GUI.DrawTexture(r, texBar);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), texWhite);
            GUI.color = old;
        }

        static string Col(string s, Color c) => "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + s + "</color>";

        void DrawTopBar()
        {
            if (run == null) return;
            GUI.Box(new Rect(0, 0, W, 44), "", panel);
            string elems = string.Join("  ", run.elements.Where(kv => kv.Value >= 0.5).Select(kv => kv.Key + " " + Num.F(kv.Value)));
            double ratio = run.LoadRatio;
            string load = Col("Command " + Num.F(run.Load) + "/" + Num.F(run.Command), ratio > 1.5 ? Color.red : ratio > 1 ? new Color(1f, 0.6f, 0.2f) : Sickly);
            string s = Col("Floor " + run.floor, Gold) + "  " + ContentLibrary.BiomeName(run.floor) +
                       "   |   Bone " + Num.F(run.bone) + "   Flesh " + Num.F(run.flesh) + "   Ichor " + Num.F(run.ichor) +
                       "   " + Col("Essence " + Num.F(run.essence), Sickly) + "   Fragments " + run.runeFragments +
                       "   |   " + load + "   " + Col("Dread " + run.dread.ToString("0"), run.dread > 30 ? Color.red : Muted) +
                       "   Cart " + run.CartUsed + "/" + run.CartCapacity;
            GUI.Label(new Rect(12, 10, W - 24, 26), s, label);
            if (elems.Length > 0) GUI.Label(new Rect(12, 46, W - 24, 22), "Elemental essence: " + elems, small);
        }

        string StatsBlock(Resolved r)
        {
            var s = r.stats;
            return "HP " + Num.F(s[Stat.MaxHP]) + "    Attack " + Num.F(s[Stat.Attack]) + "    Atk/s " + s[Stat.AttackSpeed].ToString("0.00") +
                   "\nMove " + s[Stat.MoveSpeed].ToString("0.0") + "    Range " + s[Stat.Range].ToString("0.0") + (r.ranged ? " (ranged)" : "") +
                   "\nArmor " + Num.Pct(s[Stat.Armor]) + "    Crit " + Num.Pct(s[Stat.Crit]) + "    Dodge " + Num.Pct(s[Stat.Dodge]) +
                   "\nLifesteal " + Num.Pct(s[Stat.Lifesteal]) + "    Regen " + s[Stat.Regen].ToString("0.#") + "%/s" +
                   "\n" + Col("Power " + Num.F(r.Power), Gold);
        }

        string ShortCard(UndeadRecipe r)
        {
            var res = StatResolver.Resolve(r);
            return "<b>" + r.name + "</b>  " + Col("Lv " + r.soulLevel, Sickly) + (r.pendingAscensions > 0 ? Col("  ASCEND!", Gold) : "") +
                   "\n" + r.Describe + "\n" + Col("Power " + Num.F(res.Power), Muted) + "   " + Col(ContentLibrary.FitLabel(res.fit) + " fit", ContentLibrary.FitColor(res.fit)) + Col("  " + res.archetype, Muted);
        }

        // ---------------- menu ----------------
        Vector2 menuScroll, phylScroll;

        void DrawMenu()
        {
            GUI.Box(new Rect(0, 0, W, H), "", panel);
            GUI.Label(new Rect(0, 30, W, 80), "DOLPHIN NECROMANCER", title);
            GUI.Label(new Rect(0, 105, W, 30), "Scavenge the dead. Stitch them together. Descend forever.", centered);

            // schools: a 4 x 2 grid across the top, the chosen one's starting kit underneath
            float gx = 40, gw = W - 80;
            float y = 145;
            GUI.Label(new Rect(gx, y, 500, 30), "Choose your school", h2);
            y += 32;
            var schools = (School[])Enum.GetValues(typeof(School));
            float cw = (gw - 3 * 10) / 4f, ch = 104;
            for (int i = 0; i < schools.Length; i++)
            {
                var s = schools[i];
                bool on = gm.chosenSchool == s;
                var rect = new Rect(gx + (i % 4) * (cw + 10), y + (i / 4) * (ch + 8), cw, ch);
                string txt = (on ? Col("> ", Gold) : "") + "<b>" + s + "</b>  " + Col(Schools.Tagline(s), on ? Gold : Muted) +
                             "\n" + string.Join("\n", Schools.Rules(s).Select(x => "- " + x));
                if (GUI.Button(rect, txt, on ? schoolOn : schoolOff)) { gm.chosenSchool = s; Changed(); }
            }
            y += 2 * (ch + 8);
            GUI.Label(new Rect(gx + 4, y, gw, 26), Col(gm.chosenSchool + ": ", Gold) + Schools.Kit(gm.chosenSchool), label);
            y += 36;

            float x = gx;
            GUI.Label(new Rect(x, y, 540, 30), "Records", h2);
            var m = gm.meta;
            GUI.Label(new Rect(x, y + 30, 540, 120),
                "Deepest floor: " + m.bestFloor + "    Runs: " + m.totalRuns +
                "\nCodex: " + m.CodexCount("species:") + " species, " + m.CodexCount("graft:") + " grafts, " + m.CodexCount("rune:") + " runes, " +
                m.CodexCount("type:") + " undead types, " + m.CodexCount("synergy:") + " synergies discovered" +
                (string.IsNullOrEmpty(m.lastRunSummary) ? "" : "\nLast run: " + m.lastRunSummary), wrap);

            float px = W / 2 + 20;
            float py = y;
            GUI.Label(new Rect(px, py, 600, 30), "Phylactery (bring one soul, at your own risk)", h2);
            py += 32;
            var phyl = new Rect(px, py, W - px - 40, H - 170 - py);
            if (m.phylactery.Count == 0)
                GUI.Label(new Rect(px, py, phyl.width, 60), "Empty. At the end of a run you may seal one soul here. It can be brought into a future run, but if it is lost there, it is gone.", wrap);
            GUILayout.BeginArea(phyl);
            phylScroll = GUILayout.BeginScrollView(phylScroll);
            for (int i = 0; i < m.phylactery.Count; i++)
            {
                var r = m.phylactery[i];
                bool on = gm.chosenSoul == i;
                string txt = "<b>" + r.name + "</b>  Soul Level " + r.soulLevel + "  " + r.Title + "\n" + r.runes.Count + " runes, " + r.enchants.Count + " enchants, " + r.kills + " kills, survived " + r.runsSurvived + " runs";
                if (GUILayout.Button((on ? Col("> ", Gold) : "") + txt, on ? tabOn : button, GUILayout.Height(50)))
                { gm.chosenSoul = on ? -1 : i; Changed(); }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            if (GUI.Button(new Rect(W / 2 - 160, H - 140, 320, 70), "BEGIN DESCENT", bigButton))
            { gm.StartRun(); Changed(); }
            if (GUI.Button(new Rect(W / 2 - 160, H - 60, 320, 40), showHelp ? "Hide how to play" : "How to play", button))
            { showHelp = !showHelp; Changed(); }

            DrawVolume(40, H - 150);

            if (showHelp)
            {
                var r = new Rect(W / 2 - 520, 140, 1040, H - 300);
                GUI.Box(r, "", panel);
                GUILayout.BeginArea(new Rect(r.x + 20, r.y + 16, r.width - 40, r.height - 32));
                menuScroll = GUILayout.BeginScrollView(menuScroll);
                GUILayout.Label(HelpText, rich);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
        }

        void DrawVolume(float x, float y)
        {
            var am = AudioManager.I;
            if (am == null) return;
            GUI.Label(new Rect(x, y, 300, 28), "Volume", h2);
            y += 32;
            float m = VolumeRow(x, ref y, "Master", am.master);
            float mu = VolumeRow(x, ref y, "Music", am.music);
            float s = VolumeRow(x, ref y, "Effects", am.sfx);
            am.SetVolumes(m, mu, s);
        }

        float VolumeRow(float x, ref float y, string name, float v)
        {
            GUI.Label(new Rect(x, y, 80, 22), name, small);
            v = GUI.HorizontalSlider(new Rect(x + 80, y + 6, 200, 16), v, 0f, 1f);
            GUI.Label(new Rect(x + 292, y, 60, 22), (v * 100).ToString("0") + "%", small);
            y += 26;
            return v;
        }

        const string HelpText =
            "<b>The loop</b>\nEach floor you pick a path: fights, graveyards, shrines, ossuaries, altars or the Bone Market. After it you visit the <b>Workbench</b>, then descend. Every 5th floor is a boss; every 10th a new biome. The run only ends when your necromancer dies.\n\n" +
            "<b>Fighting</b>\nBattles play themselves. You set each minion's <b>doctrine</b> (rules checked top to bottom), control speed, and cast spells: Corpse Explosion, Raise Fallen, Bone Shield and Rally. Enemies pick targets with a weighted roll, so luck matters.\n\n" +
            "<b>Command</b>\nEvery minion adds Command load. Over your Command, rules start failing; far over it, minions go berserk. Raise Command at the Workbench with Ichor, Rune of Leadership, and by killing bosses.\n\n" +
            "<b>Scavenging</b>\nAfter a fight, every corpse is a choice: <b>Take</b> it in the Bone Cart to raise or transmigrate into, <b>Harvest</b> its parts for grafts, <b>Render</b> it into Bone, Flesh, Ichor and elemental essence, or <b>Burn</b> it for soul essence. What you leave rots.\n\n" +
            "<b>Crafting</b>\nAn undead is a corpse (species, grade, depth) + undead type + grafts + runes + enchants + quirks + soul level. Tags on every part unlock hidden synergies (try 3 Spirit, 3 Bone, 2 Big, Poison + Swarm...). Going over a body's Stability is allowed but may mutate it. An undead you no longer want can be <b>scrapped</b> (Scrap tab): half its raising cost and infused essence come back, part of its enchants' cost, and each graft or rune may survive. Fallen undead can be scrapped too (Scrap next to Rebuild in the Fallen list), for much less: a fifth of their essence, a little of their enchants, a poor chance for each part, and the broken body at half value.\n\n" +
            "<b>Species matter</b>\nEvery species has an archetype (how it fights: Assassins dash in and back off while poison works, Tanks draw attacks and hold the line, Flyers flank the back line, Swarmers surround, and so on), one or two innate perks, and its own feel for grafts: a spider has eight legs already, so leg grafts take at half strength, while an ogre's arms take x1.5. Some tags take better on some bodies (rats love Poison, ogres love Big). Each species also fits some undead types better than others: a Great fit gets more of the type's upsides and fewer of its downsides, a Poor fit the reverse. The Raise tab, corpse lines and the stat card show all of this; hover them for details. Enemies of a species fight the same way.\n\n" +
            "<b>Schools</b>\nYour school changes the rules for the whole run: a skeleton horde, plague that recruits, mutation-lovers, soul feeders, corpse collectors, beast tamers, spirit callers or a warlord with a huge army. Each starts with its own legion.\n\n" +
            "<b>Workbench tips</b>\nGraft, Rune and Enchant lists can be sorted (by name, socket, Stability, tag, or by what they would add to the selected undead), filtered by socket and tag, and searched. Every entry shows the change it would make in green and red. The legion and Bone Cart can be sorted too.\n\n" +
            "<b>Growth never caps</b>\nInfuse soul essence to raise Soul Level forever. Every 25 levels a minion ascends and picks a boon. Transmigrate a favourite soul into a better, deeper corpse to keep it competitive.\n\n" +
            "<b>Dread</b>\nDread rises the longer you fight and dig. It strengthens enemies and summons hunters that go for you, but improves corpse quality. It fades as you descend.\n\n" +
            "<b>Phylactery</b>\nWhen a run ends you may seal one soul. Deeper runs make it more likely to survive. Bring it into a later run, but if it dies for good there, it is lost.";

        // ---------------- map ----------------
        void DrawMap()
        {
            float y = 80;
            GUI.Label(new Rect(40, y, W - 80, 40), "Floor " + run.floor + ": choose your path", h1);
            y += 50;
            int n = run.choices.Count;
            float cw = 360, gap = 30;
            float x = (W - (n * cw + (n - 1) * gap)) / 2;
            for (int i = 0; i < n; i++)
            {
                var node = run.choices[i];
                var r = new Rect(x + i * (cw + gap), y, cw, 200);
                string extra = node == NodeType.Boss ? "\n\n" + Col("Floor " + run.floor + " boss", Color.red) : "";
                if (GUI.Button(r, "<size=26><b>" + Crafting.NodeName(node) + "</b></size>\n\n" + Crafting.NodeDescription(node) + extra, button))
                {
                    gm.ChooseNode(node);
                    Changed();
                }
            }
            y += 230;

            if (GUI.Button(new Rect(W / 2 - 150, y, 300, 50), "Open Workbench", bigButton))
            {
                gm.OpenWorkbench(false);
                Changed();
            }
            y += 70;

            GUI.Label(new Rect(40, y, 700, 30), "Your legion (" + run.legion.Count + ")", h2);
            GUI.Label(new Rect(W / 2 + 40, y, 700, 30), "Chronicle", h2);
            y += 32;
            float lx = 40, ly = y;
            foreach (var r in run.legion.Take(12))
            {
                GUI.Box(new Rect(lx, ly, 340, 70), ShortCard(r), box);
                lx += 350;
                if (lx > W / 2 - 300) { lx = 40; ly += 76; }
            }
            var logRect = new Rect(W / 2 + 40, y, W / 2 - 80, H - y - 80);
            GUI.Box(logRect, string.Join("\n", run.log.Skip(Math.Max(0, run.log.Count - 14))), box);
        }

        // ---------------- battle ----------------
        void DrawBattle()
        {
            var b = gm.battle;
            if (b == null) return;
            var cam = Camera.main;

            // floating combat text
            if (cam != null)
            {
                var style = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                foreach (var t in b.texts)
                {
                    var sp = cam.WorldToScreenPoint(t.pos);
                    float gx = sp.x / scale, gy = (Screen.height - sp.y) / scale;
                    style.fontSize = (int)(16 * t.size);
                    var c = t.color;
                    c.a = Mathf.Clamp01(t.t * 2);
                    var shadow = new Color(0, 0, 0, c.a);
                    style.normal.textColor = shadow;
                    GUI.Label(new Rect(gx - 99, gy - 11, 200, 24), t.text, style);
                    style.normal.textColor = c;
                    GUI.Label(new Rect(gx - 100, gy - 12, 200, 24), t.text, style);
                }
            }

            // top bar
            GUI.Box(new Rect(0, 0, W, 44), "", panel);
            string load = b.loadRatio > 1
                ? Col("OVERLOADED x" + b.loadRatio.ToString("0.00") + ": rules fail " + (Balance.RuleFailChance(b.loadRatio) * 100).ToString("0") + "%" + (b.loadRatio > 1.5 ? ", berserk risk" : ""), Color.red)
                : Col("Command OK (" + (b.loadRatio * 100).ToString("0") + "%)", Sickly);
            string hdr = Col("Floor " + run.floor + " " + Crafting.NodeName(b.node), Gold) + "    Legion " + (b.legion.Count - 1) + "  vs  Enemies " + b.enemies.Count +
                         "    " + load + "    " + Col("Dread " + run.dread.ToString("0"), run.dread > 30 ? Color.red : Muted) +
                         "    " + b.time.ToString("0") + "s" + (b.shieldT > 0 ? "   " + Col("BONE SHIELD", Bone) : "") + (b.rallyT > 0 ? "   " + Col("RALLY", Gold) : "");
            GUI.Label(new Rect(12, 10, W - 24, 26), hdr, label);

            // necro HP
            if (b.necro != null)
            {
                GUI.Label(new Rect(20, 50, 200, 22), "Necromancer", small);
                Bar(new Rect(20, 72, 260, 14), (float)b.necro.HpFrac, new Color(0.5f, 0.9f, 0.5f));
                GUI.Label(new Rect(290, 66, 200, 22), Num.F(b.necro.hp) + " / " + Num.F(b.necro.maxHp), small);
            }

            // bottom: spells and speed
            float by = H - 92;
            GUI.Box(new Rect(0, by - 10, W, 102), "", panel);
            GUI.Label(new Rect(20, by, 120, 22), "Mana", small);
            Bar(new Rect(20, by + 24, 200, 16), (float)(b.mana / b.maxMana), new Color(0.4f, 0.8f, 1f));
            GUI.Label(new Rect(20, by + 44, 200, 22), Num.F(b.mana) + " / " + Num.F(b.maxMana), small);

            float sx = 250;
            GUI.enabled = b.CanCast(BattleManager.CostExplode) && b.corpses.Count > 0;
            if (GUI.Button(new Rect(sx, by, 220, 70), "<b>Corpse Explosion</b> (" + BattleManager.CostExplode + ")\nDetonates a field corpse. You lose its loot.", button)) b.CastCorpseExplosion();
            GUI.enabled = b.CanCast(BattleManager.CostRaise) && b.RaisableCorpses > 0;
            if (GUI.Button(new Rect(sx + 230, by, 220, 70), "<b>Raise Fallen</b> (" + BattleManager.CostRaise + ")\nA field corpse fights for you until the battle ends.", button)) b.CastRaiseFallen();
            GUI.enabled = b.CanCast(BattleManager.CostShield);
            if (GUI.Button(new Rect(sx + 460, by, 220, 70), "<b>Bone Shield</b> (" + BattleManager.CostShield + ")\nLegion takes 40% less damage for 6s.", button)) b.CastBoneShield();
            GUI.enabled = b.CanCast(BattleManager.CostRally);
            if (GUI.Button(new Rect(sx + 690, by, 220, 70), "<b>Rally</b> (" + BattleManager.CostRally + ")\nRules never fail and +25% attack speed for " + b.RallyDuration.ToString("0") + "s.", button)) b.CastRally();
            GUI.enabled = true;

            float spx = W - 330;
            GUI.Label(new Rect(spx, by, 300, 22), "Speed", small);
            float[] speeds = { 0, 1, 2, 4 };
            string[] names = { "Pause", "1x", "2x", "4x" };
            for (int i = 0; i < speeds.Length; i++)
            {
                bool on = Mathf.Approximately(Time.timeScale, speeds[i]);
                if (GUI.Button(new Rect(spx + i * 76, by + 24, 70, 44), names[i], on ? tabOn : tabOff)) gm.SetSpeed(speeds[i]);
            }

            if (b.over)
            {
                GUI.Label(new Rect(0, H / 2 - 60, W, 80), b.victory ? "VICTORY" : "YOUR NECROMANCER FALLS", title);
            }
        }

        // ---------------- game over ----------------
        string storeResult = "";

        void DrawGameOver()
        {
            GUI.Box(new Rect(0, 0, W, H), "", panel);
            GUI.Label(new Rect(0, 40, W, 80), "THE DESCENT ENDS", title);
            GUI.Label(new Rect(0, 120, W, 30), gm.gameOverText, centered);
            GUI.Label(new Rect(0, 150, W, 30), "Floor " + run.floor + "    Kills " + run.kills + "    Bosses " + run.bossesKilled, centered);

            float y = 210;
            if (!gm.soulStored)
            {
                GUI.Label(new Rect(W / 2 - 500, y, 1000, 30), "Seal one soul in the Phylactery. Chance it survives the pull: " + (gm.SoulSurvivalChance * 100).ToString("0") + "% (deeper runs are safer).", h2);
                y += 40;
                var souls = gm.StorableSouls();
                if (souls.Count == 0) GUI.Label(new Rect(W / 2 - 500, y, 1000, 30), "No souls remain to save.", label);
                float x = W / 2 - 520;
                foreach (var r in souls.Take(18))
                {
                    if (GUI.Button(new Rect(x, y, 340, 76), ShortCard(r), button))
                    {
                        storeResult = gm.StoreSoul(r);
                        Changed();
                    }
                    x += 350;
                    if (x > W / 2 + 300) { x = W / 2 - 520; y += 82; }
                }
                if (GUI.Button(new Rect(W / 2 - 150, H - 120, 300, 50), "Let them all rot", button))
                {
                    gm.soulStored = true;
                    storeResult = "No soul was saved.";
                    Changed();
                }
            }
            else
            {
                GUI.Label(new Rect(W / 2 - 500, y + 40, 1000, 60), storeResult, centered);
                if (GUI.Button(new Rect(W / 2 - 160, H - 140, 320, 70), "Return", bigButton))
                {
                    storeResult = "";
                    gm.BackToMenu();
                    Changed();
                }
            }
        }
    }
}
