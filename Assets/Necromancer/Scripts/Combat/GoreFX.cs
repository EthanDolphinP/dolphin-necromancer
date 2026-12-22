using System.Collections.Generic;
using UnityEngine;

namespace Necro
{
    /// <summary>Blood, bone splinters and severed bits. Particles settle into stains that stay for the fight.</summary>
    public class GoreFX : MonoBehaviour
    {
        class Bit
        {
            public SpriteRenderer sr;
            public Vector2 vel;
            public float spin;
            public float life;
        }

        readonly List<Bit> bits = new List<Bit>();
        readonly Queue<SpriteRenderer> stains = new Queue<SpriteRenderer>();
        const int MaxStains = 700;
        const int MaxLive = 500;

        public static readonly Color Blood = new Color(0.55f, 0.02f, 0.02f, 1f);
        public static readonly Color DarkBlood = new Color(0.3f, 0.0f, 0.0f, 0.85f);
        public static readonly Color BoneCol = new Color(0.92f, 0.88f, 0.78f, 1f);
        public static readonly Color Ichor = new Color(0.2f, 0.6f, 0.45f, 1f);

        public void Splash(Vector2 pos, Vector2 dir, int count, Color col, float speed = 3f)
        {
            for (int i = 0; i < count && bits.Count < MaxLive; i++)
            {
                var sr = Gfx.MakeSprite("blood", transform, Random.value < 0.5f ? Gfx.Soft : Gfx.Square, col, 3, Random.Range(0.05f, 0.14f));
                sr.transform.position = pos + Random.insideUnitCircle * 0.1f;
                var v = (dir.normalized * Random.Range(0.3f, 1f) + Random.insideUnitCircle * 0.8f) * speed * Random.Range(0.4f, 1.2f);
                bits.Add(new Bit { sr = sr, vel = v, life = Random.Range(0.25f, 0.6f) });
            }
        }

        public void Chunks(Vector2 pos, int count, Color col, float size = 0.18f)
        {
            for (int i = 0; i < count && bits.Count < MaxLive; i++)
            {
                var sr = Gfx.MakeSprite("chunk", transform, Gfx.Shard, col, 4, Random.Range(size * 0.6f, size * 1.4f) * 2f);
                sr.transform.position = pos;
                sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
                bits.Add(new Bit { sr = sr, vel = Random.insideUnitCircle.normalized * Random.Range(2f, 5f), spin = Random.Range(-720f, 720f), life = Random.Range(0.4f, 0.8f) });
            }
        }

        public void Burst(Vector2 pos, float size, bool undead, Color bodyCol)
        {
            Splash(pos, Random.insideUnitCircle, (int)(18 * size), undead ? DarkBlood : Blood, 4.5f);
            Chunks(pos, Mathf.Max(2, (int)(4 * size)), BoneCol, 0.12f * size);
            Chunks(pos, Mathf.Max(1, (int)(2 * size)), bodyCol * 0.8f, 0.2f * size);
            Stain(pos, size * 0.9f);
        }

        public void Stain(Vector2 pos, float size)
        {
            var sr = Gfx.MakeSprite("pool", transform, Gfx.Soft, DarkBlood, 1, size * Random.Range(0.8f, 1.3f));
            sr.transform.position = pos;
            sr.transform.localScale = new Vector3(sr.transform.localScale.x * 1.4f, sr.transform.localScale.y, 1);
            AddStain(sr);
        }

        void AddStain(SpriteRenderer sr)
        {
            stains.Enqueue(sr);
            while (stains.Count > MaxStains)
            {
                var old = stains.Dequeue();
                if (old) Destroy(old.gameObject);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                if (!b.sr) { bits.RemoveAt(i); continue; }
                b.life -= dt;
                b.sr.transform.position += (Vector3)(b.vel * dt);
                b.sr.transform.Rotate(0, 0, b.spin * dt);
                b.vel *= Mathf.Exp(-5f * dt);
                if (b.life <= 0)
                {
                    b.sr.sortingOrder = 2;
                    var c = b.sr.color;
                    b.sr.color = new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f, c.a * 0.9f);
                    AddStain(b.sr);
                    bits.RemoveAt(i);
                }
            }
        }
    }
}
