using System;
using System.Collections.Generic;
using UnityEngine;

namespace Necro
{
    /// <summary>A tag that takes better (or worse) on this species: every graft, rune or enchant carrying it is scaled.</summary>
    [Serializable]
    public struct TagAffinity
    {
        public Tag tag;
        public float mult;
        public TagAffinity(Tag tag, float mult) { this.tag = tag; this.mult = mult; }
    }

    /// <summary>How well a species suits an undead type: about 0.6 (poor) to 1.4 (great).</summary>
    [Serializable]
    public struct TypeFit
    {
        public string typeId;
        public float fit;
        public TypeFit(string typeId, float fit) { this.typeId = typeId; this.fit = fit; }
    }

    [CreateAssetMenu(menuName = "Necro/Species")]
    public class SpeciesDef : DefBase
    {
        [Header("Base stats (floor 1, Fresh grade)")]
        public double hp = 60;
        public double attack = 8;
        public double attackSpeed = 1;
        public double moveSpeed = 2.2;
        public double range = 0.8;
        public double armor = 0;
        public bool ranged;
        [Header("Body")]
        public float size = 1f;
        public int stability = 8;
        public int headSockets = 1, armSockets = 2, legSockets = 1, backSockets = 1, coreSockets = 1, tailSockets = 0;
        public float commandLoad = 1f;
        [Header("Nature")]
        public Archetype archetype = Archetype.Brawler;
        public List<Perk> perks = new List<Perk>();
        [Tooltip("How strongly grafts in each socket take on this body (1 = normal). Scales the graft's numbers and ability potency.")]
        public float headMult = 1f, armMult = 1f, legsMult = 1f, backMult = 1f, coreMult = 1f, tailMult = 1f;
        public List<TagAffinity> tagAffinities = new List<TagAffinity>();
        [Tooltip("Fit with undead types not listed below.")]
        public float defaultFit = 1f;
        public List<TypeFit> typeFits = new List<TypeFit>();
        [Header("Scavenging")]
        [Tooltip("Biome indices this species lives in (0 Catacombs, 1 Warrens, 2 Frozen, 3 Peaks, 4 Abyss, 5 Heaven).")]
        public List<int> biomes = new List<int>();
        public List<string> harvestGrafts = new List<string>();
        public Element dropElement = Element.None;
        public double renderBone = 4, renderFlesh = 4, renderIchor = 1;

        public int SocketCount(Socket s)
        {
            switch (s)
            {
                case Socket.Head: return headSockets;
                case Socket.Arm: return armSockets;
                case Socket.Legs: return legSockets;
                case Socket.Back: return backSockets;
                case Socket.Core: return coreSockets;
                case Socket.Tail: return tailSockets;
                default: return 0;
            }
        }

        public float SocketMult(Socket s)
        {
            switch (s)
            {
                case Socket.Head: return headMult;
                case Socket.Arm: return armMult;
                case Socket.Legs: return legsMult;
                case Socket.Back: return backMult;
                case Socket.Core: return coreMult;
                case Socket.Tail: return tailMult;
                default: return 1f;
            }
        }

        /// <summary>Product of this species' affinities for every tag the part carries.</summary>
        public float TagMult(Tag tags)
        {
            float m = 1f;
            if (tagAffinities == null) return m;
            foreach (var a in tagAffinities) if (a.tag != Tag.None && (tags & a.tag) != 0) m *= a.mult;
            return m;
        }

        public float FitFor(string typeId)
        {
            if (typeFits != null)
                foreach (var f in typeFits) if (f.typeId == typeId) return f.fit;
            return defaultFit;
        }

        public bool HasPerk(Perk p) => perks != null && perks.Contains(p);

        public int CartWeight => size < 0.8f ? 1 : size > 1.3f ? 3 : 2;
    }
}
