using System.Collections.Generic;
using System.Linq;

namespace Necro
{
    /// <summary>
    /// The eight starting schools: what the menu says about each, and the starting legion and kit.
    /// The rule changes themselves live where they act (StatResolver, Crafting, BattleManager, RunState) and check run.school.
    /// </summary>
    public static class Schools
    {
        public static string Tagline(School s)
        {
            switch (s)
            {
                case School.Bonecaller: return "A horde of cheap bones";
                case School.Plaguelord: return "Rot that spreads and stays";
                case School.Fleshsculptor: return "Mutation is a gift";
                case School.Soulbinder: return "Few souls, fed forever";
                case School.Gravewarden: return "Every grave is different";
                case School.Beastmaster: return "Fang, claw and venom";
                case School.Spiritcaller: return "Ghosts and liches";
                case School.Warlord: return "Command a great army";
            }
            return "";
        }

        public static string[] Rules(School s)
        {
            switch (s)
            {
                case School.Bonecaller: return new[] { "Skeletons cost half; +50% Bone from rendering", "+1 doctrine slot on every undead", "Fallen skeletons leave bone piles to explode" };
                case School.Plaguelord: return new[] { "Every undead's hits poison", "Sick foes you kill may join for good (25%)", "...as Rotten zombies, up to 2 per fight" };
                case School.Fleshsculptor: return new[] { "Over Stability mutates 2x as often, 80% good", "+6% HP and Attack for each mutation", "Altar mutations are always good" };
                case School.Soulbinder: return new[] { "Soul infusion 20% cheaper", "Fusion keeps 90% essence, inherits 2 parts", "Phylactery soul: Pristine body, +20% to seal" };
                case School.Gravewarden: return new[] { "+4% HP and Attack per species in the legion", "Bone Cart +4 weight", "25% of corpses come a grade higher" };
                case School.Beastmaster: return new[] { "Beast bodies +25% HP and Attack", "Beast grafts, runes and enchants x1.5", "Humanoid bodies -10% HP and Attack" };
                case School.Spiritcaller: return new[] { "Wraith and Lich known from the start", "Spirit tags count double for synergies", "Zombie, Ghoul, Revenant cost double" };
                case School.Warlord: return new[] { "+6 Command", "+1 doctrine slot on every undead; Rally 10s", "Soul infusion costs 15% more" };
            }
            return new string[0];
        }

        public static string Kit(School s)
        {
            switch (s)
            {
                case School.Bonecaller: return "Starts with three skeletons (two human, one rat) and extra Bone.";
                case School.Plaguelord: return "Starts with a human zombie and a rat zombie, Plague essence and extra Flesh.";
                case School.Fleshsculptor: return "Starts with a human skeleton carrying two good mutations, two random grafts and extra Flesh.";
                case School.Soulbinder: return "Starts with a Soul Level 3 human skeleton and extra soul essence.";
                case School.Gravewarden: return "Starts with a human skeleton and four different corpses in the cart (human, rat, spider, bat).";
                case School.Beastmaster: return "Starts with a Dire Wolf skeleton, a spare Wolf Jaw, and rat and spider corpses.";
                case School.Spiritcaller: return "Starts with a human Wraith and extra Ichor.";
                case School.Warlord: return "Starts with a human skeleton and a goblin skeleton.";
            }
            return "";
        }

        /// <summary>Builds the school's starting legion, cart and kit into a fresh run.</summary>
        public static void Setup(RunState run)
        {
            var rng = run.rng;
            UndeadRecipe Add(string species, string type, string name = null)
            {
                var r = Crafting.NewRecipe(species, type, CorpseGrade.Fresh, 1, rng);
                if (name != null) r.name = name;
                run.legion.Add(r);
                return r;
            }
            void Cart(params string[] species)
            {
                foreach (var sp in species) run.cart.Add(new Corpse { speciesId = sp, grade = CorpseGrade.Fresh, vigor = 1, floor = 1 });
            }

            switch (run.school)
            {
                case School.Bonecaller:
                    Add("human", "skeleton", "Rattlebones");
                    Add("human", "skeleton");
                    Add("rat", "skeleton");
                    run.bone += 25;
                    Cart("human", "rat");
                    break;
                case School.Plaguelord:
                    Add("human", "zombie", "Blightmaw");
                    Add("rat", "zombie");
                    run.AddElem(Element.Plague, 15);
                    run.flesh += 10;
                    Cart("human", "rat");
                    break;
                case School.Fleshsculptor:
                {
                    var r = Add("human", "skeleton", "Stitchwork");
                    var good = ContentLibrary.Quirks.Values.Where(q => q.isMutation && q.isPositive).ToList();
                    for (int k = 0; k < 2 && good.Count > 0; k++)
                    {
                        var m = good.Pick(rng);
                        good.Remove(m);
                        r.quirks.Add(m.Id);
                    }
                    var g = ContentLibrary.Grafts.Values.ToList();
                    run.AddPart(g.Pick(rng).Id);
                    run.AddPart(g.Pick(rng).Id);
                    run.flesh += 10;
                    Cart("human", "rat");
                    break;
                }
                case School.Soulbinder:
                {
                    var r = Add("human", "skeleton", "Rattlebones");
                    r.soulLevel = 3;
                    for (int k = 0; k < 3; k++) r.essenceInvested += Balance.SoulCost(k);
                    run.essence += 40;
                    Cart("human", "rat");
                    break;
                }
                case School.Gravewarden:
                    Add("human", "skeleton", "Rattlebones");
                    Cart("human", "rat", "spider", "bat");
                    break;
                case School.Beastmaster:
                    Add("wolf", "skeleton", "Gnashfang");
                    run.AddPart("wolf_jaw");
                    Cart("rat", "spider");
                    break;
                case School.Spiritcaller:
                    Add("human", "wraith", "Hollow Ann");
                    run.unlockedTypes.Add("wraith");
                    run.unlockedTypes.Add("lich");
                    run.ichor += 10;
                    Cart("human", "rat");
                    break;
                case School.Warlord:
                    Add("human", "skeleton", "Rattlebones");
                    Add("goblin", "skeleton");
                    Cart("human", "rat");
                    break;
            }
        }
    }
}
