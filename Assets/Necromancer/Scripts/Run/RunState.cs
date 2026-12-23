using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Necro
{
    /// <summary>Everything about the current run. Rebuilt fresh each run.</summary>
    public class RunState
    {
        public int floor = 1;
        public School school;
        public System.Random rng;

        public List<UndeadRecipe> legion = new List<UndeadRecipe>();
        public List<Corpse> cart = new List<Corpse>();
        public List<Corpse> fallen = new List<Corpse>();

        public double bone, flesh, ichor, essence;
        public int runeFragments;
        public Dictionary<string, int> parts = new Dictionary<string, int>();
        public Dictionary<string, int> runes = new Dictionary<string, int>();
        public Dictionary<Element, double> elements = new Dictionary<Element, double>();
        public HashSet<string> unlockedTypes = new HashSet<string>();

        public int vitality, commandLevel, spellLevel, cartLevel;
        public int bonusCommand;
        public double dread;
        public int kills, bossesKilled;
        public int nextUid = 1;
        public List<NodeType> choices = new List<NodeType>();
        public NodeType currentNode;
        public List<string> log = new List<string>();
        public float runTime;

        public int CartCapacity => 8 + cartLevel * 3 + (school == School.Gravewarden ? 4 : 0);
        public int CartUsed => cart.Sum(c => c.Weight);
        public bool CartFits(Corpse c) => CartUsed + c.Weight <= CartCapacity;

        public double Command
        {
            get
            {
                double c = Balance.BaseCommand + commandLevel * 2 + bonusCommand + (school == School.Warlord ? 6 : 0);
                foreach (var r in legion)
                    if (r.runes.Contains("leadership")) c += 3;
                return c;
            }
        }

        public double Load => legion.Sum(r => StatResolver.Resolve(r).commandLoad);
        public double LoadRatio => Command <= 0 ? 99 : Load / Command;

        public double NecroMaxHP => Balance.NecroHP(vitality);

        public void Log(string s)
        {
            log.Add(s);
            if (log.Count > 60) log.RemoveAt(0);
        }

        public void AddPart(string id, int n = 1)
        {
            parts[id] = (parts.TryGetValue(id, out var c) ? c : 0) + n;
            GameManager.I?.meta.Discover("graft:" + id);
        }

        public bool TakePart(string id)
        {
            if (!parts.TryGetValue(id, out var c) || c <= 0) return false;
            if (c == 1) parts.Remove(id); else parts[id] = c - 1;
            return true;
        }

        public void AddRune(string id, int n = 1)
        {
            runes[id] = (runes.TryGetValue(id, out var c) ? c : 0) + n;
            GameManager.I?.meta.Discover("rune:" + id);
        }

        public bool TakeRune(string id)
        {
            if (!runes.TryGetValue(id, out var c) || c <= 0) return false;
            if (c == 1) runes.Remove(id); else runes[id] = c - 1;
            return true;
        }

        public double Elem(Element e) => elements.TryGetValue(e, out var v) ? v : 0;
        public void AddElem(Element e, double v) { if (e != Element.None) elements[e] = Elem(e) + v; }

        public UndeadRecipe FindByUid(int uid) => legion.FirstOrDefault(r => r.uid == uid);
    }

    /// <summary>Survives between runs: the Phylactery, the Codex and records.</summary>
    [Serializable]
    public class MetaSave
    {
        public List<UndeadRecipe> phylactery = new List<UndeadRecipe>();
        public List<string> codex = new List<string>();
        public int bestFloor;
        public int totalRuns;
        public string lastRunSummary = "";

        public const int PhylacterySlots = 5;

        static string pathFile;
        static string PathFile
        {
            get
            {
                if (pathFile != null) return pathFile;
                // scripted test runs (-necroShot <folder>) keep their own save so they never touch the player's
                var args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-necroShot");
                bool test = i >= 0 && i < args.Length - 1;
                string dir = test ? args[i + 1] : Application.persistentDataPath;
                Directory.CreateDirectory(dir);
                pathFile = Path.Combine(dir, "necro_meta.json");
                // the game was called "Necromancer" before v0.4: carry that save over once (copied, the old file stays).
                // Test runs only migrate from a folder given with -necroOldSave <folder>.
                int o = Array.IndexOf(args, "-necroOldSave");
                string oldDir = o >= 0 && o < args.Length - 1 ? args[o + 1]
                    : test ? null : Path.Combine(Path.GetDirectoryName(Application.persistentDataPath) ?? "", "Necromancer");
                try
                {
                    string oldFile = oldDir == null ? null : Path.Combine(oldDir, "necro_meta.json");
                    if (oldFile != null && !File.Exists(pathFile) && File.Exists(oldFile) && Path.GetFullPath(oldFile) != Path.GetFullPath(pathFile))
                    {
                        File.Copy(oldFile, pathFile);
                        Debug.Log("Necro: copied the save from " + oldFile);
                    }
                }
                catch (Exception e) { Debug.LogWarning("Necro: could not copy the old save. " + e.Message); }
                return pathFile;
            }
        }

        public static MetaSave Load()
        {
            try
            {
                if (File.Exists(PathFile))
                    return JsonUtility.FromJson<MetaSave>(File.ReadAllText(PathFile)) ?? new MetaSave();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Necro: could not read save, starting fresh. " + e.Message);
            }
            return new MetaSave();
        }

        public void Save()
        {
            try { File.WriteAllText(PathFile, JsonUtility.ToJson(this, true)); }
            catch (Exception e) { Debug.LogWarning("Necro: could not write save. " + e.Message); }
        }

        public void Discover(string key)
        {
            if (!codex.Contains(key)) codex.Add(key);
        }

        public int CodexCount(string prefix) => codex.Count(c => c.StartsWith(prefix));
    }
}
