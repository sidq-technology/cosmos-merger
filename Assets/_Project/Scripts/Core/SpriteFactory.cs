using System.Collections.Generic;
using UnityEngine;

namespace CosmosMerge.Core
{
    /// <summary>
    /// Generates crisp anti-aliased procedural 2D sprites for planets, fruits,
    /// particles, and rounded UI panels so the game looks polished with zero external art.
    /// </summary>
    public static class SpriteFactory
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite GetTierSprite(string themeId, MergeTierData tier)
        {
            if (tier == null) return GetCircleSprite("fallback", Palette.AccentGold, Palette.UiPanel);
            if (tier.customSprite != null) return tier.customSprite;

            string key = $"tier_{themeId}_{tier.tierIndex}";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            var sprite = BuildOrbSprite(tier);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetCircleSprite(string key, Color primary, Color accent)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            const float center = 63.5f;
            const float radius = 60f;
            var pixels = new Color[128 * 128];

            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((radius - dist) * 0.8f);
                    if (alpha <= 0f)
                    {
                        pixels[y * 128 + x] = Color.clear;
                        continue;
                    }

                    float rim = Mathf.Clamp01(dist / radius);
                    Color c = Color.Lerp(primary, accent, rim * 0.35f);
                    c.a = alpha;
                    pixels[y * 128 + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 128f);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetRoundedPanelSprite(string key, int radiusPx = 28)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float innerHalf = half - radiusPx - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half) - innerHalf;
                    float py = Mathf.Abs(y + 0.5f - half) - innerHalf;
                    float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) +
                                            Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                                 + Mathf.Min(Mathf.Max(px, py), 0f) - radiusPx;

                    float alpha = Mathf.Clamp01(0.5f - dist);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            var border = new Vector4(radiusPx + 2, radiusPx + 2, radiusPx + 2, radiusPx + 2);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetSoftGlowSprite()
        {
            const string key = "soft_glow";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    float a = d * d;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            Cache[key] = sprite;
            return sprite;
        }

        private static Sprite BuildOrbSprite(MergeTierData tier)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float orbRadius = tier.decoration == DecorationType.PlanetRing || tier.decoration == DecorationType.SunRays
                ? 96f
                : 112f;

            // PixelsPerUnit maps the main orb diameter precisely to 1.0 world unit so transform scale = 2 * radius
            float ppu = orbRadius * 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color outColor = Color.clear;

                    // Optional back ring / rays outside orb
                    if (tier.decoration == DecorationType.PlanetRing)
                    {
                        float angle = -0.35f;
                        float rx = dx * Mathf.Cos(angle) - dy * Mathf.Sin(angle);
                        float ry = dx * Mathf.Sin(angle) + dy * Mathf.Cos(angle);
                        float ringNorm = Mathf.Sqrt((rx / 124f) * (rx / 124f) + (ry / 34f) * (ry / 34f));
                        if (ringNorm > 0.72f && ringNorm < 1.0f && ry > 0f)
                        {
                            float ringAlpha = Mathf.Clamp01((1f - Mathf.Abs(ringNorm - 0.86f) / 0.14f) * 2.2f);
                            outColor = new Color(tier.accentColor.r, tier.accentColor.g, tier.accentColor.b, ringAlpha * 0.85f);
                        }
                    }
                    else if (tier.decoration == DecorationType.SunRays)
                    {
                        if (dist >= orbRadius - 2f && dist <= orbRadius + 24f)
                        {
                            float ang = Mathf.Atan2(dy, dx);
                            float wave = 0.5f + 0.5f * Mathf.Sin(ang * 12f);
                            float falloff = 1f - Mathf.Clamp01((dist - orbRadius) / (12f + 12f * wave));
                            outColor = new Color(tier.accentColor.r, tier.accentColor.g, tier.accentColor.b, falloff * 0.7f);
                        }
                    }

                    // Main spherical body
                    float bodyAlpha = Mathf.Clamp01((orbRadius - dist) * 0.75f);
                    if (bodyAlpha > 0f)
                    {
                        float nx = dx / orbRadius;
                        float ny = dy / orbRadius;

                        // Subtle spherical shading + top-left glossy highlight
                        float light = Mathf.Clamp01(0.65f + (-nx * 0.35f + ny * 0.45f) * 0.45f);
                        Color baseCol = Color.Lerp(tier.primaryColor * 0.78f, tier.primaryColor, light);

                        // Gentle stripe/crater/seed texture
                        if (tier.decoration == DecorationType.Cratered)
                        {
                            float c1 = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.32f, 0.28f));
                            float c2 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.35f, -0.18f));
                            if (c1 < 0.18f || c2 < 0.14f)
                                baseCol = Color.Lerp(baseCol, tier.accentColor, 0.45f);
                        }
                        else if (tier.decoration == DecorationType.PlanetRing)
                        {
                            float band = Mathf.Sin(ny * 10f) * 0.5f + 0.5f;
                            baseCol = Color.Lerp(baseCol, tier.accentColor, band * 0.25f);
                        }
                        else if (tier.decoration == DecorationType.SeedSpecks)
                        {
                            float sx = Mathf.Sin(nx * 18f) * Mathf.Cos(ny * 18f);
                            if (sx > 0.72f)
                                baseCol = Color.Lerp(baseCol, tier.accentColor, 0.65f);
                        }

                        // Specular shine spot
                        float shineDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.36f, 0.42f));
                        float shine = Mathf.Clamp01((0.28f - shineDist) / 0.28f);
                        baseCol = Color.Lerp(baseCol, Palette.UiTextPrimary, shine * shine * 0.55f);

                        // Crisp subtle outline rim
                        if (dist > orbRadius - 5f)
                        {
                            float edgeT = Mathf.Clamp01((dist - (orbRadius - 5f)) / 5f);
                            baseCol = Color.Lerp(baseCol, tier.primaryColor * 0.55f, edgeT * 0.7f);
                        }

                        // Cute eyes & tiny smile so kids love every orb
                        float eyeLeft = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.22f, 0.06f));
                        float eyeRight = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.22f, 0.06f));
                        if (eyeLeft < 0.085f || eyeRight < 0.085f)
                        {
                            baseCol = Palette.SpaceDeep;
                            float glintL = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.24f, 0.09f));
                            float glintR = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.20f, 0.09f));
                            if (glintL < 0.028f || glintR < 0.028f)
                                baseCol = Palette.UiTextPrimary;
                        }
                        else if (ny < -0.05f && ny > -0.18f && Mathf.Abs(nx) < 0.14f)
                        {
                            float smileY = -0.07f - 0.55f * (0.0196f - nx * nx) * 2.5f;
                            if (Mathf.Abs(ny - smileY) < 0.026f)
                                baseCol = Palette.SpaceDeep;
                        }

                        baseCol.a = bodyAlpha;
                        outColor = AlphaBlend(outColor, baseCol);
                    }

                    // Front part of Saturn ring overlaps body
                    if (tier.decoration == DecorationType.PlanetRing)
                    {
                        float angle = -0.35f;
                        float rx = dx * Mathf.Cos(angle) - dy * Mathf.Sin(angle);
                        float ry = dx * Mathf.Sin(angle) + dy * Mathf.Cos(angle);
                        float ringNorm = Mathf.Sqrt((rx / 124f) * (rx / 124f) + (ry / 34f) * (ry / 34f));
                        if (ringNorm > 0.72f && ringNorm < 1.0f && ry <= 0f)
                        {
                            float ringAlpha = Mathf.Clamp01((1f - Mathf.Abs(ringNorm - 0.86f) / 0.14f) * 2.2f);
                            var fgRing = new Color(tier.accentColor.r, tier.accentColor.g, tier.accentColor.b, ringAlpha * 0.92f);
                            outColor = AlphaBlend(outColor, fgRing);
                        }
                    }

                    // Fruit leaf on top
                    if (tier.decoration == DecorationType.LeafStem)
                    {
                        float lx = (dx - 10f) / 28f;
                        float ly = (dy - (orbRadius - 6f)) / 14f;
                        if (lx * lx + ly * ly < 1f && dy > orbRadius - 10f)
                        {
                            var leaf = new Color(Palette.SuccessMint.r, Palette.SuccessMint.g, Palette.SuccessMint.b, 0.95f);
                            outColor = AlphaBlend(outColor, leaf);
                        }
                    }

                    pixels[y * size + x] = outColor;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
        }

        private static Color AlphaBlend(Color dst, Color src)
        {
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return Color.clear;
            float r = (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA;
            float g = (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA;
            float b = (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA;
            return new Color(r, g, b, outA);
        }
    }
}
