using System.Collections.Generic;
using UnityEngine;

namespace Necro
{
    /// <summary>
    /// Music that follows the current screen (with a crossfade) and pooled sound effects.
    /// Identical sounds are rate-limited so a hundred-unit brawl stays listenable.
    /// Silent when no NecroAssets asset or clip is assigned.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I;

        const string KeyMaster = "vol_master", KeyMusic = "vol_music", KeySfx = "vol_sfx";
        const int PoolSize = 28;
        const float FadeTime = 1.4f;
        const int MaxSameClip = 3;          // simultaneous copies of one clip
        const float MinGapSameClip = 0.06f; // seconds between two starts of one clip
        public const float DefaultMaxSfx = 1.4f; // long one-shots are faded out and stopped after this
        const float SfxFadeOut = 0.3f;

        public float master = 0.8f, music = 0.6f, sfx = 0.8f;

        AudioSource musicA, musicB;
        float fade = 1f;          // 0..1 progress of the crossfade from B (old) to A (new)
        AudioClip currentMusic;
        GameScreen lastScreen = (GameScreen)(-1);
        BattleManager lastBattle;

        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly Dictionary<AudioClip, float> lastStart = new Dictionary<AudioClip, float>();
        readonly Dictionary<AudioSource, (float end, float vol)> capped = new Dictionary<AudioSource, (float, float)>();
        readonly List<AudioSource> cappedDone = new List<AudioSource>();

        NecroAssets A => NecroAssets.I;

        public static void Ensure(GameObject host)
        {
            if (I == null) I = host.AddComponent<AudioManager>();
        }

        void Awake()
        {
            I = this;
            master = PlayerPrefs.GetFloat(KeyMaster, master);
            music = PlayerPrefs.GetFloat(KeyMusic, music);
            sfx = PlayerPrefs.GetFloat(KeySfx, sfx);
            musicA = NewSource("MusicA", true);
            musicB = NewSource("MusicB", true);
            for (int i = 0; i < PoolSize; i++) pool.Add(NewSource("Sfx" + i, false));
            if (FindObjectOfType<AudioListener>() == null)
            {
                var cam = Camera.main;
                (cam != null ? cam.gameObject : gameObject).AddComponent<AudioListener>();
            }
            ApplyMaster();
        }

        AudioSource NewSource(string n, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.ignoreListenerPause = true;
            return s;
        }

        // ---------------- volume ----------------
        public void SetVolumes(float m, float mu, float s)
        {
            if (Mathf.Approximately(m, master) && Mathf.Approximately(mu, music) && Mathf.Approximately(s, sfx)) return;
            master = m; music = mu; sfx = s;
            PlayerPrefs.SetFloat(KeyMaster, master);
            PlayerPrefs.SetFloat(KeyMusic, music);
            PlayerPrefs.SetFloat(KeySfx, sfx);
            ApplyMaster();
        }

        public void SaveVolumes() => PlayerPrefs.Save();

        public string DebugState()
        {
            int busy = 0;
            foreach (var s in pool) if (s.isPlaying) busy++;
            return "music " + (currentMusic != null ? currentMusic.name + " " + musicA.time.ToString("0.0") + "s" : "none") + ", sfx playing " + busy;
        }

        void OnApplicationQuit() => PlayerPrefs.Save();

        void ApplyMaster() => AudioListener.volume = master;

        // ---------------- music ----------------
        void Update()
        {
            var gm = GameManager.I;
            if (gm != null && A != null)
            {
                bool battleChanged = gm.screen == GameScreen.Battle && gm.battle != lastBattle;
                if (gm.screen != lastScreen || battleChanged)
                {
                    lastScreen = gm.screen;
                    lastBattle = gm.battle;
                    var next = MusicFor(gm);
                    if (next != null) PlayMusic(next);
                }
            }

            if (fade < 1f)
            {
                fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeTime);
                if (fade >= 1f) musicB.Stop();
            }
            musicA.volume = music * fade;
            musicB.volume = music * (1f - fade);

            UpdateCappedSfx();
        }

        /// <summary>Fades out and stops one-shots that run past their length cap.</summary>
        void UpdateCappedSfx()
        {
            if (capped.Count == 0) return;
            float now = Time.unscaledTime;
            cappedDone.Clear();
            foreach (var kv in capped)
            {
                var s = kv.Key;
                float left = kv.Value.end - now;
                if (!s.isPlaying || left <= 0f) { s.Stop(); cappedDone.Add(s); continue; }
                if (left < SfxFadeOut) s.volume = kv.Value.vol * (left / SfxFadeOut);
            }
            foreach (var s in cappedDone) capped.Remove(s);
        }

        AudioClip MusicFor(GameManager gm)
        {
            switch (gm.screen)
            {
                case GameScreen.Menu: return A.musicMenu;
                case GameScreen.GameOver: return A.musicGameOver != null ? A.musicGameOver : A.musicMenu;
                case GameScreen.Battle:
                    if (gm.battle != null && gm.battle.node == NodeType.Boss && A.musicBoss != null) return A.musicBoss;
                    if (A.musicBattle != null && A.musicBattle.Length > 0)
                    {
                        // keep the current battle track if it is already one of the battle tracks
                        foreach (var c in A.musicBattle) if (c == currentMusic) return c;
                        return A.musicBattle[Random.Range(0, A.musicBattle.Length)];
                    }
                    return A.musicMap;
                default: return A.musicMap != null ? A.musicMap : A.musicMenu;
            }
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null || clip == currentMusic) return;
            currentMusic = clip;
            // swap so A is always the incoming track; B fades out from where it was
            var old = musicA;
            musicA = musicB;
            musicB = old;
            musicA.clip = clip;
            musicA.time = 0f;
            musicA.Play();
            fade = musicB.isPlaying ? 0f : 0.999f;
        }

        // ---------------- sound effects ----------------
        /// <summary>Plays one random clip from the list, with slight pitch variation. Quietly skips when busy or rate-limited.</summary>
        /// <param name="maxDuration">Seconds before the sound is faded out; 0 uses DefaultMaxSfx.</param>
        public static void Play(AudioClip[] clips, float volume = 1f, float pitchVar = 0.08f, float maxDuration = 0f)
        {
            if (I == null || clips == null || clips.Length == 0) return;
            I.PlayOne(clips[Random.Range(0, clips.Length)], volume, pitchVar, maxDuration > 0f ? maxDuration : DefaultMaxSfx);
        }

        void PlayOne(AudioClip clip, float volume, float pitchVar, float maxDuration)
        {
            if (clip == null || sfx <= 0f) return;
            float now = Time.unscaledTime;
            if (lastStart.TryGetValue(clip, out var t) && now - t < MinGapSameClip) return;

            int same = 0;
            AudioSource free = null;
            foreach (var s in pool)
            {
                if (s.isPlaying) { if (s.clip == clip) same++; }
                else if (free == null) free = s;
            }
            if (same >= MaxSameClip || free == null) return;

            lastStart[clip] = now;
            free.clip = clip;
            free.volume = Mathf.Clamp01(volume * sfx);
            free.pitch = 1f + Random.Range(-pitchVar, pitchVar);
            free.Play();
            if (clip.length / Mathf.Max(0.1f, free.pitch) > maxDuration) capped[free] = (now + maxDuration, free.volume);
            else capped.Remove(free);
        }
    }
}
