using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Necro.EditorTools
{
    /// <summary>
    /// Fills Resources/NecroAssets.asset from the Asset Store packs in this project and sets their import
    /// settings (streamed music, repeating ground textures, crisp UI). Run from Dolphin Necromancer > Auto-assign Assets;
    /// the Windows build runs it too. Missing packs simply leave fields empty, and the game falls back to placeholders.
    /// </summary>
    public static class NecroAssetsSetup
    {
        public const string AssetPath = "Assets/Necromancer/Resources/NecroAssets.asset";

        const string Music = "Assets/Dreamcore Music/";
        const string Sfx = "Assets/Leohpaz/RPG_Essentials_Free/";
        const string Fx = "Assets/GabrielAguiarProductions/FreeQuickEffectsVol1/Prefabs/";
        const string Blood = "Assets/BloodDecalsAndEffects/BloodGushFX/";
        const string Ui = "Assets/Alebardium/Bloodlines UI/";
        const string Ground = "Assets/MicroVerse-Extras/Terrain Textures/Textures/";

        [MenuItem("Dolphin Necromancer/Auto-assign Assets (fill empty slots)")]
        public static void FillMissing() => Run(false);

        [MenuItem("Dolphin Necromancer/Auto-assign Assets (reset everything)")]
        public static void ResetAll() => Run(true);

        /// <summary>Creates the asset if needed and assigns pack assets. force=false only fills empty slots, keeping manual edits.</summary>
        public static NecroAssets Run(bool force)
        {
            var a = AssetDatabase.LoadAssetAtPath<NecroAssets>(AssetPath);
            bool created = false;
            if (a == null || force)
            {
                if (a == null)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                    a = ScriptableObject.CreateInstance<NecroAssets>();
                    AssetDatabase.CreateAsset(a, AssetPath);
                    created = true;
                }
                else
                {
                    var fresh = ScriptableObject.CreateInstance<NecroAssets>();
                    EditorUtility.CopySerialized(fresh, a);
                    Object.DestroyImmediate(fresh);
                }
            }

            // ---------- music ----------
            Clip(ref a.musicMenu, Music + "6 LOOP Dreamcore Purgatory (by juanjo_sound).wav", true);
            Clip(ref a.musicMap, Music + "4 LOOP Dreamcore Oddity (by juanjo_sound).wav", true);
            Clips(ref a.musicBattle, true, Music + "3 LOOP Dreamcore Lost (by juanjo_sound).wav", Music + "2 LOOP Dreamcore Ice Cream (by juanjo_sound).wav", Music + "5 LOOP Dreamcore Tone 2 (by juanjo_sound).wav");
            Clip(ref a.musicBoss, Music + "8 LOOP Dreamcore Fragments (by juanjo_sound).wav", true);
            Clip(ref a.musicGameOver, Music + "7 LOOP Dreamcore Winter (by juanjo_sound).wav", true);

            // ---------- sounds ----------
            string b = Sfx + "10_Battle_SFX/", m = Sfx + "8_Atk_Magic_SFX/", h = Sfx + "8_Buffs_Heals_SFX/", u = Sfx + "10_UI_Menu_SFX/", p = Sfx + "12_Player_Movement_SFX/";
            Clips(ref a.sfxMeleeHit, false, b + "15_Impact_flesh_02.wav", b + "22_Slash_04.wav", b + "03_Claw_03.wav", b + "08_Bite_04.wav");
            Clips(ref a.sfxRangedHit, false, p + "61_Hit_03.wav", b + "77_flesh_02.wav");
            Clips(ref a.sfxCrit, false, b + "77_flesh_02.wav", b + "15_Impact_flesh_02.wav");
            Clips(ref a.sfxDodge, false, b + "35_Miss_Evade_02.wav");
            Clips(ref a.sfxShoot, false, m + "25_Wind_01.wav");
            Clips(ref a.sfxDeath, false, b + "69_Enemy_death_01.wav");
            Clips(ref a.sfxUndeadDeath, false, m + "30_Earth_02.wav", b + "39_Block_03.wav");
            Clips(ref a.sfxBattleStart, false, b + "55_Encounter_02.wav");
            Clips(ref a.sfxVictory, false, u + "013_Confirm_03.wav");
            Clips(ref a.sfxDefeat, false, b + "51_Flee_02.wav");
            Clips(ref a.sfxCorpseExplosion, false, m + "04_Fire_explosion_04_medium.wav");
            Clips(ref a.sfxRaise, false, h + "30_Revive_03.wav");
            Clips(ref a.sfxBoneShield, false, h + "17_Def_buff_01.wav");
            Clips(ref a.sfxRally, false, h + "16_Atk_buff_04.wav");
            Clips(ref a.sfxPoison, false, m + "46_Poison_01.wav");
            Clips(ref a.sfxBurn, false, m + "04_Fire_explosion_04_medium.wav");
            Clips(ref a.sfxFrost, false, m + "13_Ice_explosion_01.wav");
            Clips(ref a.sfxStorm, false, m + "18_Thunder_02.wav");
            Clips(ref a.sfxHeal, false, h + "02_Heal_02.wav");
            Clips(ref a.sfxClick, false, Ui + "Audio/Click Button SFX.wav");
            Clips(ref a.sfxInfuse, false, h + "39_Absorb_04.wav");
            Clips(ref a.sfxAscend, false, m + "45_Charge_05.wav");
            Clips(ref a.sfxMutation, false, h + "21_Debuff_01.wav");
            Clips(ref a.sfxCraft, false, u + "070_Equip_10.wav");
            Clips(ref a.sfxRender, false, u + "079_Buy_sell_01.wav");
            Clips(ref a.sfxDenied, false, u + "033_Denied_03.wav");

            // ---------- effects (scale/facing tuned against the 2D camera with the FX preview) ----------
            FxSlot(a.fxBloodHit, Blood + "BloodSprayFX.prefab", 0.6f, true, Color.white, 0.12f, 1.3f, 4f);
            FxSlot(a.fxBloodBurst, Blood + "BloodSprayFX.prefab", 0.8f, true, Color.white, 0.25f, 1.1f, 3.5f);
            FxSlot(a.fxCorpseExplosion, Fx + "vfx_Explosion_02.prefab", 1.2f, false, new Color(1f, 0.55f, 0.5f), 0.6f, 1f);
            FxSlot(a.fxRaise, Fx + "vfx_Tornado_01.prefab", 0.5f, false, new Color(0.45f, 1f, 0.5f), 0.9f, 1.3f);
            FxSlot(a.fxShield, Fx + "vfx_Shield_01.prefab", 0.8f, false, new Color(1f, 0.95f, 0.8f), 1.2f, 0.6f);
            FxSlot(a.fxRally, Fx + "vfx_Shockwave_01.prefab", 0.6f, true, new Color(0.85f, 0.7f, 1f), 0.6f, 1f);
            // fxBolt left empty: the pack projectile only shows while moving through a scene; the procedural bolt stays.
            FxSlot(a.fxPoison, Fx + "vfx_Impact_01.prefab", 0.35f, false, new Color(0.45f, 1f, 0.25f), 0.3f, 1f, 1f, true);
            FxSlot(a.fxBurn, Fx + "vfx_Flames_01.prefab", 0.25f, false, Color.white, 0.6f, 1f);
            FxSlot(a.fxFrost, Fx + "vfx_Impact_01.prefab", 0.35f, false, new Color(0.55f, 0.85f, 1f), 0.3f, 1f, 1f, true);
            FxSlot(a.fxStorm, Fx + "vfx_Electricity_01.prefab", 0.35f, false, Color.white, 0.4f, 1f);
            FxSlot(a.fxVoid, Fx + "vfx_Implosion_01.prefab", 0.45f, false, new Color(0.75f, 0.35f, 1f), 0.8f, 1f);
            FxSlot(a.fxHeal, Fx + "vfx_Heal_01.prefab", 0.45f, false, new Color(0.6f, 1f, 0.7f), 0.8f, 1f);

            // ---------- GUI ----------
            string t = Ui + "Textures/";
            Tex(ref a.uiPanel, t + "Frame/Frame_background.png", false);
            Tex(ref a.uiBox, t + "Button/Button1/Status_Grey_Default.png", false);
            Tex(ref a.uiButton, t + "Button/Button1/Status_Grey_Default.png", false);
            Tex(ref a.uiButtonHover, t + "Button/Button1/Status_Red_Hover.png", false);
            Tex(ref a.uiButtonActive, t + "Button/Button1/Status_Pressed.png", false);
            Tex(ref a.uiButtonOn, t + "Button/Button1/Status_Red_Default.png", false);
            if (a.uiFont == null) a.uiFont = AssetDatabase.LoadAssetAtPath<Font>(Ui + "Fonts/MedievalSharp/MedievalSharp-Regular.ttf");
            if (a.uiTitleFont == null) a.uiTitleFont = AssetDatabase.LoadAssetAtPath<Font>(Ui + "Fonts/ManufacturingConsent/ManufacturingConsent-Regular.ttf");

            // ---------- ground, one per biome ----------
            if (a.groundTextures == null || a.groundTextures.Length == 0 || a.groundTextures.All(x => x == null))
            {
                string[] names = { "Gravel 04/Gravel 04", "Sand 01/Sand 01", "Snow 01/Snow 01", "Moon 02/Moon Sand 02", "Sand 02/Sand 02", "Asphalt 02/Asphalt 02" };
                var list = new List<Texture2D>();
                foreach (var n in names)
                {
                    Texture2D g = null;
                    Tex(ref g, Ground + n + "_BaseColor.png", true);
                    list.Add(g);
                }
                a.groundTextures = list.All(x => x == null) ? new Texture2D[0] : list.ToArray();
            }

            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssets();
            Debug.Log("NecroAssets " + (created ? "created" : force ? "reset" : "updated") + " at " + AssetPath + ": " + Summary(a));
            return a;
        }

        static string Summary(NecroAssets a)
        {
            int clips = 0, fx = 0;
            foreach (var f in typeof(NecroAssets).GetFields())
            {
                var v = f.GetValue(a);
                if (v is AudioClip c && c != null) clips++;
                else if (v is AudioClip[] arr && arr != null) clips += arr.Count(x => x != null);
                else if (v is NecroAssets.Fx e && e.Valid) fx++;
            }
            return clips + " audio clips, " + fx + " effects, GUI skin " + (a.uiButton != null ? "yes" : "no") +
                   ", grounds " + (a.groundTextures?.Count(x => x != null) ?? 0);
        }

        // ---------------- helpers ----------------
        static void Clip(ref AudioClip slot, string path, bool music)
        {
            if (slot != null) { ConfigureAudio(AssetDatabase.GetAssetPath(slot), music); return; }
            slot = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (slot != null) ConfigureAudio(path, music);
        }

        static void Clips(ref AudioClip[] slot, bool music, params string[] paths)
        {
            if (slot != null && slot.Any(x => x != null))
            {
                foreach (var c in slot) if (c != null) ConfigureAudio(AssetDatabase.GetAssetPath(c), music);
                return;
            }
            var list = new List<AudioClip>();
            foreach (var p in paths)
            {
                AudioClip c = null;
                Clip(ref c, p, music);
                if (c != null) list.Add(c);
            }
            slot = list.ToArray();
        }

        /// <summary>Music streams from disk (small memory, small build); effects decompress on load for instant playback.</summary>
        static void ConfigureAudio(string path, bool music)
        {
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp == null) return;
            var s = imp.defaultSampleSettings;
            var want = s;
            want.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            want.compressionFormat = AudioCompressionFormat.Vorbis;
            want.quality = music ? 0.45f : 0.7f;
            if (s.loadType == want.loadType && s.compressionFormat == want.compressionFormat && Mathf.Approximately(s.quality, want.quality) && imp.loadInBackground == music) return;
            imp.defaultSampleSettings = want;
            imp.loadInBackground = music;
            imp.SaveAndReimport();
        }

        static void Tex(ref Texture2D slot, string path, bool ground)
        {
            if (slot == null) slot = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (slot == null) return;
            var imp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(slot)) as TextureImporter;
            if (imp == null) return;
            bool dirty = false;
            if (ground)
            {
                if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; dirty = true; }
                if (imp.maxTextureSize > 1024) { imp.maxTextureSize = 1024; dirty = true; }
            }
            else
            {
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            }
            if (dirty) imp.SaveAndReimport();
        }

        static void FxSlot(NecroAssets.Fx slot, string path, float scale, bool faceCamera, Color tint, float life, float speed, float particleSize = 1f, bool recolor = false)
        {
            if (slot.prefab != null) return;
            slot.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (slot.prefab == null) return;
            slot.scale = scale;
            slot.faceCamera = faceCamera;
            slot.tint = tint;
            slot.life = life;
            slot.speed = speed;
            slot.particleSize = particleSize;
            slot.recolor = recolor;
        }

        // ---------------- previews ----------------
        /// <summary>
        /// Renders every effect slot through a camera set up like the game's (orthographic, size 7) at four
        /// moments, next to a unit-sized circle, plus the biome grounds. PNGs go to Logs/NecroPreview.
        /// Batch: -executeMethod Necro.EditorTools.NecroAssetsSetup.RenderPreviews
        /// </summary>
        [MenuItem("Dolphin Necromancer/Render FX Previews")]
        public static void RenderPreviews()
        {
            var a = Run(false);
            string outDir = Path.GetFullPath("Logs/NecroPreview");
            Directory.CreateDirectory(outDir);

            var root = new GameObject("NecroPreviewRoot");
            try
            {
                var camGo = new GameObject("PreviewCam");
                camGo.transform.SetParent(root.transform);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 3.5f;
                cam.transform.position = new Vector3(0, 0, -10);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.11f, 0.09f, 0.08f);
                var rt = new RenderTexture(1200, 420, 24);
                cam.targetTexture = rt;
                cam.aspect = 1200f / 420f;

                foreach (var f in typeof(NecroAssets).GetFields())
                {
                    if (!(f.GetValue(a) is NecroAssets.Fx fx) || !fx.Valid) continue;
                    var holder = new GameObject(f.Name);
                    holder.transform.SetParent(root.transform);
                    Vector2? dir = f.Name == "fxBloodHit" ? Vector2.right : (Vector2?)null;
                    Strip(holder.transform, fx, -1.2f, dir);
                    Save(cam, rt, Path.Combine(outDir, f.Name + ".png"));
                    Object.DestroyImmediate(holder);
                }

                // biome grounds
                cam.orthographicSize = 6f;
                for (int bi = 0; bi < ContentLibraryBiomeCount(); bi++)
                {
                    var holder = new GameObject("ground" + bi);
                    holder.transform.SetParent(root.transform);
                    Gfx.BuildGround(holder.transform, new Rect(-17f, -6f, 34f, 12f), bi, 1 + bi * 10, bi);
                    var unit = Gfx.MakeSprite("unit", holder.transform, Gfx.Circle, new Color(0.45f, 0.2f, 0.7f, 0.9f), 10, 0.7f);
                    unit.transform.position = Vector3.zero;
                    Save(cam, rt, Path.Combine(outDir, "ground" + bi + ".png"));
                    Object.DestroyImmediate(holder);
                }
                cam.targetTexture = null;
                rt.Release();
                Debug.Log("NecroPreview written to " + outDir);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static readonly float[] StripTimes = { 0.08f, 0.25f, 0.5f, 1.0f };
        static readonly float[] StripXs = { -7.5f, -2.5f, 2.5f, 7.5f };

        /// <summary>Four copies of an effect side by side, simulated to 0.08s, 0.25s, 0.5s and 1s, each beside a unit-sized circle.</summary>
        static void Strip(Transform holder, NecroAssets.Fx fx, float y, Vector2? dir)
        {
            for (int i = 0; i < 4; i++)
            {
                var marker = Gfx.MakeSprite("unit", holder, Gfx.Circle, new Color(0.45f, 0.2f, 0.7f, 0.9f), 10, 0.7f);
                marker.transform.position = new Vector3(StripXs[i], y, 0);
                var go = FxSpawner.Spawn(fx, new Vector2(StripXs[i], y), 1f, holder, null, true, dir);
                if (go == null) continue;
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                    if (ps.transform.parent == null || ps.transform.parent.GetComponentInParent<ParticleSystem>() == null)
                        ps.Simulate(StripTimes[i] * Mathf.Max(0.05f, ps.main.simulationSpeed), true, true, true);
            }
        }

        /// <summary>Every effect prefab in the packs at scale 0.5: top row as authored, bottom row turned to face the camera.</summary>
        [MenuItem("Dolphin Necromancer/Render Pack Effect Catalogue")]
        public static void RenderPackPreviews()
        {
            string outDir = Path.GetFullPath("Logs/NecroPreview/pack");
            Directory.CreateDirectory(outDir);
            var root = new GameObject("NecroPackPreviewRoot");
            try
            {
                var cam = new GameObject("PreviewCam").AddComponent<Camera>();
                cam.transform.SetParent(root.transform);
                cam.orthographic = true;
                cam.orthographicSize = 4.5f;
                cam.transform.position = new Vector3(0, 0, -10);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.11f, 0.09f, 0.08f);
                var rt = new RenderTexture(1000, 470, 24);
                cam.targetTexture = rt;
                cam.aspect = 1000f / 470f;
                var guids = AssetDatabase.FindAssets("t:Prefab", new[] { Fx.TrimEnd('/'), Blood.TrimEnd('/') });
                foreach (var g in guids)
                {
                    var path = AssetDatabase.GUIDToAssetPath(g);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null || prefab.GetComponentInChildren<ParticleSystem>() == null) continue;
                    var holder = new GameObject(prefab.name);
                    holder.transform.SetParent(root.transform);
                    Strip(holder.transform, new NecroAssets.Fx { prefab = prefab, scale = 0.5f, life = 2f }, 2.2f, null);
                    Strip(holder.transform, new NecroAssets.Fx { prefab = prefab, scale = 0.5f, life = 2f, faceCamera = true }, -2.2f, null);
                    Save(cam, rt, Path.Combine(outDir, prefab.name + ".png"));
                    Object.DestroyImmediate(holder);
                }
                cam.targetTexture = null;
                rt.Release();
                Debug.Log("Pack catalogue written to " + outDir);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Batch helper: reset the asset to the automatic choices, then render both preview sets.</summary>
        public static void ResetAndPreviewAll()
        {
            Run(true);
            RenderPreviews();
        }

        static int ContentLibraryBiomeCount()
        {
            ContentLibrary.Init();
            return ContentLibrary.Biomes.Count;
        }

        static void Save(Camera cam, RenderTexture rt, string file)
        {
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
