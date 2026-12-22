using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Necro.StatModifier;

namespace Necro
{
    public class BiomeInfo
    {
        public string name;
        public Color ground;
        public Color tint;
    }

    /// <summary>A hidden combo unlocked when enough of one tag stacks on a single body.</summary>
    public class Synergy
    {
        public string id, name, description;
        public Func<Dictionary<Tag, int>, bool> test;
        public List<StatModifier> mods = new List<StatModifier>();
        public List<Ability> abilities = new List<Ability>();
    }

    /// <summary>
    /// Holds every definition. The starter set is built in code below so the game runs with zero setup;
    /// any DefBase assets placed in a Resources/Necro folder are added on top (or replace one with the same id).
    /// </summary>
    public static class ContentLibrary
    {
        public static readonly Dictionary<string, SpeciesDef> Species = new Dictionary<string, SpeciesDef>();
        public static readonly Dictionary<string, UndeadTypeDef> Types = new Dictionary<string, UndeadTypeDef>();
        public static readonly Dictionary<string, GraftDef> Grafts = new Dictionary<string, GraftDef>();
        public static readonly Dictionary<string, RuneDef> Runes = new Dictionary<string, RuneDef>();
        public static readonly Dictionary<string, EnchantDef> Enchants = new Dictionary<string, EnchantDef>();
        public static readonly Dictionary<string, QuirkDef> Quirks = new Dictionary<string, QuirkDef>();
        public static readonly List<Synergy> Synergies = new List<Synergy>();
        public static readonly List<BiomeInfo> Biomes = new List<BiomeInfo>();

        public const string LivingType = "living";
        static bool initialized;

        public static void Init()
        {
            if (initialized) return;
            initialized = true;
            BuildBiomes();
            BuildSpecies();
            BuildTypes();
            BuildGrafts();
            BuildRunes();
            BuildEnchants();
            BuildQuirks();
            BuildSynergies();
            LoadCustomAssets();
        }

        // ---------- lookups ----------
        public static SpeciesDef GetSpecies(string id) => id != null && Species.TryGetValue(id, out var d) ? d : Species["human"];
        public static UndeadTypeDef GetType(string id) => id != null && Types.TryGetValue(id, out var d) ? d : Types["skeleton"];
        public static GraftDef GetGraft(string id) => id != null && Grafts.TryGetValue(id, out var d) ? d : null;
        public static RuneDef GetRune(string id) => id != null && Runes.TryGetValue(id, out var d) ? d : null;
        public static EnchantDef GetEnchant(string id) => id != null && Enchants.TryGetValue(id, out var d) ? d : null;
        public static QuirkDef GetQuirk(string id) => id != null && Quirks.TryGetValue(id, out var d) ? d : null;

        public static BiomeInfo BiomeForFloor(int floor) => Biomes[BiomeIndex(floor) % Biomes.Count];

        public static int BiomeIndex(int floor) => (floor - 1) / 10;

        public static bool IsCorrupted(int floor) => BiomeIndex(floor) >= Biomes.Count;

        public static string BiomeName(int floor)
        {
            var b = BiomeForFloor(floor);
            return IsCorrupted(floor) ? "Corrupted " + b.name : b.name;
        }

        /// <summary>Species pool for a floor. After the last biome, pools mix.</summary>
        public static List<SpeciesDef> SpeciesForFloor(int floor)
        {
            int bi = BiomeIndex(floor);
            if (bi >= Biomes.Count)
                return Species.Values.Where(s => s.biomes.Count > 0).ToList();
            var list = Species.Values.Where(s => s.biomes.Contains(bi)).ToList();
            return list.Count > 0 ? list : Species.Values.ToList();
        }

        // ---------- builders ----------
        static T Make<T>(string id, string name, string desc, Tag tags, int stab, Color col) where T : DefBase
        {
            var d = ScriptableObject.CreateInstance<T>();
            d.id = id;
            d.name = id;
            d.displayName = name;
            d.description = desc;
            d.tags = tags;
            d.stabilityCost = stab;
            d.color = col;
            d.hideFlags = HideFlags.DontSave;
            return d;
        }

