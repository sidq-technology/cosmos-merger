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

        public static Sprite GetGlowingRingSprite(Color? tint = null)
        {
            Color col = tint ?? Palette.NeonCyan;
            string key = $"glow_ring_{ColorUtility.ToHtmlStringRGBA(col)}";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float d = Mathf.Abs(r - 0.82f);
                    float glow = Mathf.Exp(-d * 18f);
                    float sharp = Mathf.Clamp01((0.055f - d) * 32f);
                    Color c = Color.Lerp(col, Color.white, sharp * 0.55f);
                    c.a = Mathf.Clamp01(Mathf.Max(glow * 0.85f, sharp)) * (1f - Mathf.SmoothStep(0.92f, 1.0f, r));
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetStarSprite()
        {
            const string key = "ui_star";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / (half * 0.88f);
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / (half * 0.88f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Atan2(ny, nx) - Mathf.PI * 0.5f;
                    float spoke = Mathf.Cos(a * 5f);
                    float starEdge = Mathf.Lerp(0.46f, 0.96f, spoke * 0.5f + 0.5f);
                    float alpha = Mathf.Clamp01((starEdge - r) * 14f);
                    if (alpha > 0f)
                    {
                        Color c = Color.Lerp(Palette.AccentGold, Palette.WarnAmber, Mathf.Clamp01(r * 0.7f));
                        c.a = alpha;
                        px[y * size + x] = c;
                    }
                    else px[y * size + x] = Color.clear;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetIceOverlaySprite()
        {
            const string key = "ice_crystal_overlay";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / (half * 0.94f);
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / (half * 0.94f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r > 1f) { px[y * size + x] = Color.clear; continue; }
                    float ang = Mathf.Atan2(ny, nx);
                    float facet = Mathf.Abs(Mathf.Sin(ang * 6f + r * 3f)) * 0.35f;
                    float rim = Mathf.Pow(r, 2.2f);
                    Color c = Color.Lerp(Palette.IceBlue, Color.white, rim * 0.5f + facet * 0.4f);
                    c.a = Mathf.Clamp01((0.28f + rim * 0.55f + facet * 0.2f) * Mathf.Clamp01((1f - r) * 18f));
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 120f);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetTwinkleStarSprite()
        {
            const string key = "twinkle_star_4pt";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = Mathf.Abs((y - half) / half);
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x - half) / half);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float cross = Mathf.Exp(-(nx * 9.5f + ny * 2.4f)) + Mathf.Exp(-(ny * 9.5f + nx * 2.4f));
                    float core = Mathf.Exp(-r * 5.2f);
                    float a = Mathf.Clamp01((cross * 0.95f + core * 0.85f) * Mathf.Clamp01((1f - r) * 4f));
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite GetGearIconSprite()
        {
            const string key = "ui_gear_icon";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / (half * 0.92f);
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / (half * 0.92f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Atan2(ny, nx);
                    float teeth = Mathf.Clamp01(Mathf.Cos(a * 8f) * 2.4f + 0.5f);
                    float outerR = Mathf.Lerp(0.68f, 0.92f, teeth);
                    float ring = Mathf.Clamp01((outerR - r) * 18f) * Mathf.Clamp01((r - 0.30f) * 18f);
                    px[y * size + x] = new Color(1f, 1f, 1f, ring);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = sp;
            return sp;
        }

        public static Sprite BuildGlossyFruitSpriteHighRes(MergeTierData tier, int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float orbR = size * 0.44f;
            float ppu = orbR * 2f;
            Vector3 lightDir = new Vector3(-0.45f, 0.52f, 0.72f).normalized;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color outCol = Color.clear;

                    float bodyAlpha = Mathf.Clamp01((orbR - dist) * 0.85f);
                    if (bodyAlpha > 0f)
                    {
                        float nx = dx / orbR;
                        float ny = dy / orbR;
                        float nz = Mathf.Sqrt(Mathf.Clamp01(1f - nx * nx - ny * ny));
                        Vector3 n = new Vector3(nx, ny, nz);

                        float diff = Mathf.Clamp01(Vector3.Dot(n, lightDir));
                        float fresnel = Mathf.Pow(1f - nz, 2.4f);
                        float texNoise = Mathf.PerlinNoise(nx * 5f + 2.5f, ny * 5f + 7.1f);

                        Color c = Color.Lerp(tier.primaryColor * 0.42f, tier.primaryColor, 0.35f + 0.65f * diff);
                        c = Color.Lerp(c, tier.accentColor, texNoise * 0.24f);

                        if (tier.decoration == DecorationType.SeedSpecks)
                        {
                            float s = Mathf.Sin(nx * 22f) * Mathf.Cos(ny * 22f);
                            if (s > 0.76f)
                                c = Color.Lerp(c, tier.accentColor, 0.78f);
                        }

                        // Soft glossy top-left specular highlight
                        float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, (lightDir + Vector3.forward).normalized)), 26f);
                        c = Color.Lerp(c, Color.white, spec * 0.85f);
                        // Rim bounce glow
                        c += new Color(tier.accentColor.r, tier.accentColor.g, tier.accentColor.b, 0f) * fresnel * 0.35f;
                        c.a = bodyAlpha;
                        outCol = c;
                    }

                    if (tier.decoration == DecorationType.LeafStem)
                    {
                        float lx = (dx - orbR * 0.14f) / (orbR * 0.28f);
                        float ly = (dy - orbR * 0.88f) / (orbR * 0.14f);
                        float ld = lx * lx + ly * ly;
                        if (ld < 1f && dy > orbR * 0.74f)
                        {
                            Color leaf = Color.Lerp(Palette.SuccessMint, Palette.Hex("#047857"), ld * 0.6f);
                            leaf.a = Mathf.Clamp01((1f - ld) * 8f);
                            outCol = AlphaBlend(outCol, leaf);
                        }
                    }

                    px[y * size + x] = outCol;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
        }

        public static Sprite BuildPbrOceanOrbSpriteHighRes(MergeTierData tier, int size = 256)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float orbR = size * 0.44f;
            float ppu = orbR * 2f;
            Vector3 lightDir = new Vector3(-0.45f, 0.55f, 0.70f).normalized;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color outCol = Color.clear;

                    float bodyAlpha = Mathf.Clamp01((orbR - dist) * 0.85f);
                    if (bodyAlpha > 0f)
                    {
                        float nx = dx / orbR;
                        float ny = dy / orbR;
                        float nz = Mathf.Sqrt(Mathf.Clamp01(1f - nx * nx - ny * ny));
                        Vector3 n = new Vector3(nx, ny, nz);

                        float diff = Mathf.Clamp01(Vector3.Dot(n, lightDir));
                        float fresnel = Mathf.Pow(1f - nz, 2.2f);
                        float caustic = Mathf.PerlinNoise(nx * 5.2f + tier.tierIndex * 1.9f, ny * 5.2f + 2.7f);
                        float ripple = Mathf.Sin((nx * 6f - ny * 4f) + caustic * 4f) * 0.5f + 0.5f;

                        // Luminous bioluminescent pearl-bubble + rich ocean creature band inside
                        Color baseCol = Color.Lerp(tier.primaryColor * 0.40f, tier.primaryColor, 0.30f + 0.72f * diff);
                        baseCol = Color.Lerp(baseCol, tier.accentColor, ripple * 0.32f + caustic * 0.16f);

                        // Inner stylized crest/fin silhouette band for marine flair
                        float band = Mathf.Exp(-Mathf.Pow((ny + Mathf.Sin(nx * 4f) * 0.12f) * 4.5f, 2f));
                        baseCol = Color.Lerp(baseCol, tier.accentColor, band * 0.25f);

                        float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, (lightDir + Vector3.forward).normalized)), 28f);
                        baseCol = Color.Lerp(baseCol, Color.white, spec * 0.88f);
                        baseCol += new Color(Palette.NeonCyan.r, Palette.NeonCyan.g, Palette.NeonCyan.b, 0f) * fresnel * 0.45f;
                        baseCol.a = bodyAlpha;
                        outCol = baseCol;
                    }

                    // Bubble sparkles outside upper-right rim
                    float bDist = Vector2.Distance(new Vector2(dx / orbR, dy / orbR), new Vector2(0.76f, 0.76f));
                    if (bDist < 0.14f)
                    {
                        Color bubble = new Color(Palette.IceBlue.r, Palette.IceBlue.g, Palette.IceBlue.b,
                            Mathf.Clamp01((0.14f - bDist) * 14f) * 0.78f);
                        outCol = AlphaBlend(outCol, bubble);
                    }

                    px[y * size + x] = outCol;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
        }

        private static Sprite BuildOrbSprite(MergeTierData tier)
        {
            if (tier.decoration == DecorationType.LeafStem || tier.decoration == DecorationType.SeedSpecks)
                return BuildGlossyFruitSpriteHighRes(tier, 256);
            if (tier.decoration == DecorationType.OceanCaustics)
                return BuildPbrOceanOrbSpriteHighRes(tier, 256);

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
            Vector3 lightDir = new Vector3(-0.46f, 0.52f, 0.72f).normalized;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color outColor = Color.clear;

                    // Back ring / rays outside orb
                    if (tier.decoration == DecorationType.PlanetRing)
                    {
                        float angle = -0.35f;
                        float rx = dx * Mathf.Cos(angle) - dy * Mathf.Sin(angle);
                        float ry = dx * Mathf.Sin(angle) + dy * Mathf.Cos(angle);
                        float ringNorm = Mathf.Sqrt((rx / 124f) * (rx / 124f) + (ry / 34f) * (ry / 34f));
                        if (ringNorm > 0.72f && ringNorm < 1.0f && ry > 0f)
                        {
                            float ringAlpha = Mathf.Clamp01((1f - Mathf.Abs(ringNorm - 0.86f) / 0.14f) * 2.2f);
                            outColor = new Color(tier.accentColor.r, tier.accentColor.g, tier.accentColor.b, ringAlpha * 0.88f);
                        }
                    }
                    else if (tier.decoration == DecorationType.SunRays)
                    {
                        if (dist >= orbRadius - 2f && dist <= orbRadius + 26f)
                        {
                            float ang = Mathf.Atan2(dy, dx);
                            float wave = 0.5f + 0.5f * Mathf.Sin(ang * 12f);
                            float falloff = 1f - Mathf.Clamp01((dist - orbRadius) / (13f + 13f * wave));
                            outColor = new Color(tier.accentColor.r, tier.accentColor.g, tier.accentColor.b, falloff * 0.78f);
                        }
                    }

                    // Main 3D shaded planetary sphere
                    float bodyAlpha = Mathf.Clamp01((orbRadius - dist) * 0.8f);
                    if (bodyAlpha > 0f)
                    {
                        float nx = dx / orbRadius;
                        float ny = dy / orbRadius;
                        float nz = Mathf.Sqrt(Mathf.Clamp01(1f - nx * nx - ny * ny));
                        Vector3 n = new Vector3(nx, ny, nz);

                        float diff = Mathf.Clamp01(Vector3.Dot(n, lightDir));
                        float fresnel = Mathf.Pow(1f - nz, 2.3f);
                        float swirl = Mathf.PerlinNoise(nx * 4.5f + tier.tierIndex * 1.7f, ny * 6.5f + 3.2f);

                        Color baseCol = Color.Lerp(tier.primaryColor * 0.35f, tier.primaryColor, 0.25f + 0.78f * diff);
                        baseCol = Color.Lerp(baseCol, tier.accentColor, swirl * 0.35f);

                        if (tier.decoration == DecorationType.Cratered)
                        {
                            float crater = Mathf.PerlinNoise(nx * 7.2f + 11f, ny * 7.2f + 4f);
                            if (crater < 0.36f)
                                baseCol = Color.Lerp(baseCol, tier.accentColor * 0.65f, 0.55f);
                        }

                        baseCol += new Color(tier.accentColor.r, tier.accentColor.g, tier.accentColor.b, 0f) * fresnel * 0.42f;
                        baseCol.a = bodyAlpha;
                        outColor = AlphaBlend(outColor, baseCol);
                    }

                    // Front part of ring overlaps body
                    if (tier.decoration == DecorationType.PlanetRing)
                    {
                        float angle = -0.35f;
                        float rx = dx * Mathf.Cos(angle) - dy * Mathf.Sin(angle);
                        float ry = dx * Mathf.Sin(angle) + dy * Mathf.Cos(angle);
                        float ringNorm = Mathf.Sqrt((rx / 124f) * (rx / 124f) + (ry / 34f) * (ry / 34f));
                        if (ringNorm > 0.72f && ringNorm < 1.0f && ry <= 0f)
                        {
                            float ringAlpha = Mathf.Clamp01((1f - Mathf.Abs(ringNorm - 0.86f) / 0.14f) * 2.2f);
                            var fgRing = new Color(tier.accentColor.r, tier.accentColor.g, tier.accentColor.b, ringAlpha * 0.94f);
                            outColor = AlphaBlend(outColor, fgRing);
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
