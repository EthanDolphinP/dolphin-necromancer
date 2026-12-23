using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Necro
{
    /// <summary>
    /// One body on the battlefield. Spawned from a recipe, reads its resolved stats and abilities,
    /// and runs the AI. It never owns build data: kills and Hunger stacks are written back to the recipe.
    /// </summary>
    public class Unit : MonoBehaviour
    {
        public Team team;
        public UndeadRecipe recipe;
        public Resolved res;
        public string label;

        public double maxHp, hp, atk, aspd, move, range, armor, crit, dodge, lifesteal, regen;
        public bool isNecro, isBoss, isElite, isHunter, isTemp, isCopy, ranged;
        public float size = 1f;
        public Corpse sourceCorpse;      // the body it will leave behind (enemies and raised temps)

        public Unit target;
        public Unit lastAttacker;
        public bool retreating;
        public float berserkT;
        public bool infected;
        public bool burning => burnT > 0;
        public bool poisoned => poisonT > 0;

        float thinkT, atkCd;
        bool dived, usedUndying;

        // archetype state: how this body fights (doctrine still chooses who)
        public Archetype arch = Archetype.Brawler;
        public double critBonusOnce;     // assassin: extra crit chance on the strike after a dash
        float backT, holdT, auraT, flankSign = 1f, swarmAng;
        bool dashing;
        Vector2 backDir;
        Unit supportAlly;
        double poisonDps, burnDps, bleedDps;
        float poisonT, burnT, bleedT, chillT;

        BattleManager bm;
        Transform vis;
        SpriteRenderer bodySr, hpFill, ring;
        Color baseCol;
        float flashT, lungeT;
        Vector2 lungeDir;

        public Vector2 Pos => transform.position;
        public bool Alive => hp > 0;
        public double HpFrac => maxHp <= 0 ? 0 : hp / maxHp;
        public double Threat => atk * aspd;

        // ---------------- setup ----------------
        public void Init(BattleManager manager, Team t, UndeadRecipe r, double hpMult, double atkMult)
        {
            bm = manager;
            team = t;
            recipe = r;
            res = StatResolver.Resolve(r);
            label = r.name;
            var s = res.stats;
            maxHp = s[Stat.MaxHP] * hpMult;
            hp = maxHp;
            atk = s[Stat.Attack] * atkMult;
            aspd = s[Stat.AttackSpeed];
            move = s[Stat.MoveSpeed];
            range = s[Stat.Range];
            armor = s[Stat.Armor];
            crit = s[Stat.Crit];
            dodge = s[Stat.Dodge];
            lifesteal = s[Stat.Lifesteal];
            regen = s[Stat.Regen];
            ranged = res.ranged;
            size = res.size * (isBoss ? 1.5f : 1f);
            atkCd = Random.Range(0.1f, 0.6f);
            arch = res.archetype;
            if (arch == Archetype.Artillery && !ranged) arch = Archetype.Brawler;
            if (arch == Archetype.Tank) { move *= 0.85; if (t == Team.Legion) holdT = 10f; }
            flankSign = Random.value < 0.5f ? -1f : 1f;
            swarmAng = Random.Range(0f, Mathf.PI * 2f);
            BuildVisual();
        }

        public bool HasPerk(Perk p) => res != null && res.HasPerk(p);

        public void InitNecro(BattleManager manager, RunState run)
        {
            bm = manager;
            team = Team.Legion;
            isNecro = true;
            label = "You";
            res = new Resolved();
            res.abilities[Ability.Ranged] = 1;
            maxHp = run.NecroMaxHP;
            hp = maxHp;
            atk = Balance.NecroBolt(run.spellLevel);
            aspd = 0.9;
            move = 2.4;
            range = 6;
            armor = 10;
            ranged = true;
            size = 1f;
            BuildVisual();
        }

        void BuildVisual()
        {
            vis = new GameObject("vis").transform;
            vis.SetParent(transform, false);
            vis.localScale = Vector3.one * (0.55f * size);

            Color teamCol = team == Team.Legion ? new Color(0.45f, 0.2f, 0.7f, 0.9f) : new Color(0.6f, 0.05f, 0.05f, 0.9f);
            if (isBoss) teamCol = new Color(1f, 0.75f, 0.2f, 1f);
            else if (isElite) teamCol = new Color(1f, 0.45f, 0.1f, 1f);
            else if (isHunter) teamCol = new Color(0.9f, 0.9f, 0.9f, 1f);
            ring = Gfx.MakeSprite("ring", vis, Gfx.Circle, teamCol, 9, 1.18f);

            if (isNecro)
            {
                baseCol = new Color(0.12f, 0.08f, 0.16f);
                bodySr = Gfx.MakeSprite("body", vis, Gfx.Circle, baseCol, 10, 1f);
                Gfx.MakeSprite("hood", vis, Gfx.Circle, new Color(0.5f, 1f, 0.6f), 12, 0.25f).transform.localPosition = new Vector3(0.12f, 0.15f);
                Gfx.MakeSprite("hood2", vis, Gfx.Circle, new Color(0.5f, 1f, 0.6f), 12, 0.25f).transform.localPosition = new Vector3(-0.12f, 0.15f);
            }
            else
            {
                var sp = recipe.Species;
                var ty = recipe.Type;
                baseCol = recipe.typeId == ContentLibrary.LivingType ? sp.color : Color.Lerp(sp.color, ty.color, 0.55f);
                if (recipe.typeId == "wraith") baseCol.a = 0.6f;
                bodySr = Gfx.MakeSprite("body", vis, Gfx.Circle, baseCol, 10, 1f);
                // Grafts shown as coloured lumps on their sockets: a stand-in until real part sprites exist.
                var counts = new Dictionary<Socket, int>();
                foreach (var gid in recipe.grafts)
                {
                    var g = ContentLibrary.GetGraft(gid);
                    if (g == null) continue;
                    counts.TryGetValue(g.socket, out var idx);
                    counts[g.socket] = idx + 1;
                    var part = Gfx.MakeSprite(g.Id, vis, g.sprite != null ? g.sprite : Gfx.Circle, g.color, 11, 0.32f);
                    part.transform.localPosition = Gfx.SocketOffset(g.socket, idx);
                }
                if (recipe.enchants.Count > 0)
                {
                    var e = ContentLibrary.GetEnchant(recipe.enchants[0]);
                    if (e != null) Gfx.MakeSprite("aura", vis, Gfx.Soft, new Color(e.color.r, e.color.g, e.color.b, 0.5f), 8, 1.6f);
                }
                // eyes
                Color eye = team == Team.Legion ? new Color(0.4f, 1f, 0.6f) : new Color(1f, 0.9f, 0.4f);
                Gfx.MakeSprite("eyeL", vis, Gfx.Circle, eye, 12, 0.13f).transform.localPosition = new Vector3(0.14f, 0.12f);
                Gfx.MakeSprite("eyeR", vis, Gfx.Circle, eye, 12, 0.13f).transform.localPosition = new Vector3(-0.02f, 0.12f);
            }

            var bar = new GameObject("hp").transform;
            bar.SetParent(transform, false);
            bar.localPosition = new Vector3(0, 0.42f * size + 0.18f, 0);
            var bg = Gfx.MakeSprite("bg", bar, Gfx.Square, new Color(0, 0, 0, 0.8f), 20, 1f);
            bg.transform.localScale = new Vector3(0.7f * Mathf.Max(1, size), 0.09f, 1);
            hpFill = Gfx.MakeSprite("fill", bar, Gfx.Square, team == Team.Legion ? new Color(0.5f, 0.9f, 0.4f) : new Color(0.9f, 0.2f, 0.15f), 21, 1f);
            hpFill.transform.localScale = bg.transform.localScale;
        }

        // ---------------- update ----------------
        void Update()
        {
            if (!Alive || bm == null || bm.over) return;
            float dt = Time.deltaTime;
            if (dt <= 0) return;

            TickStatuses(dt);
            if (!Alive) return;

            if (regen != 0) hp = Math.Min(maxHp, hp + maxHp * regen / 100.0 * dt);
            if (hp <= 0) { bm.Kill(this, lastAttacker); return; }
            berserkT -= dt;
            thinkT -= dt;
            atkCd -= dt;
            backT -= dt;
            holdT -= dt;
            if (HasPerk(Perk.FrostHide))
            {
                auraT -= dt;
                if (auraT <= 0)
                {
                    auraT = 1f;
                    foreach (var o in bm.NearbyOpponents(this, Pos, 1.4f + size * 0.4f, null)) o.ApplyChill(1.2f);
                }
            }

            if (thinkT <= 0 || target == null || !target.Alive)
            {
                Think();
                thinkT = team == Team.Legion ? Random.Range(0.35f, 0.7f) : Random.Range(1.0f, 2.4f);
            }

            Act(dt);
            UpdateVisual(dt);
        }

        void Think()
        {
            retreating = false;
            Unit t = null;
            if (isNecro)
            {
                t = bm.Nearest(this, bm.Opponents(team), (float)range + 1f);
                target = t;
                return;
            }
            if (berserkT > 0)
            {
                target = bm.NearestAny(this);
                return;
            }
            if (team == Team.Legion)
            {
                var rules = recipe.doctrine;
                int slots = Math.Min(rules.Count, recipe.TotalRuleSlots());
                for (int i = 0; i < slots; i++)
                {
                    if (bm.RuleFails(this)) continue;
                    t = EvalRule(rules[i]);
                    if (t != null || retreating) break;
                }
                if (t == null && !retreating) t = ArchetypePick() ?? bm.WeightedPick(this);
            }
            else
            {
                // enemies keep a target for a while, then reroll: luck lives in the roll
                if (target != null && target.Alive && Random.value < 0.55f) return;
                t = (Random.value < 0.7f ? ArchetypePick() : null) ?? bm.WeightedPick(this);
            }
            target = t;
        }

        /// <summary>The archetype's own target preference, used when doctrine has nothing to say. Never picks the necromancer.</summary>
        Unit ArchetypePick()
        {
            var foes = bm.Opponents(team);
            Unit best = null;
            double bs = double.MinValue;
            double maxThreat = 0.0001;
            foreach (var f in foes) if (f.Alive) maxThreat = Math.Max(maxThreat, f.Threat);
            supportAlly = null;
            if (arch == Archetype.Support)
            {
                foreach (var a in bm.Allies(team))
                    if (a.Alive && a != this && a.HpFrac < 0.95 && (supportAlly == null || a.HpFrac < supportAlly.HpFrac)) supportAlly = a;
                if (supportAlly == null) return null;
            }
            foreach (var f in foes)
            {
                if (f == null || !f.Alive || f.isNecro) continue;
                float d = (f.Pos - Pos).magnitude;
                double sc;
                switch (arch)
                {
                    case Archetype.Assassin: sc = (1 - f.HpFrac) * 2 + (f.ranged ? 1.5 : 0) - d * 0.12; break;
                    case Archetype.Berserker: sc = f.Threat / maxThreat * 2.5 + (f.isBoss || f.isElite ? 0.5 : 0) - d * 0.1; break;
                    case Archetype.Flyer: sc = (f.ranged ? 1.5 : 0) + (team == Team.Legion ? f.Pos.x : -f.Pos.x) * 0.15 - d * 0.03; break;
                    case Archetype.Support: sc = -(f.Pos - supportAlly.Pos).magnitude; break;
                    default: return null;
                }
                sc += Random.value * 0.5;
                if (sc > bs) { bs = sc; best = f; }
            }
            return best;
        }

        /// <summary>Shriek: drop the current target and turn on someone other than the shrieker.</summary>
        public void ForceRetarget(Unit not)
        {
            Unit best = null;
            float bd = float.MaxValue;
            foreach (var f in bm.Opponents(team))
            {
                if (f == null || !f.Alive || f == not || (f.isNecro && team == Team.Enemy && !isHunter)) continue;
                float d = (f.Pos - Pos).sqrMagnitude;
                if (d < bd) { bd = d; best = f; }
            }
            if (best == null) return;
            target = best;
            thinkT = 2f;
        }

        Unit EvalRule(Rule rule)
        {
            var foes = bm.Opponents(team);
            switch (rule)
            {
                case Rule.AttackNearest: return bm.Nearest(this, foes, 999);
                case Rule.AttackWeakest:
                {
                    Unit best = null;
                    foreach (var f in foes) if (f.Alive && (best == null || f.hp < best.hp)) best = f;
                    return best;
                }
                case Rule.AttackStrongest:
                {
                    Unit best = null;
                    foreach (var f in foes) if (f.Alive && (best == null || f.Threat > best.Threat)) best = f;
                    return best;
                }
                case Rule.AttackCasters:
                {
                    Unit best = null; float bd = float.MaxValue;
                    foreach (var f in foes)
                    {
                        if (!f.Alive || !f.ranged) continue;
                        float d = (f.Pos - Pos).sqrMagnitude;
                        if (d < bd) { bd = d; best = f; }
                    }
                    return best;
                }
                case Rule.ProtectNecromancer:
                {
                    if (bm.necro == null || !bm.necro.Alive) return null;
                    return bm.Nearest(bm.necro, foes, 4.5f);
                }
                case Rule.GuardWeakAlly:
                {
                    foreach (var f in foes)
                    {
                        if (!f.Alive || f.target == null || f.target == this) continue;
                        if (f.target.team == team && f.target.HpFrac < 0.4) return f;
                    }
                    return null;
                }
                case Rule.RetreatWhenLow:
                {
                    if (recipe.HasQuirk("bloodthirsty")) return null;
                    if (HpFrac < 0.3) { retreating = true; }
                    return null;
                }
                case Rule.FocusElites:
                {
                    Unit best = null;
                    foreach (var f in foes) if (f.Alive && (f.isBoss || f.isElite || f.isHunter) && (best == null || f.isBoss)) best = f;
                    return best;
                }
            }
            return null;
        }

        void Act(float dt)
        {
            Vector2 desired = Vector2.zero;
            float speedMult = chillT > 0 ? 0.55f : 1f;

            if (retreating)
            {
                Vector2 anchor = bm.necro != null && bm.necro.Alive ? bm.necro.Pos + new Vector2(-0.8f, 0) : new Vector2(bm.arena.xMin + 1, 0);
                var d = anchor - Pos;
                if (d.magnitude > 0.8f) desired = d.normalized;
            }
            else if (target != null && target.Alive)
            {
                Vector2 d = target.Pos - Pos;
                float dist = d.magnitude;
                float reach = (float)range + (size + target.size) * 0.28f;

                if (res.Has(Ability.Dive) && !dived && dist > reach && dist < 7f)
                {
                    dived = true;
                    transform.position = target.Pos - d.normalized * reach * 0.9f;
                    bm.gore.Splash(target.Pos, d, 6, GoreFX.Blood);
                    bm.Strike(this, target, 1.5, true, false);
                    atkCd = (float)(1.0 / aspd);
                    return;
                }

                Vector2 dir = d / Mathf.Max(0.001f, dist);
                bool inReach = dist <= reach;
                switch (arch)
                {
                    case Archetype.Assassin:
                        if (backT > 0) desired = backDir * 0.6f;
                        else if (!inReach)
                        {
                            desired = dir;
                            if (dist < reach + 3f) { speedMult *= 2.5f; dashing = true; }
                        }
                        else if (atkCd <= 0)
                        {
                            if (dashing) critBonusOnce = 40;
                            dashing = false;
                            Attack(target);
                            backT = Random.Range(1f, 1.5f);
                            backDir = (-dir + Random.insideUnitCircle * 0.4f).normalized;
                        }
                        break;
                    case Archetype.Skirmisher:
                        if (backT > 0) desired = backDir * 0.7f;
                        else if (!inReach) desired = dir;
                        else if (atkCd <= 0)
                        {
                            Attack(target);
                            backT = 0.45f;
                            backDir = (-dir + Random.insideUnitCircle * 0.3f).normalized;
                        }
                        break;
                    case Archetype.Swarmer:
                        if (!inReach)
                        {
                            // close in on a slot around the target so the pack surrounds it
                            var slot = target.Pos + new Vector2(Mathf.Cos(swarmAng), Mathf.Sin(swarmAng)) * reach * 0.85f;
                            var to = slot - Pos;
                            desired = dist > reach + 2.5f || to.magnitude < 0.15f ? dir : to.normalized;
                        }
                        else if (atkCd <= 0) Attack(target);
                        break;
                    case Archetype.Artillery:
                    {
                        var close = bm.Nearest(this, bm.Opponents(team), 2f);
                        if (close != null) desired = (Pos - close.Pos).normalized;
                        else if (!inReach) desired = dir;
                        else if (dist < reach * 0.7f) desired = -dir * 0.5f;
                        if (inReach && atkCd <= 0) Attack(target);
                        break;
                    }
                    case Archetype.Flyer:
                        if (!inReach)
                        {
                            desired = dir;
                            if (dist > reach + 2f) desired = (dir + new Vector2(-dir.y, dir.x) * flankSign * 0.6f).normalized;
                        }
                        else if (atkCd <= 0) Attack(target);
                        break;
                    case Archetype.Tank:
                        if (holdT > 0 && !inReach && bm.necro != null && bm.necro.Alive)
                        {
                            // hold the line in front of the necromancer until something comes close
                            var hold = bm.necro.Pos + (target.Pos - bm.necro.Pos).normalized * 3.5f;
                            if ((target.Pos - hold).magnitude > 4f)
                            {
                                var to = hold - Pos;
                                if (to.magnitude > 0.4f) desired = to.normalized;
                                break;
                            }
                        }
                        if (!inReach) desired = dir;
                        else if (atkCd <= 0) Attack(target);
                        break;
                    case Archetype.Support:
                        if (!inReach && supportAlly != null && supportAlly.Alive && (supportAlly.Pos - Pos).magnitude > 3f) desired = (supportAlly.Pos - Pos).normalized;
                        else if (!inReach) desired = dir;
                        else
                        {
                            if (ranged && dist < reach * 0.35f) desired = -dir * 0.6f;
                            if (atkCd <= 0) Attack(target);
                        }
                        break;
                    default:
                        if (!inReach) desired = dir;
                        else
                        {
                            if (ranged && dist < reach * 0.35f) desired = -dir * 0.6f;
                            if (atkCd <= 0) Attack(target);
                        }
                        break;
                }
            }
            else if (isNecro)
            {
                // drift back to the rear
                var home = new Vector2(bm.arena.xMin + 1.5f, 0);
                if ((home - Pos).magnitude > 0.6f) desired = (home - Pos).normalized * 0.5f;
            }

            if (isNecro)
            {
                // the necromancer backs away from anything close
                var close = bm.Nearest(this, bm.Opponents(team), 2.2f);
                if (close != null) desired = (Pos - close.Pos).normalized;
            }

            Vector2 sep = arch == Archetype.Flyer ? Vector2.zero : bm.Separation(this);
            Vector2 p = Pos + (desired * (float)move * speedMult + sep * 2.2f) * dt;
            p.x = Mathf.Clamp(p.x, bm.arena.xMin + 0.3f, bm.arena.xMax - 0.3f);
            p.y = Mathf.Clamp(p.y, bm.arena.yMin + 0.3f, bm.arena.yMax - 0.6f);
            transform.position = new Vector3(p.x, p.y, p.y * 0.01f);
        }

        double FrenzyMult => res.Has(Ability.Frenzy) ? 1.0 + (1.0 - HpFrac) * 1.2 : 1.0;

        void Attack(Unit t)
        {
            double spd = aspd * (chillT > 0 ? 0.6 : 1.0) * FrenzyMult * bm.RallyMult(team);
            if (arch == Archetype.Berserker) spd *= 1.0 + (1.0 - HpFrac) * 0.8;
            atkCd = (float)(1.0 / Math.Max(0.1, spd));
            lungeDir = (t.Pos - Pos).normalized;
            lungeT = 0.12f;

            if (ranged) bm.Shoot(this, t, 1.0);
            else bm.Strike(this, t, 1.0, true, false);

            int extra = res.Count(Ability.MultiShot);
            if (extra > 0)
            {
                var others = bm.NearbyOpponents(this, t.Pos, 3.5f, t);
                for (int i = 0; i < extra && i < others.Count; i++)
                {
                    if (ranged) bm.Shoot(this, others[i], 0.6);
                    else bm.Strike(this, others[i], 0.6, true, true);
                }
            }

            if (HasPerk(Perk.FireBreath)) bm.FireBreath(this, t);

            if (res.Has(Ability.Echo))
            {
                double pct = res.HasTag(Tag.Flying) ? 0.6 : 0.35;
                StartCoroutine(EchoHit(t, pct * res.Pot(Ability.Echo)));
            }

            if (res.Has(Ability.HealAllies))
            {
                Unit hurt = null;
                foreach (var a in bm.Allies(team))
                    if (a.Alive && a != this && (a.Pos - Pos).sqrMagnitude < 25 && (hurt == null || a.HpFrac < hurt.HpFrac)) hurt = a;
                if (hurt != null && hurt.HpFrac < 1) hurt.Heal(atk * 0.6 * res.Pot(Ability.HealAllies));
            }
        }

        IEnumerator EchoHit(Unit t, double pct)
        {
            yield return new WaitForSeconds(0.15f);
            if (t != null && t.Alive && Alive && !bm.over)
            {
                if (ranged) bm.Shoot(this, t, pct);
                else bm.Strike(this, t, pct, false, true);
            }
        }

        // ---------------- damage ----------------
        public void TakeDamage(double amt, Unit src)
        {
            if (!Alive) return;
            hp -= amt;
            if (src != null && src != this) lastAttacker = src;
            // Body blocking: ordinary enemies often turn on the minion that is hitting them.
            if (team == Team.Enemy && !isHunter && !isBoss && src != null && src.team == Team.Legion && !src.isNecro && src.Alive
                && (src.Pos - Pos).sqrMagnitude < 4f && Random.value < 0.35f)
                target = src;
            flashT = 0.08f;
            if (hp <= 0) bm.Kill(this, lastAttacker);
        }

        public void Heal(double amt)
        {
            if (!Alive || amt <= 0) return;
            hp = Math.Min(maxHp, hp + amt);
        }

        /// <summary>Undying: returns true if the unit cheated death.</summary>
        public bool TryUndying()
        {
            if (usedUndying || res == null || !res.Has(Ability.Undying)) return false;
            usedUndying = true;
            hp = maxHp * 0.4;
            return true;
        }

        // A status that newly takes hold gets a puff and a sound (refreshing one that is already running does not).
        public void ApplyPoison(double dps, float dur) { if (poisonT <= 0) bm.OnStatus(this, StatusFx.Poison); poisonDps = Math.Max(poisonDps, dps); poisonT = Mathf.Max(poisonT, dur); }
        public void ApplyBurn(double dps, float dur) { if (burnT <= 0) bm.OnStatus(this, StatusFx.Burn); burnDps = Math.Max(burnDps, dps); burnT = Mathf.Max(burnT, dur); }
        public void ApplyBleed(double dps, float dur) { bleedDps = Math.Max(bleedDps, dps); bleedT = Mathf.Max(bleedT, dur); }
        public void ApplyChill(float dur, bool quiet = false)
        {
            if (HasPerk(Perk.FrostHide)) return;
            if (chillT <= 0 && !quiet) bm.OnStatus(this, StatusFx.Frost);
            chillT = Mathf.Max(chillT, dur);
        }

        void TickStatuses(float dt)
        {
            double dot = 0;
            if (poisonT > 0) { poisonT -= dt; dot += poisonDps * dt; if (poisonT <= 0) poisonDps = 0; }
            if (burnT > 0) { burnT -= dt; dot += burnDps * dt; if (burnT <= 0) burnDps = 0; }
            if (bleedT > 0)
            {
                bleedT -= dt; dot += bleedDps * dt;
                if (Random.value < dt * 4) bm.gore.Splash(Pos, Random.insideUnitCircle, 1, GoreFX.Blood, 1f);
                if (bleedT <= 0) bleedDps = 0;
            }
            if (chillT > 0) chillT -= dt;
            if (dot > 0) TakeDamage(dot, lastAttacker);
        }

        void UpdateVisual(float dt)
        {
            if (hpFill != null)
            {
                float f = Mathf.Clamp01((float)HpFrac);
                var s = hpFill.transform.localScale;
                float full = 0.7f * Mathf.Max(1, size);
                hpFill.transform.localScale = new Vector3(full * f, s.y, 1);
                hpFill.transform.localPosition = new Vector3(-full * (1 - f) / 2f, 0, 0);
            }
            if (bodySr != null)
            {
                flashT -= dt;
                Color c = flashT > 0 ? Color.white : baseCol;
                if (poisonT > 0) c = Color.Lerp(c, new Color(0.4f, 0.9f, 0.2f), 0.35f);
                if (burnT > 0) c = Color.Lerp(c, new Color(1f, 0.5f, 0.1f), 0.35f);
                if (chillT > 0) c = Color.Lerp(c, new Color(0.6f, 0.85f, 1f), 0.4f);
                bodySr.color = c;
            }
            if (ring != null && berserkT > 0) ring.color = Color.Lerp(Color.red, Color.yellow, Mathf.PingPong(Time.time * 6, 1));
            else if (ring != null && team == Team.Legion && !isBoss && !isElite) ring.color = retreating ? new Color(0.3f, 0.5f, 0.9f, 0.9f) : new Color(0.45f, 0.2f, 0.7f, 0.9f);

            lungeT -= dt;
            if (vis != null) vis.localPosition = lungeT > 0 ? (Vector3)(lungeDir * 0.18f) : Vector3.zero;
        }
    }
}