        static Color C(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        static void BuildBiomes()
        {
            Biomes.Add(new BiomeInfo { name = "Catacombs", ground = C("#1c1714"), tint = C("#3a2e25") });
            Biomes.Add(new BiomeInfo { name = "Goblin Warrens", ground = C("#18190f"), tint = C("#3b3a1a") });
            Biomes.Add(new BiomeInfo { name = "Frozen Wastes", ground = C("#151a20"), tint = C("#3a4a5a") });
            Biomes.Add(new BiomeInfo { name = "Drake Peaks", ground = C("#1f1311"), tint = C("#5a2a1a") });
            Biomes.Add(new BiomeInfo { name = "Abyssal Shore", ground = C("#0d1418"), tint = C("#1a3a44") });
            Biomes.Add(new BiomeInfo { name = "Heavenly Ruins", ground = C("#1e1c16"), tint = C("#6a6040") });
        }

        static SpeciesDef Sp(string id, string name, string desc, Tag tags, int biome, double hp, double atk, double aspd,
            double move, double range, float size, int stab, string col, params string[] harvest)
        {
            var s = Make<SpeciesDef>(id, name, desc, tags, 0, C(col));
            s.hp = hp; s.attack = atk; s.attackSpeed = aspd; s.moveSpeed = move; s.range = range;
            s.size = size; s.stability = stab;
            s.biomes.Add(biome);
            s.harvestGrafts.AddRange(harvest);
            s.commandLoad = size < 0.8f ? 0.5f : size > 1.3f ? 2f : 1f;
            s.renderBone = 3 + size * 3; s.renderFlesh = 3 + size * 3; s.renderIchor = 0.5 + size;
            if (size < 0.8f) s.tailSockets = Math.Max(s.tailSockets, 1);
            Species[id] = s;
            return s;
        }

        static void BuildSpecies()
        {
            // Catacombs
            var human = Sp("human", "Human", "Balanced. Two good arms and a head worth keeping.", Tag.Humanoid, 0, 60, 8, 1.0, 2.2, 0.8, 1f, 8, "#c9a68a", "extra_skull", "bone_plating");
            var rat = Sp("rat", "Plague Rat", "Tiny, fast and everywhere.", Tag.Beast | Tag.Swarm | Tag.Small | Tag.Poison, 0, 22, 4, 1.6, 3.4, 0.6, 0.55f, 4, "#6b5a4a", "rat_tail");
            rat.dropElement = Element.Plague; rat.headSockets = 1; rat.armSockets = 0; rat.legSockets = 1; rat.backSockets = 0; rat.coreSockets = 1;
            var spider = Sp("spider", "Crypt Spider", "Eight legs, all of them useful.", Tag.Beast | Tag.Poison, 0, 45, 7, 1.2, 3.0, 0.8, 0.9f, 7, "#3c3040", "spider_legs");
            spider.dropElement = Element.Plague; spider.armSockets = 0; spider.legSockets = 2;
            var bat = Sp("bat", "Grave Bat", "A leathery nuisance with excellent wings.", Tag.Beast | Tag.Flying | Tag.Small, 0, 26, 5, 1.5, 3.6, 0.7, 0.6f, 5, "#4a3a3a", "bat_wings");
            bat.armSockets = 0; bat.backSockets = 1; bat.dropElement = Element.Blood;

            // Goblin Warrens
            var gob = Sp("goblin", "Goblin", "Weak alone, horrible in numbers.", Tag.Humanoid | Tag.Swarm, 1, 40, 6, 1.3, 2.8, 0.8, 0.8f, 6, "#6f8a3a", "goblin_fingers");
            gob.commandLoad = 0.6f;
            var wolf = Sp("wolf", "Dire Wolf", "Fast, with a jaw that never lets go.", Tag.Beast, 1, 55, 9, 1.2, 3.6, 0.8, 1f, 7, "#5a5048", "wolf_jaw");
            wolf.armSockets = 0; wolf.legSockets = 2; wolf.tailSockets = 1; wolf.dropElement = Element.Blood;
            var ogre = Sp("ogre", "Ogre", "Slow, huge, and full of meat.", Tag.Humanoid | Tag.Big, 1, 180, 18, 0.6, 1.7, 1.0, 1.5f, 14, "#8a7a5a", "ogre_fist");
            ogre.armor = 5; ogre.dropElement = Element.Blood;
            var troll = Sp("troll", "Cave Troll", "Its heart keeps beating after it dies.", Tag.Humanoid | Tag.Big | Tag.Flesh, 1, 150, 14, 0.8, 2.0, 0.9, 1.35f, 12, "#4a6a5a", "troll_heart");
            troll.modifiers.Add(Flat(Stat.Regen, 1));

            // Frozen Wastes
            var yeti = Sp("yeti", "Yeti", "A walking blizzard of fur and teeth.", Tag.Beast | Tag.Big | Tag.Frost, 2, 200, 16, 0.8, 2.2, 0.9, 1.45f, 13, "#d8e4ea", "yeti_hide");
            yeti.dropElement = Element.Frost; yeti.armor = 8;
            var fwolf = Sp("frost_wolf", "Frost Wolf", "Breath like a grave in winter.", Tag.Beast | Tag.Frost, 2, 65, 11, 1.3, 3.6, 0.8, 1f, 8, "#9ab0c0", "wolf_jaw");
            fwolf.armSockets = 0; fwolf.legSockets = 2; fwolf.tailSockets = 1; fwolf.dropElement = Element.Frost;
            var mantis = Sp("ice_mantis", "Ice Mantis", "Scythes sharper than frost.", Tag.Beast | Tag.Frost, 2, 70, 13, 1.4, 3.0, 0.9, 1.05f, 9, "#7ac0c8", "mantis_arms");
            mantis.dropElement = Element.Frost; mantis.modifiers.Add(Flat(Stat.Crit, 10));

            // Drake Peaks
            var drake = Sp("drake", "Drake", "Fire, wings and a body that can carry anything.", Tag.Beast | Tag.Big | Tag.Flying | Tag.Fire, 3, 260, 22, 0.7, 2.6, 3.0, 1.6f, 20, "#b04a2a", "drake_wings");
            drake.ranged = true; drake.dropElement = Element.Hellfire; drake.tailSockets = 1; drake.armor = 10;
            var harpy = Sp("harpy", "Harpy", "Shrieks, talons, and terrible manners.", Tag.Humanoid | Tag.Flying, 3, 70, 12, 1.4, 3.4, 0.8, 0.95f, 8, "#a08060", "harpy_talons");
            harpy.dropElement = Element.Storm;
            var scorp = Sp("scorpion", "Giant Scorpion", "A tail full of slow death.", Tag.Beast | Tag.Poison, 3, 110, 14, 1.0, 2.4, 0.9, 1.2f, 10, "#6a4020", "scorpion_tail");
            scorp.dropElement = Element.Plague; scorp.tailSockets = 1; scorp.armor = 15;

            // Abyssal Shore
            var deep = Sp("deep_one", "Deep One", "Bloated with ichor that bursts when it dies.", Tag.Humanoid | Tag.Aquatic | Tag.Void, 4, 160, 18, 1.0, 2.4, 0.9, 1.2f, 12, "#2a5a5a", "ichor_gland");
            deep.dropElement = Element.Void; deep.renderIchor = 4;
            var kraken = Sp("kraken_spawn", "Kraken Spawn", "All tentacle, no mercy.", Tag.Beast | Tag.Aquatic | Tag.Big, 4, 240, 20, 0.9, 2.0, 1.8, 1.5f, 16, "#3a2a5a", "kraken_tentacle");
            kraken.dropElement = Element.Void; kraken.armSockets = 4;
            var eyes = Sp("eyestalker", "Eyestalker", "It sees you. It always did.", Tag.Void | Tag.Aquatic, 4, 90, 16, 1.0, 2.0, 4.0, 1f, 10, "#5a3a6a", "eye_stalk");
            eyes.ranged = true; eyes.dropElement = Element.Void; eyes.headSockets = 3; eyes.armSockets = 0;

            // Heavenly Ruins
            var angel = Sp("angel", "Fallen Angel", "Holy light that burns undead flesh to nothing.", Tag.Holy | Tag.Flying | Tag.Spirit | Tag.Humanoid, 5, 280, 24, 1.0, 3.0, 2.5, 1.3f, 22, "#f0e8c0", "angel_feathers");
            angel.ranged = true; angel.dropElement = Element.Storm; angel.backSockets = 2;
            var paladin = Sp("paladin", "Paladin", "Plated zealot. Its blows destroy corpses.", Tag.Holy | Tag.Humanoid, 5, 240, 20, 0.9, 2.2, 0.9, 1.1f, 14, "#d0c8a0", "blessed_plate", "extra_skull");
            paladin.armor = 25; paladin.dropElement = Element.Holy;
        }

        static UndeadTypeDef Ty(string id, string name, string desc, Tag tags, string col, bool unlocked, double bone, double flesh, double ichor, params string[] evo)
        {
            var t = Make<UndeadTypeDef>(id, name, desc, tags, 0, C(col));
            t.costBone = bone; t.costFlesh = flesh; t.costIchor = ichor; t.startUnlocked = unlocked; t.evolutionNames = evo;
            Types[id] = t;
            return t;
        }

        static void BuildTypes()
        {
            var sk = Ty("skeleton", "Skeleton", "Cheap and fast, fragile.", Tag.Bone, "#e8e0c8", true, 10, 0, 0, "Bone Knight", "Death Knight", "Ossuary Lord");
            sk.modifiers.AddRange(new[] { Pct(Stat.MaxHP, -20), Pct(Stat.AttackSpeed, 25), Pct(Stat.MoveSpeed, 15) });

            var zo = Ty("zombie", "Zombie", "Tanky. Its bite infects: victims rise for you.", Tag.Flesh, "#7a9a6a", true, 0, 10, 0, "Plague Hulk", "Rot Titan", "Mother of Maggots");
            zo.modifiers.AddRange(new[] { Pct(Stat.MaxHP, 50), Pct(Stat.Attack, -10), Pct(Stat.MoveSpeed, -25) });
            zo.abilities.Add(Ability.Infect);

            var gh = Ty("ghoul", "Ghoul", "Feeds as it fights.", Tag.Flesh | Tag.Blood, "#8a5a7a", false, 0, 15, 3, "Ghast", "Gorger", "Carrion King");
            gh.modifiers.AddRange(new[] { Pct(Stat.Attack, 20), Flat(Stat.Lifesteal, 18), Pct(Stat.AttackSpeed, 10) });

            var wr = Ty("wraith", "Wraith", "Barely there. Hard to hit, passes through armor.", Tag.Spirit, "#8ab0e0", false, 0, 0, 10, "Spectre", "Banshee Queen", "Void Shroud");
            wr.modifiers.AddRange(new[] { Pct(Stat.MaxHP, -30), Flat(Stat.Dodge, 30), Pct(Stat.MoveSpeed, 20) });
            wr.abilities.Add(Ability.ArmorPierce);
            wr.costEssence = 5;

            var li = Ty("lich", "Lich", "A caster that hurls bolts from the back line.", Tag.Spirit | Tag.Bone, "#9a6ad0", false, 15, 0, 10, "Archlich", "Dread Sorcerer", "Lich Emperor");
            li.modifiers.AddRange(new[] { Pct(Stat.MaxHP, -40), Pct(Stat.Attack, 30), Flat(Stat.Range, 4), Pct(Stat.AttackSpeed, -15) });
            li.abilities.Add(Ability.Ranged);

            var re = Ty("revenant", "Revenant", "Refuses to stay down. Revives once per fight.", Tag.Flesh | Tag.Bone, "#c06a4a", false, 10, 10, 0, "Avenger", "Grudge Eternal", "Unforgiven");
            re.modifiers.Add(Pct(Stat.Attack, 10));
            re.abilities.Add(Ability.Undying);

            var co = Ty("colossus", "Bone Colossus", "Many bodies fused into one. Huge Stability.", Tag.Bone | Tag.Big, "#d8c8a0", false, 40, 10, 0, "Ossuary Titan", "Charnel Mountain", "World Ossuary");
            co.modifiers.AddRange(new[] { Pct(Stat.MaxHP, 150), Pct(Stat.Attack, 40), Pct(Stat.MoveSpeed, -40), Pct(Stat.AttackSpeed, -15) });
            co.stabilityBonus = 4; co.sizeMult = 1.35f;

            var living = Ty(LivingType, "Living", "Not dead yet.", Tag.None, "#ffffff", false, 0, 0, 0);
            living.hidden = true;
        }

        static GraftDef G(string id, string name, string desc, Socket sock, int stab, Tag tags, string col, StatModifier[] mods, params Ability[] abs)
        {
            var g = Make<GraftDef>(id, name, desc, tags, stab, C(col));
            g.socket = sock;
            g.modifiers.AddRange(mods);
            g.abilities.AddRange(abs);
            Grafts[id] = g;
            return g;
        }

        static void BuildGrafts()
        {
            G("extra_skull", "Extra Skull", "A second skull that picks a second target.", Socket.Head, 3, Tag.Bone, "#efe6cf", new[] { Pct(Stat.Attack, 10) }, Ability.MultiShot);
            G("bone_plating", "Bone Plating", "Ribs hammered flat over the chest.", Socket.Core, 2, Tag.Bone, "#cfc2a0", new[] { Flat(Stat.Armor, 15) });
            G("rat_tail", "Rat Tail", "Twitchy balance.", Socket.Tail, 1, Tag.Beast, "#8a6a5a", new[] { Flat(Stat.Dodge, 10), Pct(Stat.MoveSpeed, 10) });
            G("spider_legs", "Spider Legs", "Skittering speed.", Socket.Legs, 2, Tag.Beast | Tag.Poison, "#3a2a40", new[] { Pct(Stat.MoveSpeed, 30), Flat(Stat.Dodge, 8) });
            G("bat_wings", "Bat Wings", "Lets it dive onto its first target.", Socket.Back, 2, Tag.Flying | Tag.Beast, "#5a4040", new[] { Pct(Stat.MoveSpeed, 15) }, Ability.Dive);
            G("goblin_fingers", "Gutstrung Goblin Fingers", "Quick, grabby hands.", Socket.Arm, 1, Tag.Swarm, "#7a9a4a", new[] { Pct(Stat.AttackSpeed, 20) });
            G("wolf_jaw", "Flayed Wolf Jaw", "Rips wounds that keep bleeding.", Socket.Head, 2, Tag.Beast | Tag.Blood, "#6a5a50", new[] { Flat(Stat.Lifesteal, 8) }, Ability.Bleed);
            G("ogre_fist", "Ogre Fist", "Slow, crushing blows that knock enemies back.", Socket.Arm, 3, Tag.Big, "#9a8a6a", new[] { Pct(Stat.Attack, 45), Pct(Stat.AttackSpeed, -10) }, Ability.Knockback);
            G("troll_heart", "Troll Heart", "Still beating. Regenerates flesh.", Socket.Core, 3, Tag.Flesh, "#8a2a2a", new[] { Flat(Stat.Regen, 2), Pct(Stat.MaxHP, 20) });
            G("yeti_hide", "Yeti Hide", "Thick frozen pelt.", Socket.Core, 3, Tag.Beast | Tag.Frost, "#e0eaf0", new[] { Flat(Stat.Armor, 20), Pct(Stat.MaxHP, 25) });
            G("mantis_arms", "Mantis Scythes", "Crits come easily.", Socket.Arm, 3, Tag.Beast, "#7ac0a8", new[] { Flat(Stat.Crit, 20), Pct(Stat.AttackSpeed, 15) });
            G("drake_wings", "Drake Wings", "Dives in, trailing fire.", Socket.Back, 4, Tag.Flying | Tag.Fire, "#c05a2a", new[] { Pct(Stat.MaxHP, 15) }, Ability.Dive, Ability.Burn);
            G("harpy_talons", "Harpy Talons", "Raking claws and lift.", Socket.Legs, 2, Tag.Flying, "#b09070", new[] { Flat(Stat.Crit, 10), Pct(Stat.MoveSpeed, 20) });
            G("scorpion_tail", "Scorpion Tail", "Poisons every strike.", Socket.Tail, 2, Tag.Poison, "#7a5020", new[] { Pct(Stat.Attack, 10) }, Ability.Poison);
            G("kraken_tentacle", "Kraken Tentacle", "Reaches further and grabs two.", Socket.Arm, 3, Tag.Aquatic, "#4a3a6a", new[] { Flat(Stat.Range, 1.5) }, Ability.MultiShot);
            G("eye_stalk", "Eye Stalk", "Sees weak points from afar.", Socket.Head, 2, Tag.Void, "#8a5a9a", new[] { Flat(Stat.Range, 1), Flat(Stat.Crit, 12) });
            G("angel_feathers", "Angel Feathers", "Stolen grace. Heals nearby undead.", Socket.Back, 4, Tag.Holy | Tag.Spirit | Tag.Flying, "#fff6d0", new[] { Pct(Stat.MaxHP, 10) }, Ability.HealAllies);
            G("blessed_plate", "Desecrated Plate", "A paladin's armor, now yours.", Socket.Core, 3, Tag.Holy, "#e0d8b0", new[] { Flat(Stat.Armor, 25) });
            G("ichor_gland", "Ichor Gland", "Bursts on death, drenching enemies.", Socket.Core, 2, Tag.Void | Tag.Flesh, "#3a8a7a", new[] { Pct(Stat.MaxHP, 15) }, Ability.Explode);
        }

        static RuneDef R(string id, string name, string desc, int stab, int rarity, Tag tags, string col, StatModifier[] mods, params Ability[] abs)
        {
            var r = Make<RuneDef>(id, name, desc, tags, stab, C(col));
            r.rarity = rarity;
            r.modifiers.AddRange(mods);
            r.abilities.AddRange(abs);
            Runes[id] = r;
            return r;
        }

        static void BuildRunes()
        {
            var none = new StatModifier[0];
            R("splitting", "Rune of Splitting", "On death, splits into 2 smaller copies (stronger on Big bodies).", 4, 3, Tag.Bone, "#d0d0ff", none, Ability.Split);
            R("hunger", "Rune of Hunger", "+1% HP and Attack per kill, forever.", 3, 2, Tag.Blood, "#c02020", none, Ability.Hunger);
            R("echo", "Rune of Echo", "Every attack repeats at 35% (60% when Flying).", 3, 2, Tag.Spirit, "#a0c0ff", none, Ability.Echo);
            R("pact", "Rune of Pact", "Shares 30% of damage taken with nearby allies.", 2, 1, Tag.Spirit, "#a080c0", none, Ability.Pact);
            R("marrow", "Rune of Marrow", "Thick bones and slow regrowth.", 2, 1, Tag.Bone, "#e8dcc0", new[] { Pct(Stat.MaxHP, 25), Flat(Stat.Regen, 1) });
            R("thorns", "Rune of Thorns", "Reflects 20% of melee damage.", 2, 1, Tag.Bone, "#a0a060", none, Ability.Thorns);
            R("frenzy", "Rune of Frenzy", "Attacks faster the more it bleeds.", 2, 1, Tag.Blood, "#e04040", none, Ability.Frenzy);
            R("leadership", "Rune of Leadership", "+3 Command for the whole legion.", 3, 2, Tag.None, "#e0c060", none, Ability.Leadership);
            R("undying", "Rune of Undying", "Revives once per fight.", 4, 3, Tag.Spirit, "#60e0a0", none, Ability.Undying);
            R("gluttony", "Rune of Gluttony", "+50% soul essence from its kills.", 2, 1, Tag.Flesh, "#a06030", none, Ability.Gluttony);
            R("wrath", "Rune of Wrath", "Raw violence at a price.", 2, 1, Tag.Blood, "#ff3030", new[] { Pct(Stat.Attack, 35), Pct(Stat.MaxHP, -10) });
        }

        static void BuildEnchants()
        {
            EnchantDef E(string id, string name, string desc, Element el, Tag tags, string col, params Ability[] abs)
            {
                var e = Make<EnchantDef>(id, name, desc, tags, 2, C(col));
                e.element = el;
                e.abilities.AddRange(abs);
                Enchants[id] = e;
                return e;
            }
            E("frost", "Frost", "Hits chill and slow.", Element.Frost, Tag.Frost, "#9ad0ff", Ability.Chill);
            E("plague", "Plague", "Hits poison; poison spreads when victims die.", Element.Plague, Tag.Poison, "#7ac040", Ability.Poison);
            E("hellfire", "Hellfire", "Hits burn. Burned corpses may be lost.", Element.Hellfire, Tag.Fire, "#ff6a20", Ability.Burn);
            E("void", "Void", "Ignores armor and tears at max HP.", Element.Void, Tag.Void, "#8040c0", Ability.ArmorPierce);
            E("storm", "Storm", "Hits arc to 2 nearby enemies.", Element.Storm, Tag.Storm, "#e0e060", Ability.Chain);
            var blood = E("blood", "Blood", "Hits bleed and heal the attacker.", Element.Blood, Tag.Blood, "#c01010", Ability.Bleed);
            blood.modifiers.Add(Flat(Stat.Lifesteal, 10));
        }

        static QuirkDef Q(string id, string name, string desc, bool positive, string col, params StatModifier[] mods)
        {
            var q = Make<QuirkDef>(id, name, desc, Tag.None, 0, C(col));
            q.isPositive = positive;
            q.modifiers.AddRange(mods);
            Quirks[id] = q;
            return q;
        }

        static void BuildQuirks()
        {
            // Personality quirks, rolled at creation
            Q("bloodthirsty", "Bloodthirsty", "Hits harder. Never retreats.", true, "#c03030", Pct(Stat.Attack, 15));
            Q("cowardly", "Cowardly", "Slippery, but frail.", false, "#a0a080", Flat(Stat.Dodge, 20), Pct(Stat.MaxHP, -10));
            Q("loyal", "Loyal", "Always obeys its doctrine, even when the legion is overloaded.", true, "#e0c060");
            Q("hollow_boned", "Hollow-boned", "Light and quick, easily broken.", false, "#d0d0c0", Pct(Stat.MoveSpeed, 20), Pct(Stat.MaxHP, -15));
            Q("remembers", "Still-remembers-its-name", "Fights like it has something to lose. Cannot be fused away.", true, "#ffffff", Pct(Stat.MaxHP, 10), Pct(Stat.Attack, 10));
            Q("gluttonous", "Gluttonous", "Eats souls greedily.", true, "#a06030").abilities.Add(Ability.Gluttony);
            Q("rotting", "Rotting", "Falling apart, furious about it.", false, "#6a7a3a", Pct(Stat.Attack, 25), Flat(Stat.Regen, -1));
            Q("ironjaw", "Ironjaw", "Hard to put down.", true, "#808890", Flat(Stat.Armor, 10));
            Q("twitchy", "Twitchy", "Never stops moving.", true, "#c0a0e0", Pct(Stat.AttackSpeed, 15));
            Q("hulking", "Hulking", "Bigger and slower.", true, "#8a7a6a", Pct(Stat.MaxHP, 25), Pct(Stat.MoveSpeed, -15));

            // Mutations, from going over Stability
            QuirkDef M(string id, string name, string desc, bool positive, params StatModifier[] mods)
            {
                var q = Q(id, name, desc, positive, positive ? "#60ff90" : "#ff6060", mods);
                q.isMutation = true;
                return q;
            }
            M("mut_fourth_arm", "Fourth Arm", "Hits hard, swings slower.", true, Pct(Stat.Attack, 35), Pct(Stat.AttackSpeed, -10));
            M("mut_bone_spurs", "Bone Spurs", "Spikes erupt through the skin.", true).abilities.Add(Ability.Thorns);
            M("mut_second_mouth", "Second Mouth", "Bites while it fights.", true, Flat(Stat.Lifesteal, 12));
            M("mut_chitin", "Chitin Shell", "Hardened carapace.", true, Flat(Stat.Armor, 18));
            M("mut_overgrown", "Overgrown", "Swollen with extra flesh.", true, Pct(Stat.MaxHP, 40), Pct(Stat.MoveSpeed, -20));
            M("mut_cyst", "Weeping Cyst", "A soft spot that never heals.", false, Pct(Stat.MaxHP, -18));
            M("mut_brittle", "Brittle", "Cracks under every blow.", false, Flat(Stat.Armor, -15), Pct(Stat.MaxHP, -8));
            M("mut_palsy", "Palsy", "Shakes uncontrollably.", false, Pct(Stat.AttackSpeed, -18));
            M("mut_blind", "Clouded Eyes", "Swings at shadows.", false, Flat(Stat.Crit, -10), Flat(Stat.Range, -0.3));

            // Ascension boons
            QuirkDef B(string id, string name, string desc, params StatModifier[] mods)
            {
                var q = Q(id, name, desc, true, "#ffd860", mods);
                q.isBoon = true;
                return q;
            }
            B("boon_titan", "Titan's Marrow", "+40% HP.", Pct(Stat.MaxHP, 40));
            B("boon_reaper", "Reaper's Edge", "+40% Attack.", Pct(Stat.Attack, 40));
            B("boon_quick", "Quickened", "+25% attack speed.", Pct(Stat.AttackSpeed, 25));
            B("boon_socket", "Extra Socket", "+1 wild socket for any graft.").extraWildSockets = 1;
            B("boon_will", "Iron Will", "+1 doctrine rule slot.").extraRuleSlots = 1;
            B("boon_binding", "Deep Binding", "+4 Stability.").extraStability = 4;
            B("boon_deadeye", "Deadeye", "+20% crit chance.", Flat(Stat.Crit, 20));
            B("boon_wall", "Living Wall", "+20 armor.", Flat(Stat.Armor, 20));
        }

        static void BuildSynergies()
        {
            Synergy S(string id, string name, string desc, Func<Dictionary<Tag, int>, bool> test)
            {
                var s = new Synergy { id = id, name = name, description = desc, test = test };
                Synergies.Add(s);
                return s;
            }
            int N(Dictionary<Tag, int> d, Tag t) => d.TryGetValue(t, out var n) ? n : 0;

            var banshee = S("banshee", "Banshee Form", "3+ Spirit: attacks wail, hitting everything near the target.", d => N(d, Tag.Spirit) >= 3);
            banshee.abilities.Add(Ability.Cleave);
            S("ossified", "Ossified", "3+ Bone: +25 armor.", d => N(d, Tag.Bone) >= 3).mods.Add(Flat(Stat.Armor, 25));
            var abom = S("abomination", "Abomination", "3+ Flesh: +40% HP, +1.5 regen.", d => N(d, Tag.Flesh) >= 3);
            abom.mods.AddRange(new[] { Pct(Stat.MaxHP, 40), Flat(Stat.Regen, 1.5) });
            S("feral", "Feral", "3+ Beast: +30% attack speed.", d => N(d, Tag.Beast) >= 3).mods.Add(Pct(Stat.AttackSpeed, 30));
            var pyre = S("pyreborn", "Pyre-born", "2+ Fire: burns and explodes on death.", d => N(d, Tag.Fire) >= 2);
            pyre.abilities.AddRange(new[] { Ability.Burn, Ability.Explode });
            var pest = S("pestilent", "Pestilent Swarm", "Poison + Swarm: every hit poisons and plague spreads further.", d => N(d, Tag.Poison) >= 1 && N(d, Tag.Swarm) >= 1);
            pest.abilities.Add(Ability.Poison);
            S("skyborne", "Skyborne", "2+ Flying: +25% move speed.", d => N(d, Tag.Flying) >= 2).mods.Add(Pct(Stat.MoveSpeed, 25));
            var titan = S("titan", "Titan", "2+ Big: +50% HP, +25% Attack, slower.", d => N(d, Tag.Big) >= 2);
            titan.mods.AddRange(new[] { Pct(Stat.MaxHP, 50), Pct(Stat.Attack, 25), Pct(Stat.MoveSpeed, -15) });
            var blessed = S("desecrated", "Desecrated Saint", "Holy + Spirit + Bone: heals allies and pierces armor.", d => N(d, Tag.Holy) >= 1 && N(d, Tag.Spirit) >= 1 && N(d, Tag.Bone) >= 1);
            blessed.abilities.AddRange(new[] { Ability.HealAllies, Ability.ArmorPierce });
            var storm = S("tempest", "Tempest", "Storm + Flying: lightning chains and echoes.", d => N(d, Tag.Storm) >= 1 && N(d, Tag.Flying) >= 1);
            storm.abilities.AddRange(new[] { Ability.Chain, Ability.Echo });
        }

        static void LoadCustomAssets()
        {
            foreach (var d in Resources.LoadAll<DefBase>("Necro"))
            {
                switch (d)
                {
                    case SpeciesDef s: Species[s.Id] = s; break;
                    case UndeadTypeDef t: Types[t.Id] = t; break;
                    case GraftDef g: Grafts[g.Id] = g; break;
                    case RuneDef r: Runes[r.Id] = r; break;
                    case EnchantDef e: Enchants[e.Id] = e; break;
                    case QuirkDef q: Quirks[q.Id] = q; break;
                }
            }
        }
    }
}
