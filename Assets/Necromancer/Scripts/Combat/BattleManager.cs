using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Necro
{
    public class FieldCorpse
    {
        public Corpse data;
        public Vector2 pos;
        public SpriteRenderer sr;
        public double bodyHp;
        public bool bonePile; // Bonecaller: what a fallen skeleton leaves. Explodable, not raisable or lootable.
    }

    public class FloatText
    {
        public Vector3 pos;
        public string text;
        public Color color;
        public float t;
        public float size;
    }

    public enum StatusFx { Poison, Burn, Frost }

    /// <summary>Runs one real-time fight. The player watches, sets speed and casts legion spells.</summary>
    public class BattleManager : MonoBehaviour
    {
        public static BattleManager I;

        public readonly List<Unit> legion = new List<Unit>();
        public readonly List<Unit> enemies = new List<Unit>();
        public readonly List<FieldCorpse> corpses = new List<FieldCorpse>();
        public readonly List<FloatText> texts = new List<FloatText>();
        public readonly List<UndeadRecipe> fallenRecipes = new List<UndeadRecipe>();
        public readonly List<UndeadRecipe> destroyed = new List<UndeadRecipe>();
        public readonly List<UndeadRecipe> recruits = new List<UndeadRecipe>(); // Plaguelord: enemies that joined for good

        public Unit necro;
        public Rect arena = new Rect(-11f, -6f, 22f, 12f);
        public bool over, victory;
        public float time;
        public double loadRatio;
        public double mana, maxMana = 100;
        public float rallyT, shieldT;
        public double essenceGained;
        public GoreFX gore;
        public NodeType node;

        RunState run;
        float berserkCheckT = 4f, hunterT, endT = -1;
        int huntersSpawned;

        class Proj
        {
            public Unit src, tgt;
            public double mult;
            public SpriteRenderer sr;
            public Vector2 pos;
        }
        readonly List<Proj> projs = new List<Proj>();

        public const double CostExplode = 30, CostRaise = 40, CostShield = 25, CostRally = 30;

        // ---------------- imported effects and sounds (all optional) ----------------
        static NecroAssets A => NecroAssets.I;
        static readonly Color UndeadBloodTint = new Color(0.45f, 0.28f, 0.28f);

        GameObject Fx(NecroAssets.Fx fx, Vector2 pos, float size = 1f, Color? tint = null, bool important = false, Vector2? dir = null)
            => FxSpawner.Spawn(fx, pos, size, transform, tint, important, dir);

        static void Sfx(AudioClip[] clips, float volume = 1f, float pitchVar = 0.08f, float maxDuration = 0f) => AudioManager.Play(clips, volume, pitchVar, maxDuration);

        /// <summary>Blood sprays thrown outward in random directions (deaths, explosions).</summary>
        void BloodBurst(Vector2 pos, float size, int sprays, bool undead)
        {
            if (A == null) return;
            for (int k = 0; k < sprays; k++)
                Fx(A.fxBloodBurst, pos, size, undead ? UndeadBloodTint : (Color?)null, false, Random.insideUnitCircle.normalized + Vector2.up * 0.3f);
        }

        public void OnStatus(Unit u, StatusFx s)
        {
            if (A == null || u == null) return;
            switch (s)
            {
                case StatusFx.Poison: Fx(A.fxPoison, u.Pos, 0.8f + 0.2f * u.size); Sfx(A.sfxPoison, 0.35f); break;
                case StatusFx.Burn: Fx(A.fxBurn, u.Pos, 0.8f + 0.2f * u.size); Sfx(A.sfxBurn, 0.3f); break;
                case StatusFx.Frost: Fx(A.fxFrost, u.Pos, 0.8f + 0.2f * u.size); Sfx(A.sfxFrost, 0.35f); break;
            }
        }

        // ---------------- setup ----------------
        public void Begin(RunState r, NodeType n, List<Crafting.EnemySpec> specs)
        {
            I = this;
            run = r;
            node = n;
            gore = gameObject.AddComponent<GoreFX>();
            mana = 60;
            BuildGround();

            necro = Spawn("Necromancer", new Vector2(arena.xMin + 1.5f, 0));
            necro.InitNecro(this, run);
            legion.Add(necro);

            int i = 0;
            foreach (var rec in run.legion)
            {
                int col = i / 8, row = i % 8;
                var pos = new Vector2(arena.xMin + 3.5f + col * 0.9f, (row - 3.5f) * 1.2f + Random.Range(-0.2f, 0.2f));
                var u = Spawn(rec.name, pos);
                u.Init(this, Team.Legion, rec, 1, 1);
                legion.Add(u);
                i++;
            }

            i = 0;
            foreach (var spec in specs) SpawnEnemy(spec, i++, false);
            ApplyTeamPerks(legion);
            ApplyTeamPerks(enemies);

            double load = run.Load;
            loadRatio = load / Math.Max(0.1, run.Command);
            foreach (var e in enemies) GameManager.I.meta.Discover("species:" + e.recipe.speciesId);
            if (A != null) Sfx(A.sfxBattleStart, 0.8f, 0f, 2f);
        }

        void BuildGround()
        {
            var biome = ContentLibrary.BiomeForFloor(run.floor);
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = biome.ground * 0.6f;
            Gfx.BuildGround(transform, arena, ContentLibrary.BiomeIndex(run.floor), run.floor, (int)node);
        }

        /// <summary>Mob: three or more of them on one side make each stronger.</summary>
        void ApplyTeamPerks(List<Unit> side)
        {
            int mob = side.Count(u => u.HasPerk(Perk.Mob));
            if (mob < 3) return;
            double m = 1 + Math.Min(0.3, 0.04 * mob);
            foreach (var u in side)
            {
                if (!u.HasPerk(Perk.Mob)) continue;
                u.maxHp *= m; u.hp = u.maxHp; u.atk *= m;
            }
        }

        Unit Spawn(string n, Vector2 pos)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            return go.AddComponent<Unit>();
        }

        Unit SpawnEnemy(Crafting.EnemySpec spec, int index, bool fromEdge)
        {
            float x = fromEdge ? arena.xMax - 0.5f : arena.xMax - 2.5f - (index / 7) * 1.0f;
            float y = fromEdge ? Random.Range(arena.yMin + 1, arena.yMax - 1) : ((index % 7) - 3f) * 1.4f + Random.Range(-0.2f, 0.2f);
            var u = Spawn(spec.recipe.name, new Vector2(x, y));
            u.isBoss = spec.boss;
            u.isElite = spec.elite;
            u.isHunter = spec.hunter;
            double hpMult = spec.boss ? Balance.BossHpMult(run.floor) : spec.elite ? 3 : spec.hunter ? 1.5 : 1;
            double atkMult = spec.boss ? Balance.BossAtkMult(run.floor) : spec.elite ? 1.5 : spec.hunter ? 1.6 : 1;
            u.Init(this, Team.Enemy, spec.recipe, hpMult, atkMult);
            u.sourceCorpse = new Corpse { speciesId = spec.recipe.speciesId, grade = Crafting.BumpGrade(spec.recipe.grade, run), vigor = Balance.CorpseVigor(run.floor) * (1 + run.dread / 300.0), floor = run.floor };
            enemies.Add(u);
            return u;
        }

        // ---------------- queries ----------------
        public List<Unit> Opponents(Team t) => t == Team.Legion ? enemies : legion;
        public List<Unit> Allies(Team t) => t == Team.Legion ? legion : enemies;

        public Unit Nearest(Unit from, List<Unit> list, float maxDist)
        {
            Unit best = null;
            float bd = maxDist * maxDist;
            foreach (var u in list)
            {
                if (u == null || !u.Alive || u == from) continue;
                float d = (u.Pos - from.Pos).sqrMagnitude;
                if (d < bd) { bd = d; best = u; }
            }
            return best;
        }

        public Unit NearestAny(Unit from)
        {
            var a = Nearest(from, legion, 6);
            var b = Nearest(from, enemies, 6);
            if (a == null) return b;
            if (b == null) return a;
            return (a.Pos - from.Pos).sqrMagnitude < (b.Pos - from.Pos).sqrMagnitude ? a : b;
        }

        public List<Unit> NearbyOpponents(Unit src, Vector2 pos, float radius, Unit exclude)
        {
            var list = new List<Unit>();
            foreach (var u in Opponents(src.team))
                if (u.Alive && u != exclude && (u.Pos - pos).sqrMagnitude < radius * radius) list.Add(u);
            list.Sort((a, b) => (a.Pos - pos).sqrMagnitude.CompareTo((b.Pos - pos).sqrMagnitude));
            return list;
        }

        /// <summary>
        /// Weighted random targeting: distance, low HP, casters and threat all add weight, then a roll decides.
        /// This is where luck enters: a fragile, heavily invested minion can be picked and a fight can swing.
        /// </summary>
        public Unit WeightedPick(Unit from)
        {
            var foes = Opponents(from.team);
            double total = 0;
            var weights = new List<(Unit u, double w)>();
            double maxThreat = 0.0001;
            int guards = 0;
            foreach (var f in foes)
                if (f.Alive) { maxThreat = Math.Max(maxThreat, f.Threat); if (!f.isNecro) guards++; }
            foreach (var f in foes)
            {
                if (!f.Alive) continue;
                float d = (f.Pos - from.Pos).magnitude;
                // Ordinary enemies only go for the necromancer when it is close or its legion is gone. Dread hunters still dive past.
                if (f.isNecro && from.team == Team.Enemy && !from.isHunter && guards > 0 && d > 4f) continue;
                double w = 0.15 + 2.0 / (1.0 + d * 0.5) + (1 - f.HpFrac) * 0.6 + (f.ranged ? 0.25 : 0) + f.Threat / maxThreat * 0.3 + Random.value * 0.6;
                if (f.isNecro) w *= from.isHunter ? 6 : 0.35;
                if (f.arch == Archetype.Tank) w *= 1.35; // tanks draw attention
                w = w * w;
                weights.Add((f, w));
                total += w;
            }
            if (weights.Count == 0) return null;
            double x = Random.value * total;
            foreach (var (u, w) in weights)
            {
                x -= w;
                if (x <= 0) return u;
            }
            return weights[weights.Count - 1].u;
        }

        public Vector2 Separation(Unit u)
        {
            Vector2 push = Vector2.zero;
            var list = Allies(u.team);
            float r = 0.38f * u.size + 0.15f;
            foreach (var o in list)
            {
                if (o == u || !o.Alive) continue;
                Vector2 d = u.Pos - o.Pos;
                float min = r + 0.38f * o.size;
                float m = d.magnitude;
                if (m < min && m > 0.0001f) push += d / m * (min - m) / min;
                else if (m <= 0.0001f) push += Random.insideUnitCircle * 0.1f;
            }
            return push;
        }

        // ---------------- command load ----------------
        public bool RuleFails(Unit u)
        {
            if (rallyT > 0) return false;
            if (u.recipe != null && u.recipe.HasQuirk("loyal")) return false;
            return Random.value < Balance.RuleFailChance(loadRatio);
        }

        public double RallyMult(Team t) => t == Team.Legion && rallyT > 0 ? 1.25 : 1.0;

        // ---------------- combat ----------------
        public void Shoot(Unit src, Unit tgt, double mult)
        {
            var c = src.isNecro ? new Color(0.5f, 1f, 0.6f) : src.team == Team.Legion ? new Color(0.75f, 0.5f, 1f) : new Color(1f, 0.6f, 0.2f);
            var sr = Gfx.MakeSprite("bolt", transform, Gfx.Soft, c, 30, 0.35f);
            sr.transform.position = src.Pos;
            projs.Add(new Proj { src = src, tgt = tgt, mult = mult, sr = sr, pos = src.Pos });
            if (A != null) Sfx(A.sfxShoot, 0.22f, 0.15f);
        }

        public void Strike(Unit src, Unit dst, double mult, bool melee, bool proc)
        {
            if (src == null || dst == null || !dst.Alive) return;
            double amt = src.atk * mult * Random.Range(0.85f, 1.15f);
            DealDamage(src, dst, amt, melee, proc);
        }

        public void DealDamage(Unit src, Unit dst, double amt, bool melee, bool proc)
        {
            if (dst == null || !dst.Alive) return;
            if (Random.value * 100 < dst.dodge && (src == null || !src.HasPerk(Perk.ArcaneSight)))
            {
                AddText(dst.Pos, "dodge", new Color(0.7f, 0.7f, 0.7f), 0.8f);
                if (A != null && !proc) Sfx(A.sfxDodge, 0.4f);
                return;
            }
            bool crit = src != null && Random.value * 100 < src.crit + (proc ? 0 : src.critBonusOnce);
            if (src != null && !proc) src.critBonusOnce = 0;
            if (crit && !dst.HasPerk(Perk.Carapace)) amt *= src.HasPerk(Perk.ScytheMaster) ? 2.6 : 2;
            amt *= PerkDamageMult(src, dst, melee, proc);

            double arm = dst.armor;
            if (src != null && src.HasPerk(Perk.ArcaneSight)) arm *= 0.7;
            if (src != null && src.res != null && src.res.Has(Ability.ArmorPierce))
            {
                arm *= 0.25;
                amt += Math.Min(dst.maxHp * 0.02, src.atk * 2) * (proc ? 0.5 : 1);
            }
            amt *= 1 - arm / 100.0;
            if (dst.team == Team.Legion && shieldT > 0) amt *= 0.6;

            if (dst.res != null && dst.res.Has(Ability.Pact))
            {
                var mates = Allies(dst.team).Where(a => a.Alive && a != dst && !a.isNecro && (a.Pos - dst.Pos).sqrMagnitude < 9).ToList();
                if (mates.Count > 0)
                {
                    double share = amt * 0.3;
                    amt -= share;
                    foreach (var m in mates) m.TakeDamage(share / mates.Count, src);
                }
            }

            if (amt >= dst.maxHp * 0.04 || crit || dst.isNecro || dst.isBoss)
                AddText(dst.Pos + Vector2.up * 0.4f, Num.F(amt) + (crit ? "!" : ""), crit ? new Color(1f, 0.85f, 0.2f) : dst.team == Team.Legion ? new Color(1f, 0.45f, 0.45f) : Color.white, crit ? 1.3f : 1f);

            float sev = Mathf.Clamp01((float)(amt / dst.maxHp));
            if (src != null)
            {
                bool undeadVictim = dst.team == Team.Legion && !dst.isNecro;
                // pack blood spray for hits that matter (and some of the rest); the procedural droplets still leave stains
                bool sprayed = A != null && (sev > 0.06f || crit || Random.value < 0.3f) &&
                               Fx(A.fxBloodHit, dst.Pos, 0.6f + sev * 1.4f + (crit ? 0.4f : 0f), undeadVictim ? UndeadBloodTint : (Color?)null, false, dst.Pos - src.Pos) != null;
                gore.Splash(dst.Pos, dst.Pos - src.Pos, sprayed ? 1 + (int)(sev * 5) : 2 + (int)(sev * 14), undeadVictim ? GoreFX.DarkBlood : GoreFX.Blood, 2f + sev * 4f);
                if (A != null && !proc)
                {
                    Sfx(melee ? A.sfxMeleeHit : A.sfxRangedHit, melee ? 0.5f : 0.4f);
                    if (crit) Sfx(A.sfxCrit, 0.75f);
                }
            }

            dst.TakeDamage(amt, src);

            if (src != null && src.Alive && src.lifesteal > 0) src.Heal(amt * src.lifesteal / 100.0);
            if (!proc && src != null) OnHitEffects(src, dst, amt, melee);
        }

        /// <summary>Species perks that change how much a hit deals.</summary>
        double PerkDamageMult(Unit src, Unit dst, bool melee, bool proc)
        {
            double m = 1;
            if (src != null && src.res != null)
            {
                if (src.HasPerk(Perk.Pack))
                {
                    int n = 0;
                    foreach (var a in Allies(src.team))
                        if (a != src && a.Alive && a.recipe != null && src.recipe != null && a.recipe.speciesId == src.recipe.speciesId && (a.Pos - src.Pos).sqrMagnitude < 9f) n++;
                    m *= 1 + 0.06 * Math.Min(8, n);
                }
                if (src.HasPerk(Perk.PackHunter))
                    foreach (var a in Allies(src.team))
                        if (a != src && a.Alive && a.target == dst) { m *= 1.3; break; }
                if (dst.HasPerk(Perk.Regenerator) && (src.res.HasTag(Tag.Fire) || src.res.Has(Ability.Burn))) m *= 1.5;
            }
            if (!melee && !proc && dst.HasPerk(Perk.Bulwark)) m *= 0.85;
            return m;
        }

        /// <summary>Fire Breath: the attack also scorches enemies in a short cone past the target.</summary>
        public void FireBreath(Unit src, Unit tgt)
        {
            if (tgt == null) return;
            Vector2 dir = (tgt.Pos - src.Pos).normalized;
            bool any = false;
            foreach (var o in NearbyOpponents(src, tgt.Pos, 1.8f, tgt))
            {
                Vector2 to = o.Pos - tgt.Pos;
                if (to.sqrMagnitude > 0.01f && Vector2.Angle(dir, to) > 60f) continue;
                DealDamage(src, o, src.atk * 0.35, false, true);
                any = true;
            }
            if (any && A != null) Fx(A.fxBurn, tgt.Pos + dir * 0.6f, 0.8f);
        }

        void OnHitEffects(Unit src, Unit dst, double amt, bool melee)
        {
            var r = src.res;
            if (r == null) return;
            if (r.Has(Ability.Infect) && src.team == Team.Legion) dst.infected = true;
            bool venom = src.HasPerk(Perk.VenomGlands);
            if (r.Has(Ability.Poison)) dst.ApplyPoison(src.atk * 0.15 * r.Pot(Ability.Poison) * (venom ? 1.6 : 1), venom ? 6f : 4f);
            if (r.Has(Ability.Burn)) dst.ApplyBurn(src.atk * 0.2 * r.Pot(Ability.Burn) * (dst.HasPerk(Perk.Regenerator) ? 1.5 : 1), 3f);
            if (r.Has(Ability.Chill)) dst.ApplyChill(2f);
            if (r.Has(Ability.Bleed)) dst.ApplyBleed(src.atk * 0.12 * r.Pot(Ability.Bleed) * (src.HasPerk(Perk.PackHunter) ? 1.5 : 1), 5f);
            if (src.HasPerk(Perk.Grasp)) dst.ApplyChill(0.8f, true);
            if (src.HasPerk(Perk.Shriek) && dst.Alive && Random.value < (dst.isBoss ? 0.1f : 0.2f))
            {
                dst.ForceRetarget(src);
                AddText(dst.Pos + Vector2.up * 0.5f, "shriek", new Color(0.9f, 0.8f, 1f), 0.8f);
            }
            if (r.Has(Ability.Knockback) && dst.Alive && !dst.isBoss && !dst.HasPerk(Perk.ThickSkull))
            {
                Vector2 d = (dst.Pos - src.Pos).normalized * 0.7f;
                dst.transform.position += (Vector3)d;
            }
            if (r.Has(Ability.Chain))
            {
                var near = NearbyOpponents(src, dst.Pos, 3f, dst);
                for (int i = 0; i < 2 && i < near.Count; i++)
                {
                    gore.Splash(near[i].Pos, Vector2.up, 3, new Color(1f, 1f, 0.5f), 2f);
                    if (A != null) { Fx(A.fxStorm, near[i].Pos, 0.9f); Sfx(A.sfxStorm, 0.3f); }
                    DealDamage(src, near[i], amt * 0.5, false, true);
                }
            }
            if (r.Has(Ability.Cleave))
            {
                foreach (var o in NearbyOpponents(src, dst.Pos, 1.6f, dst)) DealDamage(src, o, amt * 0.4, false, true);
            }
            if (melee && dst.Alive && dst.res != null && dst.res.Has(Ability.Thorns))
                DealDamage(dst, src, amt * 0.2 * dst.res.Pot(Ability.Thorns), false, true);
        }

        public void AddText(Vector2 pos, string s, Color c, float size)
        {
            if (texts.Count > 90) texts.RemoveAt(0);
            texts.Add(new FloatText { pos = pos + Random.insideUnitCircle * 0.15f, text = s, color = c, t = 0.9f, size = size });
        }

        // ---------------- death ----------------
        public void Kill(Unit u, Unit killer)
        {
            if (u == null || u.hp > 0) return;
            if (!legion.Contains(u) && !enemies.Contains(u)) return;

            if (u.TryUndying())
            {
                AddText(u.Pos, "UNDYING", new Color(0.4f, 1f, 0.6f), 1.4f);
                gore.Splash(u.Pos, Vector2.up, 10, GoreFX.Ichor, 3f);
                if (A != null) { Fx(A.fxHeal, u.Pos, 1f + 0.3f * u.size, null, true); Sfx(A.sfxHeal, 0.7f); }
                return;
            }

            u.hp = 0;
            bool undead = u.team == Team.Legion;
            gore.Burst(u.Pos, u.size * (u.isBoss ? 2 : 1), undead, u.isNecro ? Color.black : (u.recipe != null ? u.recipe.Species.color : Color.gray));
            if (A != null)
            {
                BloodBurst(u.Pos, u.size * (u.isBoss ? 1.6f : 1f), u.isBoss ? 5 : u.isElite ? 3 : 2, undead);
                Sfx(undead ? A.sfxUndeadDeath : A.sfxDeath, u.isBoss || u.isNecro ? 1f : 0.6f);
            }
            legion.Remove(u);
            enemies.Remove(u);

            if (killer != null && killer.team == Team.Legion && killer.recipe != null && !killer.isTemp && !killer.isCopy && u.team == Team.Enemy)
            {
                killer.recipe.kills++;
                if (killer.res.Has(Ability.Hunger))
                {
                    killer.recipe.hungerStacks += killer.res.Count(Ability.Hunger);
                    killer.maxHp *= 1.01; killer.atk *= 1.01;
                }
            }

            if (u.res != null && u.res.Has(Ability.Explode))
            {
                gore.Splash(u.Pos, Vector2.up, 25, GoreFX.Ichor, 5f);
                if (A != null) { Fx(A.fxCorpseExplosion, u.Pos, 0.6f, new Color(0.5f, 1f, 0.6f)); Sfx(A.sfxCorpseExplosion, 0.6f); }
                double boom = u.maxHp * 0.25 * Math.Max(1, u.res.Pot(Ability.Explode)) * (u.HasPerk(Perk.Volatile) ? 1.5 : 1);
                foreach (var o in Opponents(u.team).ToList())
                    if (o.Alive && (o.Pos - u.Pos).sqrMagnitude < 4) DealDamage(u, o, boom, false, true);
            }

            if (u.team == Team.Enemy) EnemyDied(u, killer);
            else LegionDied(u, killer);

            Destroy(u.gameObject);
            CheckEnd();
        }

        void EnemyDied(Unit u, Unit killer)
        {
            run.kills++;
            double reward = 2.0 * Balance.RewardScale(run.floor) * Balance.GradeMult(u.recipe.grade) * (u.isBoss ? 12 : u.isElite ? 3 : u.isHunter ? 2.5 : 1);
            if (killer != null && killer.res != null && killer.res.Has(Ability.Gluttony)) reward *= 1.5;
            run.essence += reward;
            essenceGained += reward;
            if (u.isBoss || u.isElite) run.runeFragments += u.isBoss ? 0 : (Random.value < 0.5f ? 1 : 0);

            // plague spreads from the dead
            if (u.poisoned && killer != null && killer.res != null && killer.res.Has(Ability.Poison))
            {
                int n = killer.res.HasTag(Tag.Swarm) || killer.res.synergies.Any(s => s.id == "pestilent") ? 4 : 2;
                foreach (var o in NearbyOpponents(killer, u.Pos, 3f, u).Take(n)) o.ApplyPoison(killer.atk * 0.15, 4f);
            }

            // Plaguelord: the sick sometimes stay
            if (run.school == School.Plaguelord && (u.infected || u.poisoned) && killer != null && killer.team == Team.Legion
                && !u.isBoss && recruits.Count < 2 && Random.value < 0.25f)
            {
                var rec = Crafting.NewRecipe(u.recipe.speciesId, "zombie", CorpseGrade.Rotten, Balance.CorpseVigor(run.floor), run.rng);
                rec.uid = 0;
                recruits.Add(rec);
                AddText(u.Pos, "JOINS YOU", new Color(0.6f, 1f, 0.4f), 1.3f);
                if (A != null) { Fx(A.fxRaise, u.Pos, 0.6f); Sfx(A.sfxRaise, 0.4f, 0.08f, 0.9f); }
                return;
            }

            if (u.infected && killer != null && killer.team == Team.Legion)
            {
                // rises for you, for this fight only
                var r = new UndeadRecipe { name = "Risen " + u.recipe.Species.Name, speciesId = u.recipe.speciesId, typeId = "zombie", grade = u.recipe.grade, vigor = u.recipe.vigor };
                var z = Spawn(r.name, u.Pos);
                z.isTemp = true;
                z.Init(this, Team.Legion, r, 0.4, 0.4);
                z.sourceCorpse = u.sourceCorpse;
                legion.Add(z);
                AddText(u.Pos, "RISES", new Color(0.6f, 1f, 0.4f), 1.2f);
                if (A != null) { Fx(A.fxRaise, u.Pos, 0.6f); Sfx(A.sfxRaise, 0.4f, 0.08f, 0.9f); }
                return;
            }

            if (u.burning && Random.value < 0.5f)
            {
                AddText(u.Pos, "burned to ash", new Color(1f, 0.6f, 0.2f), 0.9f);
                if (A != null) Fx(A.fxBurn, u.Pos, 1.2f);
                return;
            }
            AddCorpse(u.sourceCorpse, u.Pos, u.maxHp);
        }

        void LegionDied(Unit u, Unit killer)
        {
            if (u.isNecro)
            {
                over = true;
                victory = false;
                endT = 0;
                if (A != null) Sfx(A.sfxDefeat, 1f, 0f, 3f);
                return;
            }
            if (u.isTemp)
            {
                if (u.sourceCorpse != null) AddCorpse(u.sourceCorpse, u.Pos, u.maxHp / 0.4);
                return;
            }
            if (u.res.Has(Ability.Split) && !u.isCopy)
            {
                bool big = u.res.HasTag(Tag.Big);
                double m = big ? 0.6 : 0.4;
                for (int k = 0; k < 2; k++)
                {
                    var copyRec = u.recipe.Clone();
                    copyRec.name = u.recipe.name + " shard";
                    if (!big) copyRec.grafts.Clear();
                    var c = Spawn(copyRec.name, u.Pos + Random.insideUnitCircle * 0.5f);
                    c.isCopy = true;
                    c.Init(this, Team.Legion, copyRec, m, m);
                    legion.Add(c);
                }
                AddText(u.Pos, "SPLITS", new Color(0.8f, 0.8f, 1f), 1.2f);
            }
            if (u.isCopy) return;

            bool holy = killer != null && killer.res != null && killer.res.HasTag(Tag.Holy);
            bool fire = killer != null && killer.res != null && killer.res.Has(Ability.Burn);
            double destroyChance = holy ? 0.75 : fire ? 0.35 : 0;
            if (Random.value < destroyChance)
            {
                destroyed.Add(u.recipe);
                AddText(u.Pos, holy ? "PURGED" : "BURNED", new Color(1f, 0.8f, 0.3f), 1.4f);
                if (A != null) Fx(holy ? A.fxHeal : A.fxBurn, u.Pos, 1.2f, holy ? new Color(1f, 0.9f, 0.5f) : (Color?)null, true);
            }
            else fallenRecipes.Add(u.recipe);

            if (run.school == School.Bonecaller && u.recipe.typeId == "skeleton")
                AddCorpse(new Corpse { speciesId = u.recipe.speciesId, grade = u.recipe.grade, vigor = u.recipe.vigor, floor = run.floor }, u.Pos, u.maxHp, true);
        }

        void AddCorpse(Corpse c, Vector2 pos, double hpValue, bool bonePile = false)
        {
            if (c == null) return;
            var col = bonePile ? new Color(0.85f, 0.8f, 0.65f) : Color.Lerp(c.Species.color, new Color(0.3f, 0f, 0f), 0.55f);
            var sr = Gfx.MakeSprite(bonePile ? "bones" : "corpse", transform, Gfx.Circle, col, 2, 0.5f * c.Species.size);
            sr.transform.position = pos;
            sr.transform.localScale = new Vector3(sr.transform.localScale.x * 1.3f, sr.transform.localScale.y * (bonePile ? 0.45f : 0.7f), 1);
            corpses.Add(new FieldCorpse { data = c, pos = pos, sr = sr, bodyHp = hpValue, bonePile = bonePile });
        }

        public int RaisableCorpses => corpses.Count(c => !c.bonePile);
        public float RallyDuration => run != null && run.school == School.Warlord ? 10f : 6f;

        void CheckEnd()
        {
            if (over) return;
            if (enemies.Count == 0)
            {
                over = true;
                victory = true;
                endT = 0;
                if (A != null) Sfx(A.sfxVictory, 1f, 0f, 3f);
            }
        }

        // ---------------- spells ----------------
        public bool CanCast(double cost) => !over && mana >= cost;

        public void CastCorpseExplosion()
        {
            if (!CanCast(CostExplode) || corpses.Count == 0) return;
            FieldCorpse best = null;
            int bestN = -1;
            foreach (var c in corpses)
            {
                int n = enemies.Count(e => e.Alive && (e.Pos - c.pos).sqrMagnitude < 6.25f);
                if (n > bestN || (n == bestN && best != null && c.bodyHp > best.bodyHp)) { bestN = n; best = c; }
            }
            if (best == null) return;
            mana -= CostExplode;
            corpses.Remove(best);
            if (best.sr) Destroy(best.sr.gameObject);
            gore.Burst(best.pos, 2.2f, false, best.data.Species.color);
            gore.Splash(best.pos, Vector2.up, 40, GoreFX.Blood, 7f);
            if (A != null)
            {
                Fx(A.fxCorpseExplosion, best.pos, 1f, null, true);
                BloodBurst(best.pos, 1.1f, 4, false);
                Sfx(A.sfxCorpseExplosion, 1f);
            }
            double dmg = best.bodyHp * 0.6 * (1 + 0.15 * run.spellLevel);
            foreach (var e in enemies.ToList())
                if (e.Alive && (e.Pos - best.pos).sqrMagnitude < 6.25f) DealDamage(necro, e, dmg, false, true);
            AddText(best.pos, "CORPSE EXPLOSION", new Color(1f, 0.3f, 0.2f), 1.5f);
        }

        public void CastRaiseFallen()
        {
            if (!CanCast(CostRaise) || RaisableCorpses == 0) return;
            var best = corpses.Where(c => !c.bonePile).OrderByDescending(c => c.bodyHp).First();
            mana -= CostRaise;
            corpses.Remove(best);
            if (best.sr) Destroy(best.sr.gameObject);
            var r = new UndeadRecipe { name = "Raised " + best.data.Species.Name, speciesId = best.data.speciesId, typeId = "skeleton", grade = best.data.grade, vigor = Balance.EnemyPower(run.floor, run.dread) };
            var u = Spawn(r.name, best.pos);
            u.isTemp = true;
            u.Init(this, Team.Legion, r, 0.5, 0.5);
            u.sourceCorpse = best.data;
            legion.Add(u);
            gore.Splash(best.pos, Vector2.up, 12, GoreFX.DarkBlood, 3f);
            AddText(best.pos, "RISE", new Color(0.6f, 1f, 0.6f), 1.3f);
            if (A != null) { Fx(A.fxRaise, best.pos, 1f, null, true); Sfx(A.sfxRaise, 0.9f, 0.08f, 1.1f); }
        }

        public void CastBoneShield()
        {
            if (!CanCast(CostShield)) return;
            mana -= CostShield;
            shieldT = 6f;
            foreach (var u in legion) if (u.Alive) gore.Chunks(u.Pos, 2, GoreFX.BoneCol, 0.08f);
            if (A != null)
            {
                int shown = 0;
                foreach (var u in legion)
                {
                    if (!u.Alive || (!u.isNecro && shown >= 10)) continue;
                    var go = Fx(A.fxShield, u.Pos, u.isNecro ? 1.4f : 0.7f * u.size, null, u.isNecro);
                    if (go != null) { go.transform.SetParent(u.transform, true); shown++; }
                }
                Sfx(A.sfxBoneShield, 0.9f);
            }
        }

        public void CastRally()
        {
            if (!CanCast(CostRally)) return;
            mana -= CostRally;
            rallyT = RallyDuration;
            foreach (var u in legion) u.berserkT = 0;
            AddText(necro != null ? necro.Pos : Vector2.zero, "RALLY!", new Color(0.9f, 0.8f, 1f), 1.5f);
            if (A != null)
            {
                if (necro != null) Fx(A.fxRally, necro.Pos, 1.6f, null, true);
                Sfx(A.sfxRally, 0.9f);
            }
        }

        // ---------------- loop ----------------
        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                texts[i].t -= dt / Mathf.Max(0.01f, Time.timeScale);
                texts[i].pos += Vector3.up * dt * 0.8f;
                if (texts[i].t <= 0) texts.RemoveAt(i);
            }
            UpdateProjectiles(dt);

            if (over)
            {
                if (endT >= 0)
                {
                    endT += Time.unscaledDeltaTime;
                    if (endT > 1.5f)
                    {
                        endT = -1;
                        GameManager.I.OnBattleEnd(this);
                    }
                }
                return;
            }

            time += dt;
            mana = Math.Min(maxMana, mana + dt * (7 + run.spellLevel * 0.5));
            rallyT -= dt;
            shieldT -= dt;
            run.dread += Balance.DreadPerSecond * dt;

            // Overloaded legions break ranks: minions go berserk and attack whatever is closest.
            berserkCheckT -= dt;
            if (berserkCheckT <= 0)
            {
                berserkCheckT = 4f;
                double chance = Math.Max(0, (loadRatio - 1.5) * 0.25);
                if (rallyT <= 0 && chance > 0)
                    foreach (var u in legion)
                        if (!u.isNecro && !u.isTemp && (u.recipe == null || !u.recipe.HasQuirk("loyal")) && Random.value < chance)
                        {
                            u.berserkT = 3f;
                            AddText(u.Pos, "BERSERK", Color.red, 1.1f);
                        }
            }

            // Dread: linger too long and hunters come for the necromancer.
            if (run.dread >= 30)
            {
                hunterT -= dt;
                if (hunterT <= 0)
                {
                    hunterT = Mathf.Max(8f, 22f - (float)run.dread / 10f);
                    int n = 1 + (int)(run.dread / 60);
                    for (int k = 0; k < n; k++)
                    {
                        var spec = Crafting.MakeEnemy(run.floor, run.dread, false, false, true, run.rng);
                        var h = SpawnEnemy(spec, huntersSpawned++, true);
                        if (A != null && h != null) Fx(A.fxVoid, h.Pos, 1.2f, null, true);
                    }
                    AddText(new Vector2(arena.xMax - 1, 0), "HUNTERS!", new Color(1f, 0.3f, 0.3f), 1.5f);
                }
            }
        }

        void UpdateProjectiles(float dt)
        {
            for (int i = projs.Count - 1; i >= 0; i--)
            {
                var p = projs[i];
                if (p.tgt == null || !p.tgt.Alive || p.src == null)
                {
                    if (p.sr) Destroy(p.sr.gameObject);
                    projs.RemoveAt(i);
                    continue;
                }
                Vector2 d = p.tgt.Pos - p.pos;
                float step = 11f * dt;
                if (d.magnitude <= step + 0.1f)
                {
                    Strike(p.src, p.tgt, p.mult, false, p.mult < 1.0);
                    if (p.sr) Destroy(p.sr.gameObject);
                    projs.RemoveAt(i);
                    continue;
                }
                p.pos += d.normalized * step;
                if (p.sr) p.sr.transform.position = p.pos;
            }
        }

        /// <summary>Called when the fight is over: temps collapse back into corpses so nothing is lost.</summary>
        public void CollapseTemps()
        {
            foreach (var u in legion.ToList())
            {
                if (u.isTemp && u.sourceCorpse != null) AddCorpse(u.sourceCorpse, u.Pos, u.maxHp);
            }
            corpses.RemoveAll(c => c.bonePile);
        }
    }
}
