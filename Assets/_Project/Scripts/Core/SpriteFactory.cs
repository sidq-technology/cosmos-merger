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

        /// <summary>Loads or synthesizes the orb sprite by tier index and themeId.</summary>
        public static Sprite GetTierSprite(int tierIndex, string themeId)
        {
            string normTheme = string.IsNullOrEmpty(themeId) ? "planets" : themeId;
            int idx = Mathf.Clamp(tierIndex, 0, 10);
            string cacheKey = $"tier_res_{normTheme}_{idx}";
            if (Cache.TryGetValue(cacheKey, out var cached) && cached != null)
                return cached;

            string resPath = normTheme == "fruits"
                ? $"Cosmic/Fruits/fruit_{idx}"
                : (normTheme == "ocean" ? $"Cosmic/Ocean/ocean_{idx}" : $"Cosmic/planet_{idx}");
            var sp = Resources.Load<Sprite>(resPath);
            if (sp != null)
            {
                Cache[cacheKey] = sp;
                return sp;
            }

            var theme = normTheme == "fruits"
                ? GameManager.CreateFruitsThemeRuntime()
                : (normTheme == "ocean" ? GameManager.CreateOceanThemeRuntime() : GameManager.CreatePlanetsThemeRuntime());
            sp = GetTierSprite(normTheme, theme.GetTier(idx));
            UnityEngine.Object.DestroyImmediate(theme);
            Cache[cacheKey] = sp;
            return sp;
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
            int rClamp = Mathf.Clamp(radiusPx, 4, 58);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float innerHalf = half - rClamp - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half) - innerHalf;
                    float py = Mathf.Abs(y + 0.5f - half) - innerHalf;
                    float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) +
                                            Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                                 + Mathf.Min(Mathf.Max(px, py), 0f) - rClamp;

                    float alpha = Mathf.Clamp01(0.75f - dist * 0.80f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            var border = new Vector4(rClamp + 3, rClamp + 3, rClamp + 3, rClamp + 3);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>Feathered 9-sliced drop-shadow sprite for floating CSS-style box-shadow depth.</summary>
        public static Sprite GetSoftShadowSprite(int radiusPx = 32)
        {
            string key = $"ui_soft_shadow_{radiusPx}";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int size = 128;
            const int spread = 16;
            int rClamp = Mathf.Clamp(radiusPx, 8, 44);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float innerHalf = half - rClamp - spread;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half) - innerHalf;
                    float py = Mathf.Abs(y + 0.5f - half) - innerHalf;
                    float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) +
                                            Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                                 + Mathf.Min(Mathf.Max(px, py), 0f) - rClamp;

                    float t = Mathf.Clamp01(1f - Mathf.Max(0f, dist) / spread);
                    float alpha = t * t * t;
                    pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            int b = rClamp + spread;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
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
                    float facet = Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 6f + r * 2.2f)), 1.6f) * 0.48f;
                    float spoke = Mathf.Exp(-Mathf.Abs(Mathf.Sin(ang * 3f)) * 9f) * Mathf.Clamp01(1f - r * 0.65f);
                    float rim = Mathf.Pow(r, 2.0f);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.90f) * 14f, 2f)) * 0.75f;
                    Color c = Color.Lerp(Palette.IceBlue, Color.white, Mathf.Clamp01(rim * 0.45f + facet * 0.55f + spoke * 0.55f + ring * 0.5f));
                    c.a = Mathf.Clamp01((0.30f + rim * 0.52f + facet * 0.24f + spoke * 0.34f + ring * 0.42f) * Mathf.Clamp01((1f - r) * 18f));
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
            float orbR = size * 0.43f;
            float ppu = orbR * 2f;
            Vector3 lightDir = new Vector3(-0.46f, 0.54f, 0.70f).normalized;
            int idx = tier != null ? tier.tierIndex : 0;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color outCol = Color.clear;

                    float nx = dx / orbR;
                    float ny = dy / orbR;
                    // Taper slightly for strawberry / lemon / pear-like organic silhouette
                    float rEval = dist;
                    if (idx == 2) // Strawberry tapered bottom
                    {
                        float rxScale = Mathf.Lerp(0.76f, 1.04f, Mathf.Clamp01((ny + 1f) * 0.55f));
                        rEval = Mathf.Sqrt((dx / rxScale) * (dx / rxScale) + dy * dy);
                    }
                    else if (idx == 1) // Cherry heart dimple at top
                    {
                        float notch = Mathf.Exp(-nx * nx * 16f) * Mathf.Max(0f, ny) * 0.14f;
                        rEval = dist + notch * orbR;
                    }

                    float bodyAlpha = Mathf.Clamp01((orbR - rEval) * 0.85f);
                    if (bodyAlpha > 0f)
                    {
                        float sx = Mathf.Clamp(nx, -0.99f, 0.99f);
                        float sy = Mathf.Clamp(ny, -0.99f, 0.99f);
                        float nz = Mathf.Sqrt(Mathf.Clamp01(1f - sx * sx - sy * sy));
                        Vector3 n = new Vector3(sx, sy, nz);

                        // Spherical UV coords so textures wrap in 3D
                        float lon = Mathf.Atan2(sx, nz);
                        float lat = Mathf.Asin(sy);

                        float diff = Mathf.Clamp01(Vector3.Dot(n, lightDir));
                        float fresnel = Mathf.Pow(1f - nz, 2.3f);
                        float fbm = Mathf.PerlinNoise(lon * 2.2f + idx * 3.1f + 5f, lat * 2.4f + 4.3f);

                        Color baseDark = tier.primaryColor * 0.36f;
                        Color c = Color.Lerp(baseDark, tier.primaryColor, 0.28f + 0.72f * diff);
                        c = Color.Lerp(c, tier.accentColor, fbm * 0.16f);

                        switch (idx)
                        {
                            case 0: // Blueberry: dusty bloom + dark calyx crown
                            {
                                float bloom = Mathf.SmoothStep(-0.2f, 0.8f, ny) * 0.28f;
                                c = Color.Lerp(c, Palette.Hex("#93C5FD"), bloom);
                                float rimCircle = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, 0.62f));
                                if (rimCircle < 0.24f)
                                {
                                    float spoke = Mathf.Cos(Mathf.Atan2(ny - 0.62f, nx) * 5f);
                                    float crown = Mathf.Clamp01((0.20f + spoke * 0.05f - rimCircle) * 14f);
                                    c = Color.Lerp(c, Palette.Hex("#1E1B4B"), crown * 0.78f);
                                }
                                break;
                            }
                            case 1: // Cherry: juicy specular twin gloss
                            {
                                float crease = Mathf.Exp(-nx * nx * 24f) * Mathf.Clamp01(ny + 0.1f) * 0.45f;
                                c *= (1f - crease);
                                break;
                            }
                            case 2: // Strawberry: 3D recessed golden achenes
                            {
                                float gx = Mathf.Repeat(lon * 5.2f + Mathf.Floor(lat * 6f) * 0.5f, 1f) - 0.5f;
                                float gy = Mathf.Repeat(lat * 6.0f, 1f) - 0.5f;
                                float sd = Mathf.Sqrt(gx * gx + gy * gy);
                                if (ny < 0.62f && sd < 0.17f)
                                {
                                    float pit = Mathf.Clamp01((0.17f - sd) * 10f);
                                    c = Color.Lerp(c, Palette.Hex("#7F1D1D"), pit * 0.55f);
                                    if (sd < 0.09f)
                                        c = Color.Lerp(c, Palette.FeverGold, Mathf.Clamp01((0.09f - sd) * 16f));
                                }
                                break;
                            }
                            case 3: // Tangerine / 4: Lemon: citrus oil dimples
                            case 4:
                            {
                                float pore = Mathf.PerlinNoise(lon * 18f + 2f, lat * 18f + 9f);
                                float poreFactor = Mathf.SmoothStep(0.55f, 0.78f, pore);
                                c = Color.Lerp(c, c * 0.74f, poreFactor * 0.45f);
                                c = Color.Lerp(c, Color.white, Mathf.SmoothStep(0.2f, 0.55f, pore) * 0.06f);
                                break;
                            }
                            case 5: // Kiwi: fuzzy rim peeling back to vivid emerald core & radial seeds
                            {
                                float radial = Mathf.Sqrt(nx * nx + ny * ny);
                                if (radial < 0.76f)
                                {
                                    Color pulp = Color.Lerp(Palette.Hex("#D9F99D"), Palette.Hex("#65A30D"), Mathf.SmoothStep(0.18f, 0.76f, radial));
                                    float seedAng = Mathf.Atan2(ny, nx);
                                    float rays = Mathf.Abs(Mathf.Sin(seedAng * 10f));
                                    if (radial > 0.25f && radial < 0.48f && rays > 0.84f)
                                    {
                                        float seed = Mathf.SmoothStep(0.84f, 0.96f, rays) * (1f - Mathf.Abs(radial - 0.365f) / 0.12f);
                                        pulp = Color.Lerp(pulp, Palette.Hex("#1A2E05"), Mathf.Clamp01(seed * 2f));
                                    }
                                    c = Color.Lerp(c, pulp, Mathf.Clamp01((0.76f - radial) * 16f) * (0.65f + 0.35f * diff));
                                }
                                else
                                {
                                    float fuzz = Mathf.PerlinNoise(nx * 24f + 1.1f, ny * 24f + 2.2f);
                                    c = Color.Lerp(Palette.Hex("#78350F"), Palette.Hex("#A16207"), fuzz) * (0.4f + 0.65f * diff);
                                }
                                break;
                            }
                            case 6: // Peach: warm blush + vertical crease
                            {
                                float blush = Mathf.SmoothStep(-0.4f, 0.75f, ny - nx * 0.25f);
                                c = Color.Lerp(Palette.Hex("#FDBA74"), Palette.Hex("#F43F5E"), blush * 0.72f) * (0.35f + 0.68f * diff);
                                float crease = Mathf.Exp(-nx * nx * 28f) * Mathf.Clamp01(ny + 0.35f) * 0.42f;
                                c *= (1f - crease);
                                break;
                            }
                            case 7: // Apple: rich mottled red skin + bright golden cheek
                            {
                                float cheek = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.28f, -0.18f)) * 1.3f);
                                c = Color.Lerp(c, Palette.Hex("#FBBF24"), cheek * 0.38f);
                                float fleck = Mathf.PerlinNoise(lon * 14f, lat * 14f);
                                if (fleck > 0.76f) c = Color.Lerp(c, Color.white, 0.14f);
                                break;
                            }
                            case 8: // Pineapple: 3D diamond scales + bright golden eyes
                            {
                                float d1 = Mathf.Sin((lon * 6.5f + lat * 6.5f) * Mathf.PI);
                                float d2 = Mathf.Sin((lon * 6.5f - lat * 6.5f) * Mathf.PI);
                                float groove = Mathf.Clamp01(Mathf.Min(Mathf.Abs(d1), Mathf.Abs(d2)) * 2.4f);
                                Color scaleCol = Color.Lerp(Palette.Hex("#92400E"), Palette.Hex("#FACC15"), groove);
                                float eye = Mathf.Exp(-(d1 * d1 + d2 * d2) * 3f);
                                scaleCol = Color.Lerp(scaleCol, Palette.Hex("#FEF08A"), eye * 0.55f);
                                c = Color.Lerp(c, scaleCol * (0.42f + 0.70f * diff), 0.78f);
                                break;
                            }
                            case 9: // Melon / Cantaloupe: 3D netted cork webbing
                            {
                                float w1 = Mathf.Abs(Mathf.Sin(lon * 8f + Mathf.PerlinNoise(lon * 4f, lat * 4f) * 3f));
                                float w2 = Mathf.Abs(Mathf.Sin(lat * 9f + Mathf.PerlinNoise(lat * 4f, lon * 4f) * 3f));
                                float web = Mathf.Max(Mathf.Exp(-w1 * 9f), Mathf.Exp(-w2 * 9f));
                                c = Color.Lerp(c, Palette.Hex("#D9F99D"), web * 0.62f * (0.45f + 0.55f * diff));
                                break;
                            }
                            case 10: // Watermelon: rich dark jade wavy longitudinal tiger stripes
                            {
                                float wiggle = Mathf.Sin(lat * 10f) * 0.22f + (fbm - 0.5f) * 0.35f;
                                float band = Mathf.Sin((lon + wiggle) * 7.0f) * 0.5f + 0.5f;
                                float stripe = Mathf.SmoothStep(0.32f, 0.58f, band);
                                Color darkRind = Palette.Hex("#064E3B");
                                Color lightRind = Palette.Hex("#4ADE80");
                                c = Color.Lerp(darkRind, lightRind, stripe) * (0.35f + 0.72f * diff);
                                break;
                            }
                        }

                        // Soft glossy top-left specular highlight & bounce rim
                        float specPow = idx == 6 || idx == 5 ? 16f : 34f;
                        float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, (lightDir + Vector3.forward).normalized)), specPow);
                        c = Color.Lerp(c, Color.white, spec * (idx == 6 ? 0.42f : 0.86f));
                        c += new Color(tier.accentColor.r, tier.accentColor.g, tier.accentColor.b, 0f) * fresnel * 0.34f;
                        c.a = bodyAlpha;
                        outCol = c;
                    }

                    // Crown / Stem / Leaf detail on top
                    if (idx == 8) // Pineapple spiky leafy crown seeded seamlessly into fruit top
                    {
                        for (int sp = -2; sp <= 2; sp++)
                        {
                            float sway = sp * 0.14f;
                            float pxLeaf = nx - sway * Mathf.Max(0f, ny - 0.72f) * 2.1f;
                            float pyLeaf = ny - 0.80f;
                            if (pyLeaf >= 0f && pyLeaf < 0.38f)
                            {
                                float halfW = Mathf.Lerp(0.15f - Mathf.Abs(sp) * 0.015f, 0.01f, pyLeaf / 0.38f);
                                if (Mathf.Abs(pxLeaf) < halfW)
                                {
                                    Color leaf = Color.Lerp(Palette.Hex("#15803D"), Palette.Hex("#4ADE80"), 1f - Mathf.Abs(pxLeaf) / Mathf.Max(0.01f, halfW));
                                    leaf.a = Mathf.Clamp01((halfW - Mathf.Abs(pxLeaf)) * 20f) * Mathf.Clamp01((ny - 0.78f) * 14f);
                                    outCol = AlphaBlend(outCol, leaf);
                                }
                            }
                        }
                    }
                    else if (tier.decoration == DecorationType.LeafStem || idx == 2)
                    {
                        if (idx == 2) // Strawberry 5-petal leafy crown
                        {
                            float ly = ny - 0.82f;
                            float angleL = Mathf.Atan2(ly, nx);
                            float petals = Mathf.Cos(nx * 14f) * 0.08f + 0.18f;
                            if (ny > 0.72f && ny < 0.72f + petals && Mathf.Abs(nx) < 0.56f)
                            {
                                float la = Mathf.Clamp01((0.56f - Mathf.Abs(nx)) * 12f);
                                Color leaf = Color.Lerp(Palette.Hex("#15803D"), Palette.SuccessMint, Mathf.Clamp01((ny - 0.72f) * 4f));
                                leaf.a = la;
                                outCol = AlphaBlend(outCol, leaf);
                            }
                        }
                        else if (idx != 0)
                        {
                            // Stem + crisp single/double leaf
                            if (Mathf.Abs(nx - ny * 0.08f + 0.05f) < 0.045f && ny > 0.78f && ny < 1.08f)
                            {
                                Color stem = Palette.Hex("#78350F");
                                outCol = AlphaBlend(outCol, stem);
                            }
                            float lx = (dx - orbR * 0.19f) / (orbR * 0.28f);
                            float ly = (dy - orbR * 0.90f) / (orbR * 0.13f);
                            float ld = lx * lx + ly * ly;
                            if (ld < 1f && dy > orbR * 0.76f)
                            {
                                Color leaf = Color.Lerp(Palette.SuccessMint, Palette.Hex("#047857"), ld * 0.55f);
                                leaf.a = Mathf.Clamp01((1f - ld) * 8f);
                                outCol = AlphaBlend(outCol, leaf);
                            }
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
            int idx = tier != null ? tier.tierIndex : 0;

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
                        float fresnel = Mathf.Pow(1f - nz, 2.1f);
                        float caustic = Mathf.PerlinNoise(nx * 5.0f + idx * 1.9f, ny * 5.0f + 2.7f);

                        // Crystal aquamarine pearl interior so creatures stand out vividly against pure ocean blue
                        Color pearlWater = Color.Lerp(Palette.OceanAbyss, Palette.Hex("#0284C7"), 0.32f + 0.68f * diff);
                        pearlWater = Color.Lerp(pearlWater, Palette.OceanAqua, caustic * 0.24f);
                        pearlWater = Color.Lerp(pearlWater, tier.accentColor, 0.14f);

                        // Inner recognizable stylized sea creature silhouette encapsulated inside the pearl
                        float silhouetteMask;
                        Color creatureCol = EvaluateOceanCreatureEmblem(idx, nx, ny, tier.primaryColor, tier.accentColor, out silhouetteMask);
                        if (silhouetteMask > 0.01f)
                        {
                            Color shadedCreature = creatureCol * (0.62f + 0.48f * diff);
                            pearlWater = Color.Lerp(pearlWater, shadedCreature, silhouetteMask * 0.94f);
                        }

                        // Subtle crystal glass dome + top-left crescent sheen + cyan rim aura
                        float glassArc = Mathf.Exp(-Mathf.Pow((nx * 0.85f - ny * 0.85f + 0.55f) * 3.8f, 2f)) * Mathf.Clamp01(ny + 0.2f);
                        float spec = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, (lightDir + Vector3.forward).normalized)), 32f);
                        pearlWater = Color.Lerp(pearlWater, Color.white, spec * 0.85f + glassArc * 0.18f);
                        pearlWater += new Color(Palette.NeonCyan.r, Palette.NeonCyan.g, Palette.NeonCyan.b, 0f) * fresnel * 0.55f;
                        pearlWater.a = bodyAlpha;
                        outCol = pearlWater;
                    }

                    // Dual crystal bubbles sparkling near rim
                    float b1 = Vector2.Distance(new Vector2(dx / orbR, dy / orbR), new Vector2(0.76f, 0.74f));
                    float b2 = Vector2.Distance(new Vector2(dx / orbR, dy / orbR), new Vector2(0.90f, 0.54f));
                    if (b1 < 0.13f || b2 < 0.08f)
                    {
                        float ba = Mathf.Max(Mathf.Clamp01((0.13f - b1) * 16f), Mathf.Clamp01((0.08f - b2) * 20f));
                        Color bubble = new Color(Palette.IceBlue.r, Palette.IceBlue.g, Palette.IceBlue.b, ba * 0.82f);
                        outCol = AlphaBlend(outCol, bubble);
                    }

                    px[y * size + x] = outCol;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
        }

        private static Color EvaluateOceanCreatureEmblem(int tierIdx, float nx, float ny, Color primary, Color accent, out float mask)
        {
            mask = 0f;
            Color col = Color.Lerp(primary, Color.white, 0.35f);
            float sx = nx * 1.48f;
            float sy = ny * 1.48f;

            switch (tierIdx)
            {
                case 0: // Shrimp: C-curve coral shrimp + fan tail
                {
                    float r = Mathf.Sqrt(sx * sx + sy * sy);
                    float ang = Mathf.Atan2(sy, sx);
                    float arc = Mathf.Abs(r - 0.38f) < 0.16f && (ang > -1.4f && ang < 2.2f) ? 1f : 0f;
                    float head = Vector2.Distance(new Vector2(sx, sy), new Vector2(0.28f, 0.25f)) < 0.20f ? 1f : 0f;
                    mask = Mathf.Max(arc, head);
                    float seg = Mathf.Sin(ang * 10f) * 0.5f + 0.5f;
                    col = Color.Lerp(Palette.Hex("#FB7185"), Palette.Hex("#FDBA74"), seg);
                    break;
                }
                case 1: // Clownfish: bright orange body + crisp black-outlined white stripes + anti-aliased tail
                {
                    float body = (sx / 0.50f) * (sx / 0.50f) + (sy / 0.32f) * (sy / 0.32f);
                    float tailSpan = (-sx - 0.24f) * 0.68f;
                    float tailA = (sx < -0.32f && sx > -0.76f)
                        ? Mathf.Clamp01((tailSpan - Mathf.Abs(sy)) * 18f) * Mathf.Clamp01((sx + 0.76f) * 18f)
                        : 0f;
                    mask = Mathf.Max(Mathf.Clamp01((1f - body) * 8f), tailA);
                    bool stripe = Mathf.Abs(sx - 0.16f) < 0.085f || Mathf.Abs(sx + 0.22f) < 0.075f;
                    bool stripeEdge = Mathf.Abs(sx - 0.16f) < 0.115f || Mathf.Abs(sx + 0.22f) < 0.105f;
                    col = stripe ? Color.white : (stripeEdge ? Palette.SpaceDeep : Palette.Hex("#F97316"));
                    break;
                }
                case 2: // Crab: red shell + twin raised pincers
                {
                    float shell = (sx / 0.45f) * (sx / 0.45f) + ((sy + 0.1f) / 0.32f) * ((sy + 0.1f) / 0.32f);
                    float clawL = Vector2.Distance(new Vector2(sx, sy), new Vector2(-0.42f, 0.38f));
                    float clawR = Vector2.Distance(new Vector2(sx, sy), new Vector2(0.42f, 0.38f));
                    float legs = (Mathf.Abs(sy + 0.16f) < 0.22f && Mathf.Abs(Mathf.Sin(sy * 28f)) > 0.45f && Mathf.Abs(sx) > 0.35f && Mathf.Abs(sx) < 0.72f) ? 1f : 0f;
                    mask = Mathf.Max(Mathf.Clamp01((1f - shell) * 8f), Mathf.Max(Mathf.Clamp01((0.18f - Mathf.Min(clawL, clawR)) * 18f), legs));
                    col = Palette.Hex("#EF4444");
                    break;
                }
                case 3: // Sea Turtle: hexagonal green carapace + 4 flippers + head
                {
                    float shell = (sx / 0.38f) * (sx / 0.38f) + (sy / 0.48f) * (sy / 0.48f);
                    float head = Vector2.Distance(new Vector2(sx, sy), new Vector2(0f, 0.56f)) < 0.15f ? 1f : 0f;
                    float fl1 = Vector2.Distance(new Vector2(sx * 0.7f, sy), new Vector2(-0.36f, 0.22f)) < 0.17f ? 1f : 0f;
                    float fl2 = Vector2.Distance(new Vector2(sx * 0.7f, sy), new Vector2(0.36f, 0.22f)) < 0.17f ? 1f : 0f;
                    float fl3 = Vector2.Distance(new Vector2(sx * 0.8f, sy), new Vector2(-0.26f, -0.45f)) < 0.13f ? 1f : 0f;
                    float fl4 = Vector2.Distance(new Vector2(sx * 0.8f, sy), new Vector2(0.26f, -0.45f)) < 0.13f ? 1f : 0f;
                    mask = Mathf.Max(Mathf.Clamp01((1f - shell) * 8f), Mathf.Max(head, Mathf.Max(Mathf.Max(fl1, fl2), Mathf.Max(fl3, fl4))));
                    float hex = Mathf.Sin(sx * 14f) * Mathf.Cos(sy * 14f);
                    col = shell < 0.9f && hex > 0.45f ? Palette.Hex("#86EFAC") : Palette.Hex("#10B981");
                    break;
                }
                case 4: // Octopus: rounded violet mantle + wavy tentacles
                {
                    float dome = Vector2.Distance(new Vector2(sx, sy), new Vector2(0f, 0.24f));
                    float tent = 0f;
                    if (sy < 0.12f && sy > -0.68f)
                    {
                        float wave = Mathf.Sin(sx * 16f + sy * 6f);
                        if (Mathf.Abs(sx) < 0.58f && wave > 0.25f) tent = 1f;
                    }
                    mask = Mathf.Max(Mathf.Clamp01((0.36f - dome) * 14f), tent);
                    bool eyes = Vector2.Distance(new Vector2(Mathf.Abs(sx), sy), new Vector2(0.14f, 0.20f)) < 0.06f;
                    col = eyes ? Color.white : Color.Lerp(Palette.Hex("#A855F7"), Palette.Hex("#F472B6"), Mathf.Clamp01((sy + 0.5f) * 0.8f));
                    break;
                }
                case 5: // Penguin: tuxedo black silhouette + crisp white belly + orange beak
                {
                    float oval = (sx / 0.42f) * (sx / 0.42f) + (sy / 0.58f) * (sy / 0.58f);
                    float wings = (Mathf.Abs(sx) > 0.34f && Mathf.Abs(sx) < 0.54f && sy < 0.15f && sy > -0.35f) ? 1f : 0f;
                    mask = Mathf.Max(Mathf.Clamp01((1f - oval) * 8f), wings);
                    float belly = (sx / 0.26f) * (sx / 0.26f) + ((sy + 0.08f) / 0.36f) * ((sy + 0.08f) / 0.36f);
                    bool beak = Mathf.Abs(sx) < 0.10f && sy > 0.22f && sy < 0.36f;
                    col = beak ? Palette.WarnAmber : (belly < 1f ? Color.white : Palette.Hex("#1E293B"));
                    break;
                }
                case 6: // Dolphin: joyful leaping crescent silhouette + dorsal fin
                {
                    float arch = Mathf.Abs(Vector2.Distance(new Vector2(sx, sy + 0.24f), Vector2.zero) - 0.44f);
                    float body = Mathf.Clamp01((0.15f - arch) * 16f) * (sy > -0.22f ? 1f : 0f);
                    float dorsal = Mathf.Abs(sx + 0.02f) < 0.10f && sy > 0.18f && sy < 0.44f && sy < 0.44f - Mathf.Abs(sx + 0.02f) * 2.2f ? 1f : 0f;
                    float tailSpan = Mathf.Clamp01((0.18f - Mathf.Abs(sy + 0.14f)) * 16f);
                    float tail = (sx < -0.36f && sx > -0.64f) ? tailSpan : 0f;
                    mask = Mathf.Max(body, Mathf.Max(dorsal, tail));
                    col = Color.Lerp(Palette.Hex("#38BDF8"), Color.white, Mathf.Clamp01(-sy * 0.4f + 0.5f));
                    break;
                }
                case 7: // Manta Ray: sweeping diamond wings + whip tail
                {
                    float wingW = Mathf.Lerp(0.68f, 0.12f, Mathf.Abs(sy) / 0.55f);
                    float rayBody = Mathf.Abs(sy) < 0.45f && Mathf.Abs(sx) < wingW - Mathf.Abs(sy) * 0.5f ? 1f : 0f;
                    float tail = Mathf.Abs(sx) < 0.03f && sy < -0.2f && sy > -0.78f ? 1f : 0f;
                    mask = Mathf.Max(rayBody, tail);
                    col = Color.Lerp(Palette.Hex("#6366F1"), Palette.Hex("#67E8F9"), Mathf.Clamp01(Mathf.Abs(sx) * 1.4f));
                    break;
                }
                case 8: // Hammerhead Shark: iconic T-shaped head + sleek body
                {
                    float hammer = Mathf.Abs(sy - 0.36f) < 0.12f && Mathf.Abs(sx) < 0.46f ? 1f : 0f;
                    float torso = Mathf.Abs(sx) < Mathf.Lerp(0.24f, 0.08f, Mathf.Clamp01((0.36f - sy) / 0.9f)) && sy <= 0.36f && sy > -0.62f ? 1f : 0f;
                    float fins = Mathf.Abs(sy + 0.05f) < 0.14f && Mathf.Abs(sx) < 0.45f ? 1f : 0f;
                    mask = Mathf.Max(hammer, Mathf.Max(torso, fins));
                    col = Color.Lerp(Palette.Hex("#0EA5E9"), Palette.Hex("#E2E8F0"), Mathf.Clamp01(0.4f - sy));
                    break;
                }
                case 9: // Orca Whale: dramatic black/white body + unmistakable white eye patch
                {
                    float body = ((sx - 0.06f) / 0.52f) * ((sx - 0.06f) / 0.52f) + (sy / 0.30f) * (sy / 0.30f);
                    float dorsal = Mathf.Abs(sx + 0.02f) < 0.10f && sy > 0.22f && sy < 0.54f ? 1f : 0f;
                    float flukeH = (-0.42f - sx) * 0.85f + 0.05f;
                    float fluke = (sx < -0.40f && sx > -0.68f) ? Mathf.Clamp01((flukeH - Mathf.Abs(sy)) * 18f) * Mathf.Clamp01((sx + 0.68f) * 18f) : 0f;
                    mask = Mathf.Max(Mathf.Clamp01((1f - body) * 8f), Mathf.Max(dorsal, fluke));
                    bool eyePatch = Vector2.Distance(new Vector2(sx * 0.78f, sy), new Vector2(0.22f, 0.07f)) < 0.095f;
                    bool whiteBelly = sy < -0.09f && sx > -0.22f;
                    col = (eyePatch || whiteBelly) ? Color.white : Palette.Hex("#0F172A");
                    break;
                }
                default: // 10: Blue Whale with pleated belly grooves & bounded tapered tail
                {
                    float body = ((sx - 0.05f) / 0.56f) * ((sx - 0.05f) / 0.56f) + (sy / 0.30f) * (sy / 0.30f);
                    float flukeH = (-0.44f - sx) * 0.88f + 0.05f;
                    float tail = (sx < -0.42f && sx > -0.72f) ? Mathf.Clamp01((flukeH - Mathf.Abs(sy)) * 18f) * Mathf.Clamp01((sx + 0.72f) * 18f) : 0f;
                    mask = Mathf.Max(Mathf.Clamp01((1f - body) * 8f), tail);
                    bool grooves = sy < -0.04f && sx > -0.08f && Mathf.Sin(sy * 38f) > 0.2f;
                    col = grooves ? Palette.IceBlue : Palette.Hex("#1D4ED8");
                    break;
                }
            }

            if (mask <= 0.01f) col = primary;
            return col;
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

        // ───────────────── UI ICON SPRITES (128px SDF Anti-Aliased Vector Icons) ─────────────────

        private static Sprite BuildSdfIcon(string key, int size, System.Func<float, float, Color> eval)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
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
                    px[y * size + x] = eval(nx, ny);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            Cache[key] = sp;
            return sp;
        }

        private static float SdRoundBox(float px, float py, float bx, float by, float r)
        {
            float qx = Mathf.Abs(px) - bx + r;
            float qy = Mathf.Abs(py) - by + r;
            return Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                   + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float AaMask(float sdf, float feather = 0.032f) => Mathf.Clamp01(0.5f - sdf / feather);

        /// <summary>Glossy 3D bevel gold coin icon with inner star crest.</summary>
        public static Sprite GetCoinIcon() => BuildSdfIcon("ui_coin_icon_128", 128, (nx, ny) =>
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float outer = AaMask(r - 0.86f);
            if (outer <= 0f) return Color.clear;

            Color rim = Color.Lerp(Palette.WarnAmber, Palette.FeverGold, ny * 0.5f + 0.5f);
            Color inner = Color.Lerp(Palette.AccentGold, Palette.FeverGold, Mathf.Clamp01(ny * 0.6f + 0.55f));
            float bevel = Mathf.SmoothStep(0.68f, 0.72f, r);
            Color c = Color.Lerp(inner, rim * 0.88f, bevel);

            float gloss = Mathf.Exp(-Mathf.Pow((nx + 0.25f) * 3.2f, 2f) - Mathf.Pow((ny - 0.28f) * 3.2f, 2f));
            c = Color.Lerp(c, Color.white, gloss * 0.55f);

            float hole = AaMask(Mathf.Abs(r - 0.54f) - 0.035f);
            c = Color.Lerp(c, Palette.WarnAmber * 0.85f, hole * 0.45f);
            c.a = outer;
            return c;
        });

        /// <summary>Rounded ribbon-wrapped gift box icon for daily rewards.</summary>
        public static Sprite GetGiftIcon() => BuildSdfIcon("ui_gift_icon_128", 128, (nx, ny) =>
        {
            float body = SdRoundBox(nx, ny + 0.16f, 0.56f, 0.42f, 0.10f);
            float lid = SdRoundBox(nx, ny - 0.30f, 0.66f, 0.14f, 0.08f);
            float bowL = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.18f, 0.56f)) - 0.16f;
            float bowR = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.18f, 0.56f)) - 0.16f;

            float mBody = AaMask(body);
            float mLid = AaMask(lid);
            float mBow = Mathf.Max(AaMask(bowL), AaMask(bowR));
            float a = Mathf.Max(mBody, Mathf.Max(mLid, mBow));
            if (a <= 0f) return Color.clear;

            Color boxCol = Color.Lerp(Palette.Hex("#059669"), Palette.SuccessMint, ny * 0.4f + 0.6f);
            Color lidCol = Color.Lerp(Palette.SuccessMint, Palette.Hex("#6EE7B7"), 0.5f);
            Color ribCol = Color.Lerp(Palette.WarnAmber, Palette.FeverGold, ny * 0.4f + 0.5f);

            Color c = mLid > 0.4f ? lidCol : boxCol;
            bool isVertRib = Mathf.Abs(nx) < 0.13f && (mBody > 0.1f || mLid > 0.1f);
            bool isHorizRib = Mathf.Abs(ny - 0.30f) < 0.06f && mLid > 0.1f;
            if (isVertRib || isHorizRib || mBow > mBody * 0.8f && mBow > mLid)
                c = ribCol;

            c.a = a;
            return c;
        });

        /// <summary>Royal gold VIP crown icon with 3 crisp spires, orb tips, and ruby/sapphire/emerald gems.</summary>
        public static Sprite GetCrownIcon() => BuildSdfIcon("ui_crown_icon_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float baseBand = SdRoundBox(nx, ny + 0.44f, 0.64f, 0.13f, 0.06f);
            float m = AaMask(baseBand);

            // Center spire + left/right angled spires + jeweled orb tips
            float cPeak = (ny >= -0.34f && ny <= 0.52f)
                ? Mathf.Abs(nx) - Mathf.Lerp(0.32f, 0.04f, (ny + 0.34f) / 0.86f)
                : 1f;
            float lPeak = (ny >= -0.34f && ny <= 0.36f)
                ? Mathf.Abs(nx - Mathf.Lerp(-0.42f, -0.58f, (ny + 0.34f) / 0.70f)) - Mathf.Lerp(0.22f, 0.04f, (ny + 0.34f) / 0.70f)
                : 1f;
            float rPeak = (ny >= -0.34f && ny <= 0.36f)
                ? Mathf.Abs(nx - Mathf.Lerp(0.42f, 0.58f, (ny + 0.34f) / 0.70f)) - Mathf.Lerp(0.22f, 0.04f, (ny + 0.34f) / 0.70f)
                : 1f;
            float web = SdRoundBox(nx, ny + 0.18f, 0.54f, 0.20f, 0.04f);

            float tipC = Vector2.Distance(p, new Vector2(0f, 0.56f)) - 0.10f;
            float tipL = Vector2.Distance(p, new Vector2(-0.60f, 0.40f)) - 0.09f;
            float tipR = Vector2.Distance(p, new Vector2(0.60f, 0.40f)) - 0.09f;

            float d = Mathf.Min(Mathf.Min(cPeak, Mathf.Min(lPeak, rPeak)), Mathf.Min(web, Mathf.Min(tipC, Mathf.Min(tipL, tipR))));
            m = Mathf.Max(m, AaMask(d));
            if (m <= 0f) return Color.clear;

            Color c = Color.Lerp(Palette.WarnAmber, Palette.FeverGold, ny * 0.5f + 0.55f);
            float gC = Vector2.Distance(p, new Vector2(0f, -0.14f));
            float gL = Vector2.Distance(p, new Vector2(-0.36f, -0.18f));
            float gR = Vector2.Distance(p, new Vector2(0.36f, -0.18f));
            if (gC < 0.10f) c = Color.Lerp(c, Palette.NeonMagenta, AaMask(gC - 0.08f));
            else if (gL < 0.08f || gR < 0.08f) c = Color.Lerp(c, Palette.NeonCyan, AaMask(Mathf.Min(gL, gR) - 0.06f));

            c.a = m;
            return c;
        });

        /// <summary>Crisp speaker + curved wave arcs icon for Audio/SFX.</summary>
        public static Sprite GetSpeakerIcon() => BuildSdfIcon("ui_speaker_icon_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float back = SdRoundBox(nx + 0.42f, ny, 0.22f, 0.24f, 0.06f);
            float cone = (nx >= -0.26f && nx <= 0.14f && Mathf.Abs(ny) <= Mathf.Lerp(0.24f, 0.58f, (nx + 0.26f) / 0.40f))
                ? Mathf.Abs(ny) - Mathf.Lerp(0.24f, 0.58f, (nx + 0.26f) / 0.40f)
                : 1f;
            float bodyA = Mathf.Max(AaMask(back), Mathf.Max(AaMask(cone), AaMask(Mathf.Abs(nx - 0.11f) - 0.03f) * Mathf.Clamp01((0.56f - Mathf.Abs(ny)) * 20f)));

            float rWave = Vector2.Distance(p, new Vector2(-0.04f, 0f));
            float ang = Mathf.Atan2(ny, nx + 0.04f);
            float arcMask = Mathf.Abs(ang) < 0.85f ? Mathf.Clamp01((0.85f - Mathf.Abs(ang)) * 8f) : 0f;
            float w1 = AaMask(Mathf.Abs(rWave - 0.42f) - 0.045f) * arcMask;
            float w2 = AaMask(Mathf.Abs(rWave - 0.68f) - 0.045f) * arcMask * 0.85f;

            float a = Mathf.Max(bodyA, Mathf.Max(w1, w2));
            if (a <= 0f) return Color.clear;
            return new Color(1f, 1f, 1f, a);
        });

        /// <summary>Smooth beveled musical note icon for Background Music.</summary>
        public static Sprite GetMusicNoteIcon() => BuildSdfIcon("ui_music_note_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float head1 = Vector2.Distance(new Vector2((nx + 0.28f) * 0.82f, ny + 0.42f), Vector2.zero) - 0.19f;
            float head2 = Vector2.Distance(new Vector2((nx - 0.26f) * 0.82f, ny + 0.30f), Vector2.zero) - 0.19f;
            float stem1 = SdSegment(p, new Vector2(-0.10f, -0.40f), new Vector2(-0.10f, 0.54f)) - 0.06f;
            float stem2 = SdSegment(p, new Vector2(0.44f, -0.28f), new Vector2(0.44f, 0.64f)) - 0.06f;
            float beam = SdSegment(p, new Vector2(-0.10f, 0.52f), new Vector2(0.44f, 0.62f)) - 0.085f;

            float d = Mathf.Min(Mathf.Min(head1, head2), Mathf.Min(Mathf.Min(stem1, stem2), beam));
            float a = AaMask(d);
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Smooth hollow smartphone + curved motion arcs for Vibration/Haptics.</summary>
        public static Sprite GetVibrationIcon() => BuildSdfIcon("ui_vibration_icon_128", 128, (nx, ny) =>
        {
            float outerBox = SdRoundBox(nx, ny, 0.30f, 0.58f, 0.10f);
            float innerCut = SdRoundBox(nx, ny, 0.20f, 0.44f, 0.05f);
            float frame = Mathf.Max(outerBox, -innerCut);
            float btn = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, -0.36f)) - 0.045f;

            float ax = Mathf.Abs(nx);
            float rSide = Vector2.Distance(new Vector2(ax, ny), new Vector2(0.18f, 0f));
            float wMask = Mathf.Abs(ny) < 0.42f ? Mathf.Clamp01((0.42f - Mathf.Abs(ny)) * 8f) : 0f;
            float w1 = AaMask(Mathf.Abs(rSide - 0.36f) - 0.038f) * wMask * 0.88f;
            float w2 = AaMask(Mathf.Abs(rSide - 0.54f) - 0.038f) * wMask * 0.72f;

            float a = Mathf.Max(Mathf.Max(AaMask(frame), AaMask(btn)), Mathf.Max(w1, w2));
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Smooth Location Pin over Map Fold icon for Level Map.</summary>
        public static Sprite GetMapIcon() => BuildSdfIcon("ui_map_icon_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float pinCircle = Vector2.Distance(p, new Vector2(0f, 0.20f)) - 0.36f;
            float cone = (ny < 0.20f && ny > -0.58f && Mathf.Abs(nx) < Mathf.Lerp(0f, 0.33f, (ny + 0.58f) / 0.78f))
                ? Mathf.Abs(nx) - Mathf.Lerp(0f, 0.33f, (ny + 0.58f) / 0.78f)
                : 1f;
            float outer = Mathf.Max(AaMask(pinCircle), AaMask(cone));
            float hole = AaMask(Vector2.Distance(p, new Vector2(0f, 0.20f)) - 0.15f);
            float ringBase = AaMask(Mathf.Abs(Vector2.Distance(new Vector2(nx * 0.65f, (ny + 0.62f) * 1.8f), Vector2.zero) - 0.35f) - 0.04f) * 0.75f;

            float a = Mathf.Max(outer * (1f - hole * 0.82f), ringBase);
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Angled Spyglass / Telescope icon for Cosmic Atlas.</summary>
        public static Sprite GetTelescopeIcon() => BuildSdfIcon("ui_telescope_icon_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float tube1 = SdSegment(p, new Vector2(-0.52f, -0.32f), new Vector2(0.05f, 0.18f)) - 0.16f;
            float tube2 = SdSegment(p, new Vector2(0.02f, 0.15f), new Vector2(0.52f, 0.56f)) - 0.10f;
            float leg1 = SdSegment(p, new Vector2(0f, 0.02f), new Vector2(-0.28f, -0.68f)) - 0.045f;
            float leg2 = SdSegment(p, new Vector2(0f, 0.02f), new Vector2(0.28f, -0.68f)) - 0.045f;
            float d = Mathf.Min(Mathf.Min(tube1, tube2), Mathf.Min(leg1, leg2));
            float a = AaMask(d);
            if (a <= 0f) return Color.clear;
            Color col = Vector2.Distance(p, new Vector2(-0.52f, -0.32f)) < 0.17f ? Palette.IceBlue : Color.white;
            col.a = a;
            return col;
        });

        /// <summary>Polished gold Trophy Cup icon for Trophies & Leaderboard.</summary>
        public static Sprite GetTrophyIcon() => BuildSdfIcon("ui_trophy_icon_128", 128, (nx, ny) =>
        {
            float cupW = Mathf.Lerp(0.18f, 0.48f, Mathf.Clamp01((ny + 0.10f) / 0.72f));
            float cup = (ny >= -0.10f && ny <= 0.62f) ? Mathf.Abs(nx) - cupW : 1f;
            float rim = SdRoundBox(nx, ny - 0.62f, 0.52f, 0.07f, 0.03f);
            float stem = SdRoundBox(nx, ny + 0.30f, 0.10f, 0.22f, 0.03f);
            float basePlinth = SdRoundBox(nx, ny + 0.58f, 0.36f, 0.10f, 0.04f);

            float hDist = Vector2.Distance(new Vector2(Mathf.Abs(nx), ny), new Vector2(0.46f, 0.36f));
            float handles = Mathf.Max(Mathf.Abs(hDist - 0.16f) - 0.045f, -(Mathf.Abs(nx) - 0.36f));

            float d = Mathf.Min(Mathf.Min(cup, rim), Mathf.Min(Mathf.Min(stem, basePlinth), handles));
            float a = AaMask(d);
            if (a <= 0f) return Color.clear;
            Color c = Color.Lerp(Palette.WarnAmber, Palette.FeverGold, ny * 0.5f + 0.55f);
            c.a = a;
            return c;
        });

        /// <summary>Rounded modern Play triangle icon.</summary>
        public static Sprite GetPlayArrowIcon() => BuildSdfIcon("ui_play_arrow_128", 128, (nx, ny) =>
        {
            float halfY = Mathf.Lerp(0.62f, 0f, Mathf.Clamp01((nx + 0.42f) / 1.02f));
            float d = (nx >= -0.44f && nx <= 0.60f) ? Mathf.Max(Mathf.Abs(ny) - halfY, -0.44f - nx) : 1f;
            float a = AaMask(d - 0.04f, 0.045f);
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Smooth glowing Infinity ∞ icon for Endless mode.</summary>
        public static Sprite GetInfinityIcon() => BuildSdfIcon("ui_infinity_icon_128", 128, (nx, ny) =>
        {
            float c1 = Mathf.Abs(Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.34f, 0f)) - 0.32f) - 0.085f;
            float c2 = Mathf.Abs(Vector2.Distance(new Vector2(nx, ny), new Vector2(0.34f, 0f)) - 0.32f) - 0.085f;
            float a = AaMask(Mathf.Min(c1, c2));
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Clean architectural House icon with arched door.</summary>
        public static Sprite GetHomeIcon() => BuildSdfIcon("ui_home_icon_128", 128, (nx, ny) =>
        {
            float roof = (ny >= 0.04f && ny <= 0.68f) ? Mathf.Abs(nx) - Mathf.Lerp(0.72f, 0f, (ny - 0.04f) / 0.64f) : 1f;
            float walls = SdRoundBox(nx, ny + 0.30f, 0.48f, 0.34f, 0.04f);
            float door = SdRoundBox(nx, ny + 0.42f, 0.14f, 0.22f, 0.04f);
            float d = Mathf.Max(Mathf.Min(roof, walls), -door);
            float a = AaMask(d);
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Smooth circular Refresh arrow icon.</summary>
        public static Sprite GetRefreshIcon() => BuildSdfIcon("ui_refresh_icon_128", 128, (nx, ny) =>
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float ang = Mathf.Atan2(ny, nx);
            float arcMask = (ang > -2.6f && ang < 0.55f) ? 0f : 1f;
            float ring = (ang < 0.55f || ang > 1.05f) ? Mathf.Abs(r - 0.52f) - 0.09f : 1f;

            Vector2 tip = new Vector2(Mathf.Cos(0.70f) * 0.52f, Mathf.Sin(0.70f) * 0.52f);
            float head1 = SdSegment(new Vector2(nx, ny), tip, tip + new Vector2(-0.26f, 0.06f)) - 0.06f;
            float head2 = SdSegment(new Vector2(nx, ny), tip, tip + new Vector2(0.02f, 0.26f)) - 0.06f;
            float d = Mathf.Min(ring, Mathf.Min(head1, head2));
            float a = AaMask(d);
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Clean hollowed Padlock icon with keyhole for locked worlds.</summary>
        public static Sprite GetLockIcon() => BuildSdfIcon("ui_lock_icon_128", 128, (nx, ny) =>
        {
            float body = SdRoundBox(nx, ny + 0.26f, 0.46f, 0.36f, 0.09f);
            float shackleOuter = Vector2.Distance(new Vector2(nx, Mathf.Max(0f, ny - 0.12f)), new Vector2(0f, 0.12f)) - 0.34f;
            float shackleInner = Vector2.Distance(new Vector2(nx, Mathf.Max(0f, ny - 0.12f)), new Vector2(0f, 0.12f)) - 0.21f;
            float shackle = ny > 0.05f ? Mathf.Max(shackleOuter, -shackleInner) : 1f;

            float keyhole = Mathf.Min(Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, -0.20f)) - 0.09f,
                SdRoundBox(nx, ny + 0.34f, 0.045f, 0.12f, 0.02f));
            float d = Mathf.Max(Mathf.Min(body, shackle), -keyhole);
            float a = AaMask(d);
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Clock icon for countdown timers.</summary>
        public static Sprite GetClockIcon() => BuildSdfIcon("ui_clock_icon_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float ring = Mathf.Abs(Vector2.Distance(p, Vector2.zero) - 0.66f) - 0.085f;
            float h1 = SdSegment(p, Vector2.zero, new Vector2(0f, 0.38f)) - 0.06f;
            float h2 = SdSegment(p, Vector2.zero, new Vector2(0.28f, -0.14f)) - 0.06f;
            float a = AaMask(Mathf.Min(ring, Mathf.Min(h1, h2)));
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Dual curved arrows Swap icon for Held ↔ Next Orb swapping.</summary>
        public static Sprite GetSwapIcon() => BuildSdfIcon("ui_swap_icon_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float topBar = SdSegment(p, new Vector2(-0.52f, 0.26f), new Vector2(0.46f, 0.26f)) - 0.07f;
            float topTipA = SdSegment(p, new Vector2(0.48f, 0.26f), new Vector2(0.22f, 0.50f)) - 0.07f;
            float topTipB = SdSegment(p, new Vector2(0.48f, 0.26f), new Vector2(0.22f, 0.02f)) - 0.07f;

            float botBar = SdSegment(p, new Vector2(0.52f, -0.26f), new Vector2(-0.46f, -0.26f)) - 0.07f;
            float botTipA = SdSegment(p, new Vector2(-0.48f, -0.26f), new Vector2(-0.22f, -0.50f)) - 0.07f;
            float botTipB = SdSegment(p, new Vector2(-0.48f, -0.26f), new Vector2(-0.22f, -0.02f)) - 0.07f;

            float d = Mathf.Min(Mathf.Min(topBar, Mathf.Min(topTipA, topTipB)),
                                Mathf.Min(botBar, Mathf.Min(botTipA, botTipB)));
            float a = AaMask(d);
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Pointing Touch Hand / Finger icon for first-drop interactive tutorial.</summary>
        public static Sprite GetHandPointerIcon() => BuildSdfIcon("ui_hand_pointer_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float finger = SdSegment(p, new Vector2(-0.08f, -0.05f), new Vector2(-0.08f, 0.62f)) - 0.14f;
            float palm = SdRoundBox(nx - 0.05f, ny + 0.30f, 0.34f, 0.32f, 0.16f);
            float thumb = SdSegment(p, new Vector2(-0.24f, -0.18f), new Vector2(-0.48f, 0.04f)) - 0.11f;
            float d = Mathf.Min(finger, Mathf.Min(palm, thumb));
            float a = AaMask(d);
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Bright 4-ray cosmic sparkle icon for fever & interactive bursts.</summary>
        public static Sprite GetSparkleIcon() => BuildSdfIcon("ui_sparkle_icon_128", 128, (nx, ny) =>
        {
            float ax = Mathf.Abs(nx);
            float ay = Mathf.Abs(ny);
            float cross = Mathf.Exp(-(ax * 5.8f + ay * 1.4f)) + Mathf.Exp(-(ay * 5.8f + ax * 1.4f));
            float core = Mathf.Exp(-Mathf.Sqrt(ax * ax + ay * ay) * 3.8f);
            float a = Mathf.Clamp01((cross + core * 0.7f) * 0.95f);
            return a > 0.01f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Dropping orb + downward motion arc icon for Move/Drop Limit HUD pill.</summary>
        public static Sprite GetDropOrbIcon() => BuildSdfIcon("ui_drop_orb_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float orb = Vector2.Distance(p, new Vector2(0f, 0.24f)) - 0.34f;
            float chev1 = SdSegment(p, new Vector2(-0.34f, -0.22f), new Vector2(0f, -0.44f)) - 0.06f;
            float chev2 = SdSegment(p, new Vector2(0.34f, -0.22f), new Vector2(0f, -0.44f)) - 0.06f;
            float chev3 = SdSegment(p, new Vector2(-0.24f, -0.46f), new Vector2(0f, -0.66f)) - 0.05f;
            float chev4 = SdSegment(p, new Vector2(0.24f, -0.46f), new Vector2(0f, -0.66f)) - 0.05f;
            float a = AaMask(Mathf.Min(orb, Mathf.Min(Mathf.Min(chev1, chev2), Mathf.Min(chev3, chev4))));
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Gold-trimmed Treasure Chest icon for Star Milestone Rewards.</summary>
        public static Sprite GetChestIcon() => BuildSdfIcon("ui_chest_icon_128", 128, (nx, ny) =>
        {
            float baseBox = SdRoundBox(nx, ny + 0.22f, 0.62f, 0.34f, 0.09f);
            float lidBox = SdRoundBox(nx, ny - 0.24f, 0.66f, 0.24f, 0.16f);
            float latch = SdRoundBox(nx, ny + 0.02f, 0.14f, 0.16f, 0.04f);
            float mBase = AaMask(baseBox);
            float mLid = AaMask(lidBox);
            float mLatch = AaMask(latch);
            float a = Mathf.Max(mBase, Mathf.Max(mLid, mLatch));
            if (a <= 0f) return Color.clear;

            Color wood = mLid > mBase ? Palette.Hex("#9333EA") : Palette.Hex("#6B21A8");
            bool band = Mathf.Abs(nx) > 0.44f || Mathf.Abs(ny - 0.02f) < 0.055f;
            Color c = (mLatch > 0.4f || band) ? Palette.FeverGold : wood;
            c.a = a;
            return c;
        });

        /// <summary>Six-point frosty ice crystal icon for Cryo Melt mission headers.</summary>
        public static Sprite GetIceCrystalIcon() => BuildSdfIcon("ui_ice_crystal_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float d = SdSegment(p, new Vector2(0f, -0.68f), new Vector2(0f, 0.68f)) - 0.06f;
            d = Mathf.Min(d, SdSegment(p, new Vector2(-0.59f, -0.34f), new Vector2(0.59f, 0.34f)) - 0.06f);
            d = Mathf.Min(d, SdSegment(p, new Vector2(-0.59f, 0.34f), new Vector2(0.59f, -0.34f)) - 0.06f);
            d = Mathf.Min(d, Vector2.Distance(p, Vector2.zero) - 0.20f);
            float a = AaMask(d);
            if (a <= 0f) return Color.clear;
            Color c = Color.Lerp(Palette.IceBlue, Color.white, 0.35f + 0.3f * (1f - Vector2.Distance(p, Vector2.zero)));
            c.a = a;
            return c;
        });

        /// <summary>Theme-styled Stone Blocker obstacle sprite (unmergeable; cracks at 1 HP then shatters).</summary>
        public static Sprite GetStoneBlockerSprite(string themeId, int hp)
        {
            int clampedHp = Mathf.Clamp(hp, 1, 2);
            string key = $"stone_blocker_{themeId}_{clampedHp}";
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int size = 160;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[size * size];
            float half = (size - 1) * 0.5f;

            Color darkCol = themeId == "fruits"
                ? Palette.Hex("#240C03")
                : (themeId == "ocean" ? Palette.Hex("#052330") : Palette.Hex("#0B1120"));
            Color midCol = themeId == "fruits"
                ? Palette.Hex("#78350F")
                : (themeId == "ocean" ? Palette.Hex("#0E7490") : Palette.Hex("#334155"));
            Color lightCol = themeId == "fruits"
                ? Palette.Hex("#D97706")
                : (themeId == "ocean" ? Palette.Hex("#38BDF8") : Palette.Hex("#CBD5E1"));
            Color crackGlow = clampedHp == 1 ? Palette.FeverGold : Palette.Hex("#020617");

            Vector3 lDir = new Vector3(-0.52f, 0.58f, 0.62f).normalized;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / (half * 0.88f);
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / (half * 0.88f);
                    float ang = Mathf.Atan2(ny, nx);
                    float rockJitter = 0.055f * Mathf.Sin(ang * 5f + 0.7f) + 0.035f * Mathf.Cos(ang * 8f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny) - rockJitter;
                    float alpha = AaMask(r - 0.94f, 0.036f);
                    if (alpha <= 0f)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    float bump = Mathf.PerlinNoise(nx * 4.5f + 4.2f, ny * 4.5f + 1.9f) * 0.45f
                               + Mathf.PerlinNoise(nx * 10.2f + 1.1f, ny * 10.2f + 7.4f) * 0.25f;
                    float r2 = Mathf.Min(0.98f, nx * nx + ny * ny);
                    float nz = Mathf.Sqrt(Mathf.Clamp01(1f - r2 * 0.88f));
                    Vector3 n = new Vector3(nx + (bump - 0.35f) * 0.55f, ny + (bump - 0.35f) * 0.55f, nz).normalized;
                    float diff = Mathf.Clamp01(Vector3.Dot(n, lDir));
                    float fresnel = Mathf.Pow(1f - nz, 2.0f);
                    float pitA = Mathf.Clamp01((0.20f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.30f, 0.22f))) * 7f);
                    float pitB = Mathf.Clamp01((0.16f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.34f, -0.22f))) * 8f);
                    float pitC = Mathf.Clamp01((0.14f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.08f, -0.44f))) * 8f);
                    float shade = Mathf.Clamp01(diff * 0.78f + bump * 0.34f - pitA * 0.48f - pitB * 0.42f - pitC * 0.38f);

                    Color c = Color.Lerp(darkCol, midCol, Mathf.SmoothStep(0.08f, 0.60f, shade));
                    c = Color.Lerp(c, lightCol, Mathf.SmoothStep(0.58f, 0.98f, shade) * 0.85f + fresnel * 0.32f);

                    // Jagged rock fissure cracks
                    Vector2 p = new Vector2(nx, ny);
                    float jag1 = SdSegment(p, new Vector2(-0.56f, 0.38f), new Vector2(-0.18f, 0.14f));
                    float jag2 = SdSegment(p, new Vector2(-0.18f, 0.14f), new Vector2(0.06f, -0.06f));
                    float jag3 = SdSegment(p, new Vector2(0.06f, -0.06f), new Vector2(0.50f, -0.42f));
                    float jag4 = SdSegment(p, new Vector2(0.06f, -0.06f), new Vector2(0.28f, 0.44f));
                    float cDist = Mathf.Min(Mathf.Min(jag1, jag2), Mathf.Min(jag3, jag4));
                    float crackMask = clampedHp == 1
                        ? AaMask(cDist - 0.042f, 0.018f)
                        : AaMask(Mathf.Min(jag1, jag2) - 0.022f, 0.018f) * 0.75f;

                    float rimBevel = Mathf.SmoothStep(0.80f, 0.96f, r);
                    c = Color.Lerp(c, darkCol * 0.55f, rimBevel * 0.78f);
                    c = Color.Lerp(c, crackGlow, crackMask * 0.94f);
                    c.a = alpha;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size * 0.88f);
            Cache[key] = sp;
            return sp;
        }

        /// <summary>
        /// 9-sliced glassmorphic gradient panel sprite with subtle perimeter border and brighter top specular rim.
        /// </summary>
        public static Sprite GetGlassPanelSprite(
            string key, Color topColor, Color bottomColor, Color borderColor, Color specularTopColor, int radiusPx = 28)
        {
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int size = 128;
            int rClamp = Mathf.Clamp(radiusPx, 8, 58);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float innerHalf = half - rClamp - 1f;

            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1); // 0 = bottom, 1 = top
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half) - innerHalf;
                    float py = Mathf.Abs(y + 0.5f - half) - innerHalf;
                    float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) +
                                            Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                                 + Mathf.Min(Mathf.Max(px, py), 0f) - rClamp;

                    float outerAlpha = Mathf.Clamp01(0.75f - dist * 0.80f);
                    if (outerAlpha <= 0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    Color fill = Color.Lerp(bottomColor, topColor, ny);
                    // Soft inner top sheen band
                    float innerHighlight = Mathf.Clamp01((ny - 0.78f) / 0.22f) * 0.14f;
                    fill = Color.Lerp(fill, Color.white, innerHighlight);

                    // Crisp 1.8px anti-aliased rim outline, intensifying along top edge (specular lip)
                    float rimMask = Mathf.Clamp01((dist + 1.9f) / 1.3f);
                    Color activeRim = Color.Lerp(borderColor, specularTopColor, Mathf.SmoothStep(0.55f, 0.96f, ny));
                    Color c = Color.Lerp(fill, activeRim, rimMask * activeRim.a);
                    c.a = Mathf.Max(fill.a, rimMask * activeRim.a) * outerAlpha;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            int b = rClamp + 3;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            Cache[key] = sprite;
            return sprite;
        }

        /// <summary>Diagonal soft silk-light beam texture for CTA button sheen sweep animation.</summary>
        public static Sprite GetSheenStripSprite()
        {
            const string key = "ui_sheen_strip_soft";
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int w = 64, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1) - 0.5f;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1) - 0.5f;
                    float band = Mathf.Abs(nx * 0.88f - ny * 0.42f);
                    float t = Mathf.Clamp01(1f - band / 0.36f);
                    float a = Mathf.SmoothStep(0f, 1f, t) * 0.26f;
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
            Cache[key] = sp;
            return sp;
        }

        /// <summary>Ultra-thin crisp circular orbital guide ring sprite.</summary>
        public static Sprite GetThinOrbitRingSprite() => BuildSdfIcon("ui_thin_orbit_ring_128", 128, (nx, ny) =>
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float a = AaMask(Mathf.Abs(r - 0.94f) - 0.016f, 0.022f);
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Globe grid sphere icon for Cosmic Atlas navigation tab.</summary>
        public static Sprite GetGlobeGridIcon() => BuildSdfIcon("ui_globe_grid_128", 128, (nx, ny) =>
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float outer = AaMask(Mathf.Abs(r - 0.72f) - 0.065f);
            float mask = AaMask(r - 0.76f);
            float eq = AaMask(Mathf.Abs(ny) - 0.055f) * mask;
            float merid = AaMask(Mathf.Abs(nx) - 0.055f) * mask;
            float ovalR = Mathf.Sqrt((nx / 0.38f) * (nx / 0.38f) + (ny / 0.72f) * (ny / 0.72f));
            float meridArc = AaMask(Mathf.Abs(ovalR - 1f) - 0.14f, 0.06f) * mask;
            float a = Mathf.Max(outer, Mathf.Max(eq, Mathf.Max(merid, meridArc)));
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Crisp rounded checkmark icon for completed tiers & VIP perks.</summary>
        public static Sprite GetCheckIcon() => BuildSdfIcon("ui_check_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float s1 = SdSegment(p, new Vector2(-0.52f, -0.02f), new Vector2(-0.14f, -0.40f)) - 0.10f;
            float s2 = SdSegment(p, new Vector2(-0.14f, -0.40f), new Vector2(0.54f, 0.38f)) - 0.10f;
            float a = AaMask(Mathf.Min(s1, s2));
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Bold rounded '+' icon for Coin VIP shortcut pill.</summary>
        public static Sprite GetPlusIcon() => BuildSdfIcon("ui_plus_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float hBar = SdSegment(p, new Vector2(-0.52f, 0f), new Vector2(0.52f, 0f)) - 0.14f;
            float vBar = SdSegment(p, new Vector2(0f, -0.52f), new Vector2(0f, 0.52f)) - 0.14f;
            float a = AaMask(Mathf.Min(hBar, vBar));
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Crisp rounded Pause bars icon ('||').</summary>
        public static Sprite GetPauseIcon() => BuildSdfIcon("ui_pause_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float lBar = SdSegment(p, new Vector2(-0.30f, -0.48f), new Vector2(-0.30f, 0.48f)) - 0.15f;
            float rBar = SdSegment(p, new Vector2(0.30f, -0.48f), new Vector2(0.30f, 0.48f)) - 0.15f;
            float a = AaMask(Mathf.Min(lBar, rBar));
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        /// <summary>Crisp rounded Close cross icon ('✕').</summary>
        public static Sprite GetCloseIcon() => BuildSdfIcon("ui_close_128", 128, (nx, ny) =>
        {
            Vector2 p = new Vector2(nx, ny);
            float d1 = SdSegment(p, new Vector2(-0.44f, -0.44f), new Vector2(0.44f, 0.44f)) - 0.13f;
            float d2 = SdSegment(p, new Vector2(-0.44f, 0.44f), new Vector2(0.44f, -0.44f)) - 0.13f;
            float a = AaMask(Mathf.Min(d1, d2));
            return a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
        });

        private static Texture2D _dottedLineTex;

        /// <summary>Repeatable horizontal dashed/dotted gradient texture for DropController aim guide.</summary>
        public static Texture2D GetDottedLineTexture()
        {
            if (_dottedLineTex != null) return _dottedLineTex;

            const int w = 64;
            const int h = 8;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = Mathf.Abs((y - (h - 1) * 0.5f) / ((h - 1) * 0.5f));
                float vFade = Mathf.Clamp01((1f - ny) * 2.2f);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float dot = u < 0.42f ? Mathf.Sin(u / 0.42f * Mathf.PI) : 0f;
                    float a = Mathf.Clamp01(dot * vFade);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            _dottedLineTex = tex;
            return _dottedLineTex;
        }

        public static Sprite GetGlowSprite(Color _) => GetSoftGlowSprite();
        public static Sprite GetMapPinIcon() => GetMapIcon();
        public static Sprite GetGlobeIcon() => GetGlobeGridIcon();
        public static Sprite GetShieldCheckIcon() => GetCheckIcon();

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
