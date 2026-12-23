using System;
using UnityEngine;

namespace Necro
{
    /// <summary>
    /// Every imported art and audio asset the game uses, in one place. Lives at Resources/NecroAssets.asset
    /// and is filled by Dolphin Necromancer > Auto-assign Assets (also run before each build).
    /// Every field is optional: anything left empty falls back to the procedural placeholders.
    /// </summary>
    [CreateAssetMenu(menuName = "Dolphin Necromancer/Assets", fileName = "NecroAssets")]
    public class NecroAssets : ScriptableObject
    {
        /// <summary>A particle effect prefab plus how to fit it into the 2D, top-down view.</summary>
        [Serializable]
        public class Fx
        {
            public GameObject prefab;
            [Tooltip("Uniform scale applied to the instance (pack effects are built for 3D scenes in metres).")]
            public float scale = 1f;
            [Tooltip("Rotate -90 on X so effects laid flat on the ground (rings, portals) face the 2D camera.")]
            public bool faceCamera;
            [Tooltip("Multiplied into each particle system's start colour.")]
            public Color tint = Color.white;
            [Tooltip("Seconds before the effect stops emitting and is cleaned up.")]
            public float life = 1.5f;
            [Tooltip("Speed multiplier for the effect's playback.")]
            public float speed = 1f;
            [Tooltip("Extra multiplier on particle size only (blood droplets are authored for close-up 3D).")]
            public float particleSize = 1f;
            [Tooltip("Replace the effect's hue with the tint (keeping brightness) instead of multiplying, e.g. to turn orange sparks icy blue.")]
            public bool recolor;

            public bool Valid => prefab != null;
        }

        [Header("Music (looping)")]
        public AudioClip musicMenu;
        public AudioClip musicMap;
        public AudioClip[] musicBattle;
        public AudioClip musicBoss;
        public AudioClip musicGameOver;

        [Header("Combat sounds")]
        public AudioClip[] sfxMeleeHit;
        public AudioClip[] sfxRangedHit;
        public AudioClip[] sfxCrit;
        public AudioClip[] sfxDodge;
        public AudioClip[] sfxShoot;
        public AudioClip[] sfxDeath;
        public AudioClip[] sfxUndeadDeath;
        public AudioClip[] sfxBattleStart;
        public AudioClip[] sfxVictory;
        public AudioClip[] sfxDefeat;

        [Header("Spell and status sounds")]
        public AudioClip[] sfxCorpseExplosion;
        public AudioClip[] sfxRaise;
        public AudioClip[] sfxBoneShield;
        public AudioClip[] sfxRally;
        public AudioClip[] sfxPoison;
        public AudioClip[] sfxBurn;
        public AudioClip[] sfxFrost;
        public AudioClip[] sfxStorm;
        public AudioClip[] sfxHeal;

        [Header("Crafting and UI sounds")]
        public AudioClip[] sfxClick;
        public AudioClip[] sfxInfuse;
        public AudioClip[] sfxAscend;
        public AudioClip[] sfxMutation;
        public AudioClip[] sfxCraft;
        public AudioClip[] sfxRender;
        public AudioClip[] sfxDenied;

        [Header("Effects")]
        public Fx fxBloodHit = new Fx();
        public Fx fxBloodBurst = new Fx();
        public Fx fxCorpseExplosion = new Fx();
        public Fx fxRaise = new Fx();
        public Fx fxShield = new Fx();
        public Fx fxRally = new Fx();
        public Fx fxBolt = new Fx();
        public Fx fxPoison = new Fx();
        public Fx fxBurn = new Fx();
        public Fx fxFrost = new Fx();
        public Fx fxStorm = new Fx();
        public Fx fxVoid = new Fx();
        public Fx fxHeal = new Fx();

        [Header("GUI skin")]
        public Texture2D uiPanel;
        public Texture2D uiBox;
        public Texture2D uiButton;
        public Texture2D uiButtonHover;
        public Texture2D uiButtonActive;
        public Texture2D uiButtonOn;
        [Tooltip("9-slice border, in texture pixels, for the textures above.")]
        public int uiBorder = 14;
        public Font uiFont;
        public Font uiTitleFont;

        [Header("Battle ground, one per biome (Catacombs, Warrens, Frozen, Drake, Abyssal, Heavenly)")]
        public Texture2D[] groundTextures;
        [Tooltip("World units covered by one repeat of a ground texture.")]
        public float groundTileSize = 6f;

        static NecroAssets instance;
        static bool loaded;

        /// <summary>The project's asset set, or null when none was created (the game then uses placeholders).</summary>
        public static NecroAssets I
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    instance = Resources.Load<NecroAssets>("NecroAssets");
                }
                return instance;
            }
        }

        public Texture2D GroundFor(int biomeIndex)
        {
            if (groundTextures == null || groundTextures.Length == 0) return null;
            return groundTextures[biomeIndex % groundTextures.Length];
        }
    }
}
