# Dolphin Necromancer

A 2D roguelike about scavenging corpses and stitching them into an ever-growing undead legion. Built from the crafting brainstorm: every system in the phase plan is in, plus the run loop around it.

## Download

Get **DolphinNecromancer-Windows.zip** from the [latest release](https://github.com/EthanDolphinP/dolphin-necromancer/releases/latest), unzip it and run `DolphinNecromancer.exe`. Windows may warn that the app is unsigned: click **More info**, then **Run anyway**. A save from when the game was called Necromancer is copied over the first time you start it.

## Open in Unity

1. Open Unity Hub, choose **Add > Add project from disk**, and pick this `NecromancerGame` folder. It is set to Unity **2022.3.49f1** (the version your other project uses).
2. The first time it opens, the project creates and opens `Assets/Necromancer/Scenes/Necromancer.unity` for you. If it doesn't, use the menu **Dolphin Necromancer > Create Game Scene**.
3. Press **Play**. Everything (camera, UI, battles, art) is built at runtime, so there are no prefabs to wire up.

Extra menu items: **Dolphin Necromancer > Open Game Scene** and **Dolphin Necromancer > Delete Save** (clears the Phylactery and Codex).

The scripts also work if you copy `Assets/Necromancer` into another Unity 2022.3 project.

## What's in the game

- **Run loop**: endless floors. Each floor you pick one of three paths: Skirmish, Elite Hunt, Graveyard, Rune Shrine, Ossuary, Cursed Altar or Bone Market. Every 5th floor is a boss; every 10th a new biome (Catacombs, Goblin Warrens, Frozen Wastes, Drake Peaks, Abyssal Shore, Heavenly Ruins, then "Corrupted" mixed biomes forever).
- **Battles**: real-time auto-battle, top-down. Enemies choose targets with a weighted random roll, so luck matters. You control minions through **doctrines** (rule lists checked top to bottom), game speed (pause, 1x, 2x, 4x) and four spells: Corpse Explosion, Raise Fallen, Bone Shield, Rally. Blood, bone shards and gore stains everywhere.
- **Command load**: no legion cap, but every minion adds load. Over your Command, doctrine rules start failing; far over it, minions go berserk.
- **Scavenging**: every corpse is a choice: Take it (Bone Cart has limited room), Harvest its parts, Render it into Bone, Flesh, Ichor and elemental essence, or Burn it for soul essence. Leftovers rot. Dig deeper for more at the cost of Dread.
- **Crafting** (the Workbench): raise undead from corpses (7 types: Skeleton, Zombie, Ghoul, Wraith, Lich, Revenant, Bone Colossus), graft parts into sockets, carve runes, enchant, infuse soul essence, transmigrate a soul into a better body, fuse undead, write doctrines, upgrade the necromancer.
- **Unbounded growth**: Soul Level never caps. Every 10 levels adds Stability; every 25 levels the undead ascends, picks a boon and evolves its title (Skeleton > Bone Knight > Death Knight > Ossuary Lord > Ascended N...).
- **Stability and mutation**: each body has a Stability budget. Going over is allowed, but every new part may cause a mutation, good or bad.
- **Tags and synergies**: every part carries tags. Stack them to unlock hidden forms: Banshee (3 Spirit), Ossified (3 Bone), Abomination (3 Flesh), Feral (3 Beast), Pyre-born (2 Fire), Pestilent Swarm (Poison + Swarm), Skyborne (2 Flying), Titan (2 Big), Desecrated Saint, Tempest.
- **Corpse quality**: Rotten, Fresh, Pristine, Heroic, Mythic, plus a depth strength multiplier. Deeper floors and higher Dread roll better bodies.
- **Dread**: rises while you fight and dig. Strengthens enemies and summons hunters that go for the necromancer, but improves corpses. Fades as you descend.
- **Species matter**: every species has an archetype that changes how it fights on either side (Brawler, Assassin, Skirmisher, Tank, Berserker, Swarmer, Artillery, Flyer, Support), innate perks with real combat effects (Venom Glands, Pack, Pack Hunter, Regenerator, Frost Hide, Fire Breath, Shriek, Grace and more), socket multipliers (a spider's leg grafts take at x0.5, an ogre's arm grafts at x1.5), tag affinities (rats x1.3 with Poison) and a Great/Good/Okay/Poor fit with each undead type. A good fit gets more of the type's upsides and fewer of its downsides.
- **Scrapping**: break down an undead you no longer want to get back part of its raising cost, infused essence and enchants. Each graft and rune may survive.
- **Meta-progression**: at the end of a run, seal one soul in the **Phylactery** (deeper runs make it more likely to survive the pull). Bring it into a later run at your own risk: if it is destroyed there, it is gone. The Codex records discovered species, parts, runes, types and synergies.
- **Eight starting schools**, each a rule change with its own starting legion: Bonecaller (skeleton horde, bone piles), Plaguelord (every hit poisons, the sick may join for good), Fleshsculptor (mutations are mostly good and make undead stronger), Soulbinder (cheap infusion, rich fusion, safer Phylactery), Gravewarden (rewards a varied legion, bigger cart, better corpses), Beastmaster (beasts and Beast parts stronger), Spiritcaller (Wraith and Lich from the start, Spirit counts double) and Warlord (huge Command, extra doctrine slot).
- **Workbench quality of life**: grafts, runes and enchants can be sorted (name, socket, Stability, rarity, cost, tag, or by what they would add to the selected undead), filtered by socket and tag, and searched; each entry shows its stat change in green and red, including species multipliers. The legion and Bone Cart can be sorted, and the cart filtered by species. Hover tags, abilities, perks and corpses for explanations.

Content count: 16 species, 7 undead types, 19 grafts, 11 runes, 6 enchants, 10 quirks, 9 mutations, 8 ascension boons, 10 synergies.

## Asset Store packs (not included)

The Windows release uses art, music and sound from Asset Store packs: Bloodlines UI, Dreamcore Music, Leohpaz sound effects, Blood Decals and Effects, Gabriel Aguiar's Free Quick Effects and MicroVerse terrain textures. Their licences don't allow sharing the source files, so they are left out of this repository. Without them the game still runs from source, with the original placeholder look and no audio. If you own the packs, import them and run **Dolphin Necromancer > Build Windows .exe**: `Editor/NecroAssetsSetup.cs` hooks them up automatically.

## Where things live

```
Assets/Necromancer/
  Scripts/Core/      Enums, StatModifier/StatSheet, Balance (every scaling curve), Num (big-number formatting)
  Scripts/Defs/      ScriptableObject definitions: SpeciesDef, UndeadTypeDef, GraftDef, RuneDef, EnchantDef, QuirkDef
  Scripts/Content/   ContentLibrary: all built-in content and the synergy list
  Scripts/Run/       UndeadRecipe, StatResolver, RunState + MetaSave (save file), Crafting (all workbench verbs, enemies, map), Schools
  Scripts/Combat/    BattleManager, Unit (AI, doctrines, abilities), Gfx (placeholder art), GoreFX
  Scripts/UI/        GameUI: every screen (immediate-mode GUI)
  Scripts/GameManager.cs, NecroBootstrap.cs
  Editor/            Scene setup and menu items
  Resources/Necro/   Drop custom content assets here
```

## Adding content without code

Right-click in the Project window > **Create > Necro > Graft** (or Species, Rune, Enchant, Quirk, Undead Type). Give it a unique `id`, fill in stats, tags and abilities (for a species also its archetype, perks, socket multipliers, tag affinities and type fits), and save it in `Assets/Necromancer/Resources/Necro`. It joins the game on the next Play. An asset with the same id as a built-in one replaces it. To make a graft drop from a species, add its id to that species' Harvest Grafts list.

## Tuning

All the curves are in `Scripts/Core/Balance.cs`: enemy growth per floor (x1.13), corpse depth strength (x1.11), rewards (x1.15), soul cost (x1.10 per level) and soul power (x1.05 per level), Dread, Command and necromancer upgrades. The targets from the design doc are typical runs ending around floors 12 to 20 (about 30 minutes) and great runs reaching 40 to 60 (up to 2 hours). These numbers are first guesses: playtest and adjust.

## Not in yet (next steps)

- Real unit art: parts show as coloured lumps on socket positions. `GraftDef.sprite` is ready for real part sprites.
- Squads and captains, a branching multi-floor map, merchants with stock, daily seeds and leaderboards, the recipe book screen.
