using System.Collections.Generic;
using UnityEngine;

namespace Necro
{
    /// <summary>Procedural placeholder art so the game runs without any imported sprites.</summary>
    public static class Gfx
    {
        static Sprite circle, square, soft, shard;
        static Material spriteMat;

        public static Sprite Circle => circle ? circle : circle = MakeCircle(64, false);
        public static Sprite Soft => soft ? soft : soft = MakeCircle(32, true);
        public static Sprite Square => square ? square : square = MakeSquare();
        public static Sprite Shard => shard ? shard : shard = MakeShard();

        public static Material SpriteMaterial
        {
            get
            {
                if (spriteMat) return spriteMat;
                // Only use the URP sprite shader when URP is the active pipeline: the package can be installed
                // (some Asset Store packs pull it in) while the project still renders with the built-in pipeline.
                Shader sh = null;
                if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null)
                    sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                spriteMat = new Material(sh);
                return spriteMat;
            }
        }

        static Sprite MakeCircle(int n, bool softEdge)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            float r = n / 2f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = softEdge ? Mathf.Clamp01(1 - d) : Mathf.Clamp01((1 - d) * r * 0.7f);
                px[y * n + x] = new Color(1, 1, 1, a);
            }
            t.SetPixels(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }

        static Sprite MakeSquare()
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            t.SetPixels(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        }

        static Sprite MakeShard()
        {
            int w = 16, h = 6;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float taper = 1f - Mathf.Abs(x - w / 2f) / (w / 2f);
                bool on = Mathf.Abs(y - h / 2f) < taper * h / 2f + 0.5f;
                px[y * w + x] = on ? Color.white : Color.clear;
            }
            t.SetPixels(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16);
        }

        public static SpriteRenderer MakeSprite(string name, Transform parent, Sprite s, Color c, int order, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.color = c;
            sr.sortingOrder = order;
            sr.sharedMaterial = SpriteMaterial;
            return sr;
        }

        /// <summary>
        /// The battle floor: a tiled terrain texture tinted to the biome when one is assigned in NecroAssets,
        /// otherwise a flat colour. Dirt patches (and stones on the flat floor) are scattered on top.
        /// </summary>
        public static void BuildGround(Transform parent, Rect arena, int biomeIndex, int floor, int nodeSeed)
        {
            ContentLibrary.Init();
            var biome = ContentLibrary.Biomes[biomeIndex % ContentLibrary.Biomes.Count];
            var tex = NecroAssets.I != null ? NecroAssets.I.GroundFor(biomeIndex) : null;
            var size = new Vector2(arena.width + 1, arena.height + 1);
            if (tex != null)
            {
                float tile = Mathf.Max(1f, NecroAssets.I.groundTileSize);
                var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / tile, 0, SpriteMeshType.FullRect);
                var g = MakeSprite("ground", parent, sprite, GroundTint(biome), -10, 1);
                g.drawMode = SpriteDrawMode.Tiled;
                g.tileMode = SpriteTileMode.Continuous;
                g.size = size;
                g.transform.position = arena.center;
            }
            else
            {
                var g = MakeSprite("ground", parent, Square, biome.ground, -10, 1);
                g.transform.localScale = new Vector3(size.x, size.y, 1);
                g.transform.position = arena.center;
            }

            var rng = new System.Random(floor * 977 + nodeSeed);
            for (int k = 0; k < 40; k++)
            {
                var p = new Vector2((float)(arena.xMin + rng.NextDouble() * arena.width), (float)(arena.yMin + rng.NextDouble() * arena.height));
                var c = Color.Lerp(biome.ground, biome.tint, (float)rng.NextDouble());
                if (tex != null) c.a = 0.45f;
                var d = MakeSprite("dirt", parent, Soft, c, -9, (float)(0.8 + rng.NextDouble() * 2.5));
                d.transform.position = p;
            }
            if (tex != null) return;
            for (int k = 0; k < 10; k++)
            {
                var p = new Vector2((float)(arena.xMin + rng.NextDouble() * arena.width), (float)(arena.yMin + rng.NextDouble() * arena.height));
                var stone = MakeSprite("stone", parent, Square, biome.tint * 1.3f, -8, 1);
                stone.transform.position = p;
                stone.transform.localScale = new Vector3(0.35f, 0.5f, 1);
            }
        }

        /// <summary>Darkens and tints a terrain photo so it sits behind the units like the old flat floor did.</summary>
        static Color GroundTint(BiomeInfo b)
        {
            var c = Color.Lerp(b.tint, Color.white, 0.12f) * 0.85f;
            c.a = 1f;
            return c;
        }

        public static Vector2 SocketOffset(Socket s, int index)
        {
            switch (s)
            {
                case Socket.Head: return new Vector2(0.12f * index, 0.42f);
                case Socket.Arm: return new Vector2(index % 2 == 0 ? 0.45f : -0.45f, 0.05f - 0.12f * (index / 2));
                case Socket.Legs: return new Vector2(index % 2 == 0 ? 0.2f : -0.2f, -0.45f);
                case Socket.Back: return new Vector2(-0.3f - 0.1f * index, 0.3f);
                case Socket.Core: return new Vector2(0, 0.02f - 0.1f * index);
                case Socket.Tail: return new Vector2(-0.48f, -0.3f);
                default: return new Vector2(0.3f, -0.3f);
            }
        }
    }
}
