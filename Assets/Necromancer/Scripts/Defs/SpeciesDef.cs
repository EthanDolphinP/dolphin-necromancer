using System.Collections.Generic;
using UnityEngine;

namespace Necro
{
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

        public int CartWeight => size < 0.8f ? 1 : size > 1.3f ? 3 : 2;
    }
}
