using System;

namespace Necro
{
    /// <summary>Every number an undead has. Percent-style stats (Armor, Crit, Dodge, Lifesteal, Regen) are stored in percent units.</summary>
    public enum Stat { MaxHP, Attack, AttackSpeed, MoveSpeed, Range, Armor, Crit, Dodge, Lifesteal, Regen, Count }

    /// <summary>Applied in this order: all Flat, then all Percent (summed), then each Multiply.</summary>
    public enum ModType { Flat, Percent, Multiply }

    [Flags]
    public enum Tag
    {
        None = 0,
        Bone = 1 << 0,
        Flesh = 1 << 1,
        Spirit = 1 << 2,
        Beast = 1 << 3,
        Flying = 1 << 4,
        Fire = 1 << 5,
        Poison = 1 << 6,
        Swarm = 1 << 7,
        Big = 1 << 8,
        Frost = 1 << 9,
        Humanoid = 1 << 10,
        Holy = 1 << 11,
        Void = 1 << 12,
        Storm = 1 << 13,
        Blood = 1 << 14,
        Small = 1 << 15,
        Aquatic = 1 << 16,
    }

    public enum Socket { Head, Arm, Legs, Back, Core, Tail, Wild }

    public enum CorpseGrade { Rotten, Fresh, Pristine, Heroic, Mythic }

    public enum Element { None, Frost, Plague, Hellfire, Void, Storm, Blood, Holy }

    /// <summary>Behaviours that parts can grant. The combat code reads these, so new content can mix them freely.</summary>
    public enum Ability
    {
        None,
        Infect,      // victims killed while infected rise for your side for the fight
        Dive,        // leaps to its first target
        MultiShot,   // each attack also hits one more nearby enemy at 60%
        Bleed,       // damage over time
        Poison,      // damage over time that spreads on death
        Burn,        // damage over time, burned corpses may be destroyed
        Chill,       // slows target
        Chain,       // hits jump to 2 nearby enemies at 50%
        ArmorPierce, // ignores most armor, plus 2% max HP per hit
        Thorns,      // reflects 20% of melee damage taken
        HealAllies,  // heals the most hurt nearby ally on attack
        Knockback,   // pushes targets back
        Split,       // on death splits into 2 smaller copies
        Hunger,      // +1% HP and Attack per kill, forever
        Echo,        // every attack repeats at 35% (60% when Flying)
        Pact,        // 30% of damage taken is shared among nearby allies
        Undying,     // revives once per fight
        Frenzy,      // attack speed rises as HP falls
        Leadership,  // +3 Command for the legion
        Gluttony,    // +50% soul essence from its kills
        Explode,     // bursts on death, hurting nearby enemies
        Ranged,      // attacks with projectiles
        Cleave,      // attacks also hit enemies around the target at 40%
    }

    public enum Team { Legion, Enemy }

    /// <summary>Doctrine rules: checked top to bottom each time a minion thinks.</summary>
    public enum Rule
    {
        AttackNearest,
        AttackWeakest,
        AttackStrongest,
        AttackCasters,
        ProtectNecromancer,
        GuardWeakAlly,
        RetreatWhenLow,
        FocusElites,
    }

    /// <summary>The starting school: each one changes a rule of the game, not just a number.</summary>
    public enum School { Bonecaller, Plaguelord, Fleshsculptor, Soulbinder, Gravewarden, Beastmaster, Spiritcaller, Warlord }

    /// <summary>How a species fights. Doctrine still picks the target; the archetype changes how it gets there and strikes.</summary>
    public enum Archetype
    {
        Brawler,    // walks up and hits
        Assassin,   // picks off ranged and wounded targets, dashes in, then backs off while poison works
        Skirmisher, // hits and steps back
        Tank,       // slower, draws enemy attention, holds the line in front of the necromancer
        Berserker,  // charges the biggest threat, attacks faster as it bleeds
        Swarmer,    // spreads out to surround its target
        Artillery,  // keeps its distance and backs away from melee (ranged bodies only)
        Flyer,      // ignores crowding, flanks around to the back line
        Support,    // stays near the most hurt ally
    }

    /// <summary>Innate species traits. Most are read by combat; the rest describe the species' socket and fit data.</summary>
    public enum Perk
    {
        None,
        Adaptable, Pack, VenomGlands, BloodDrinker, Mob, PackHunter, ThickSkull, Regenerator, FrostHide,
        ScytheMaster, FireBreath, Shriek, Carapace, Volatile, Grasp, ArcaneSight, Grace, Bulwark,
    }

    public enum NodeType { Fight, Elite, Boss, Graveyard, Shrine, Ossuary, Altar, Market }
}
