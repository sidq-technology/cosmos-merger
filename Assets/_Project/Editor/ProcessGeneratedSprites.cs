using System;
using System.Collections.Generic;
using System.IO;
using CosmosMerge.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class ProcessGeneratedSprites
{
    private const string ArtifactDir = @"C:\Users\busin\.gemini\antigravity\brain\4281c28d-5e7d-4e3b-8f3b-6220375d5ebc";
    private const string OutDir = "Assets/_Project/Resources/Cosmic";

    public static void BuildAllCosmicArt()
    {
        EnsureFolder("Assets/_Project");
        EnsureFolder("Assets/_Project/Resources");
        EnsureFolder(OutDir);

        // 1. Copy & prepare App Icon + Theme Backdrops + Starburst VFX
        ProcessOpaqueJpg("app_icon_1795890338254.jpg", $"{OutDir}/CosmosAppIcon.png", 512, 512, TextureImporterType.Default);
        ProcessOpaqueJpg("space_backdrop_1795890344685.jpg", $"{OutDir}/SpaceBackdrop.png", 720, 1280, TextureImporterType.Sprite, 100f);
        string fruitsBgSrc = FindLatestArtifact("fruits_backdrop_");
        if (!string.IsNullOrEmpty(fruitsBgSrc))
            ProcessOpaquePath(fruitsBgSrc, $"{OutDir}/FruitsBackdrop.png", 720, 1280);
        string oceanBgSrc = FindLatestArtifact("ocean_backdrop_");
        if (!string.IsNullOrEmpty(oceanBgSrc))
            ProcessOpaquePath(oceanBgSrc, $"{OutDir}/OceanBackdrop.png", 720, 1280);
        ProcessStarburstJpg("starburst_vfx_1795890345543.jpg", $"{OutDir}/StarburstVfx.png", 512);

        // 2. Process AI-generated planet JPGs (tiers 0..10) with smooth alpha-feathered edge matting
        var planetJpgs = new (int tier, string prefix, bool circularCrop, bool emissiveGlow)[]
        {
            (0, "planet_0_asteroid_", true, false),
            (1, "planet_1_moon_", true, false),
            (2, "planet_2_mercury_", true, false),
            (3, "planet_3_mars_", true, false),
            (4, "planet_4_venus_", true, false),
            (5, "planet_5_earth_", true, false),
            (6, "planet_6_neptune_", true, false),
            (7, "planet_7_uranus_", false, false), // keep tilted rings smooth without dark fringe
            (8, "planet_8_saturn_", false, false), // keep tilted rings smooth without dark fringe
            (9, "planet_9_jupiter_", true, false),
            (10, "planet_10_sun_", false, true)    // keep fiery corona flares smooth
        };

        var planetPaths = new string[11];
        foreach (var entry in planetJpgs)
        {
            string src = FindLatestArtifact(entry.prefix);
            string dst = $"{OutDir}/planet_{entry.tier}.png";
            if (!string.IsNullOrEmpty(src))
            {
                ProcessPlanetJpg(src, dst, 512, entry.circularCrop, entry.emissiveGlow);
                planetPaths[entry.tier] = dst;
            }
        }

        // Fallback procedural bake only if AI planet art was not found
        if (string.IsNullOrEmpty(planetPaths[9]))
        {
            BakeJupiterPng($"{OutDir}/planet_9.png", 512);
            planetPaths[9] = $"{OutDir}/planet_9.png";
        }
        if (string.IsNullOrEmpty(planetPaths[10]))
        {
            BakeSunPng($"{OutDir}/planet_10.png", 512);
            planetPaths[10] = $"{OutDir}/planet_10.png";
        }

        // 4. Bake Neon Aurora Jar Frame & 4 Cosmic Power-Up Icons
        BakeNeonJarFrame($"{OutDir}/NeonJarFrame.png", 512, 640);
        BakePowerIconBlackHole($"{OutDir}/Power_BlackHole.png", 256);
        BakePowerIconMeteor($"{OutDir}/Power_Meteor.png", 256);
        BakePowerIconShake($"{OutDir}/Power_Shake.png", 256);
        BakePowerIconUpgrade($"{OutDir}/Power_Upgrade.png", 256);

        // 5. Bake 3D high-gloss Fruit & Ocean PNGs so Worlds 2 & 3 look crisp & tactile
        BakeGlossyFruits($"{OutDir}/Fruits");
        BakeOceanOrbs($"{OutDir}/Ocean");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Configure Sprite importers
        ConfigureSprite($"{OutDir}/SpaceBackdrop.png", 100f);
        if (File.Exists($"{OutDir}/FruitsBackdrop.png")) ConfigureSprite($"{OutDir}/FruitsBackdrop.png", 100f);
        if (File.Exists($"{OutDir}/OceanBackdrop.png")) ConfigureSprite($"{OutDir}/OceanBackdrop.png", 100f);
        ConfigureSprite($"{OutDir}/StarburstVfx.png", 256f);
        ConfigureSprite($"{OutDir}/NeonJarFrame.png", 100f, new Vector4(48, 48, 48, 48));
        ConfigureSprite($"{OutDir}/Power_BlackHole.png", 256f);
        ConfigureSprite($"{OutDir}/Power_Meteor.png", 256f);
        ConfigureSprite($"{OutDir}/Power_Shake.png", 256f);
        ConfigureSprite($"{OutDir}/Power_Upgrade.png", 256f);

        for (int i = 0; i < planetPaths.Length; i++)
        {
            if (!string.IsNullOrEmpty(planetPaths[i]))
                ConfigureSprite(planetPaths[i], 512f); // 1 unit diameter at scale (diameter, diameter, 1)
        }

        // Assign App Icon for Android
        var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{OutDir}/CosmosAppIcon.png");
        if (iconTex != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { iconTex, iconTex, iconTex, iconTex, iconTex, iconTex }, IconKind.Any);
        }

        // Wire custom sprites into PlanetsTheme.asset, FruitsTheme.asset & OceanTheme.asset
        WireThemeSprites("Assets/_Project/Data/PlanetsTheme.asset", i => planetPaths[i]);
        WireThemeSprites("Assets/_Project/Data/FruitsTheme.asset", i => $"{OutDir}/Fruits/fruit_{i}.png");
        WireThemeSprites("Assets/_Project/Data/OceanTheme.asset", i => $"{OutDir}/Ocean/ocean_{i}.png");

        AssetDatabase.SaveAssets();
        OptimizeAndroidBuildSettings();
        Debug.Log("[ProcessGeneratedSprites] All cosmic & fruit textures processed and Android build optimization applied.");
    }

    public static void OptimizeAndroidBuildSettings()
    {
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Master);
        PlayerSettings.mipStripping = true;
        PlayerSettings.stripUnusedMeshComponents = true;
        PlayerSettings.stripEngineCode = true;
        AssetDatabase.SaveAssets();
    }

    private static void WireThemeSprites(string themePath, Func<int, string> spritePathFn)
    {
        var theme = AssetDatabase.LoadAssetAtPath<ThemeConfig>(themePath);
        if (theme == null || theme.tiers == null) return;
        for (int i = 0; i < theme.tiers.Count; i++)
        {
            string p = spritePathFn(i);
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (sp != null)
                theme.tiers[i].customSprite = sp;
        }
        EditorUtility.SetDirty(theme);
    }

    private static string FindLatestArtifact(string prefix)
    {
        if (!Directory.Exists(ArtifactDir)) return null;
        var files = Directory.GetFiles(ArtifactDir, prefix + "*.jpg");
        if (files.Length == 0) return null;
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        return files[files.Length - 1];
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        if (slash > 0)
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

    private static void ConfigureSprite(string assetPath, float ppu, Vector4? border = null)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Compressed;
        if (border.HasValue)
            importer.spriteBorder = border.Value;

        var androidSettings = new TextureImporterPlatformSettings
        {
            name = "Android",
            overridden = true,
            maxTextureSize = assetPath.IndexOf("Backdrop", StringComparison.OrdinalIgnoreCase) >= 0 ? 1024 : 512,
            format = TextureImporterFormat.ASTC_6x6,
            compressionQuality = 50,
            textureCompression = TextureImporterCompression.Compressed
        };
        importer.SetPlatformTextureSettings(androidSettings);
        importer.SaveAndReimport();
    }

    private static Texture2D LoadJpgTexture(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(bytes, false);
        return tex;
    }

    private static void ProcessOpaqueJpg(string fileName, string outPath, int w, int h, TextureImporterType importType, float ppu = 100f)
    {
        string full = Path.Combine(ArtifactDir, fileName);
        if (!File.Exists(full)) return;
        ProcessOpaquePath(full, outPath, w, h);
    }

    private static void ProcessOpaquePath(string fullPath, string outPath, int w, int h)
    {
        if (!File.Exists(fullPath)) return;
        var src = LoadJpgTexture(fullPath);
        var dst = ResizeBilinear(src, w, h, opaque: true);
        File.WriteAllBytes(outPath, dst.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(src);
        UnityEngine.Object.DestroyImmediate(dst);
    }

    private static void ProcessStarburstJpg(string fileName, string outPath, int size)
    {
        string full = Path.Combine(ArtifactDir, fileName);
        if (!File.Exists(full)) return;
        var src = LoadJpgTexture(full);
        var scaled = ResizeBilinear(src, size, size, opaque: false);
        var px = scaled.GetPixels();
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int idx = y * size + x;
                Color c = px[idx];
                float lum = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                float radialMask = Mathf.Clamp01((0.98f - d) * 3.5f);
                float a = Mathf.SmoothStep(0.05f, 0.35f, lum) * radialMask;
                if (a > 0.005f)
                {
                    float invA = 1f / Mathf.Max(0.25f, a);
                    c.r = Mathf.Clamp01(c.r * invA);
                    c.g = Mathf.Clamp01(c.g * invA);
                    c.b = Mathf.Clamp01(c.b * invA);
                }
                c.a = a;
                px[idx] = c;
            }
        }
        scaled.SetPixels(px);
        scaled.Apply();
        File.WriteAllBytes(outPath, scaled.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(src);
        UnityEngine.Object.DestroyImmediate(scaled);
    }

    private static void ProcessPlanetJpg(string fullPath, string outPath, int outSize, bool forceCircularCrop, bool emissiveGlow = false)
    {
        var src = LoadJpgTexture(fullPath);
        int w = src.width;
        int h = src.height;
        Color[] px = src.GetPixels();

        if (emissiveGlow)
        {
            // Emissive solar/corona art: preserve fiery interior contrast while feathering outer black halo
            int minX = w, maxX = -1, minY = h, maxY = -1;
            float cxCenter = (w - 1) * 0.5f;
            float cyCenter = (h - 1) * 0.5f;
            float maxRad = Mathf.Min(w, h) * 0.48f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    Color c = px[idx];
                    float lum = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cxCenter, cyCenter)) / maxRad;
                    if (dist <= 0.72f)
                    {
                        c.a = 1f;
                    }
                    else
                    {
                        float edgeFade = Mathf.Clamp01((1f - dist) * 3.5f);
                        float a = Mathf.SmoothStep(0.03f, 0.24f, lum) * edgeFade;
                        c.a = a;
                    }
                    px[idx] = c;
                    if (c.a > 0.14f)
                    {
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
                }
            }
            WriteCroppedPlanet(px, w, h, outSize, minX, maxX, minY, maxY, false, outPath, src);
            return;
        }

        // 1. BFS Flood-fill exterior pure-black background from all 4 edges
        bool[] isBg = new bool[w * h];
        var queue = new Queue<int>(w * 4);
        float bgThreshold = forceCircularCrop ? 0.15f : 0.095f;

        bool IsDarkBgColor(Color c)
        {
            float maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            float minC = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            float sat = maxC > 0.001f ? (maxC - minC) / maxC : 0f;
            return maxC <= bgThreshold && (maxC <= 0.075f || sat <= 0.22f);
        }

        void TrySeed(int x, int y)
        {
            int idx = y * w + x;
            if (isBg[idx]) return;
            if (IsDarkBgColor(px[idx]))
            {
                isBg[idx] = true;
                queue.Enqueue(idx);
            }
        }

        for (int x = 0; x < w; x++) { TrySeed(x, 0); TrySeed(x, h - 1); }
        for (int y = 0; y < h; y++) { TrySeed(0, y); TrySeed(w - 1, y); }

        // Seed only deep-black interior ring pockets (away from planet shadow limb)
        if (!forceCircularCrop)
        {
            float cxImg = (w - 1) * 0.5f;
            float cyImg = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float radial = Vector2.Distance(new Vector2(x, y), new Vector2(cxImg, cyImg)) / (w * 0.5f);
                    // Only erase pure-black void outside inner planet disk radius (~0.30 of width)
                    if (radial > 0.34f)
                    {
                        float maxC = Mathf.Max(px[y * w + x].r, Mathf.Max(px[y * w + x].g, px[y * w + x].b));
                        if (maxC < 0.045f)
                            TrySeed(x, y);
                    }
                }
            }
        }

        while (queue.Count > 0)
        {
            int cur = queue.Dequeue();
            int cx = cur % w;
            int cy = cur / w;

            if (cx > 0) CheckNeighbor(cx - 1, cy);
            if (cx + 1 < w) CheckNeighbor(cx + 1, cy);
            if (cy > 0) CheckNeighbor(cx, cy - 1);
            if (cy + 1 < h) CheckNeighbor(cx, cy + 1);
        }

        void CheckNeighbor(int nx, int ny)
        {
            int nIdx = ny * w + nx;
            if (isBg[nIdx]) return;
            if (IsDarkBgColor(px[nIdx]))
            {
                isBg[nIdx] = true;
                queue.Enqueue(nIdx);
            }
        }

        // 2. Smooth anti-aliased boundary feathering preserving planet dark crescent limbs intact
        int minXr = w, maxXr = -1, minYr = h, maxYr = -1;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int idx = y * w + x;
                Color c = px[idx];
                if (isBg[idx])
                {
                    // For spherical planets, detect bounding box first from lit side while preserving dark limb inside disc
                    px[idx] = forceCircularCrop ? c : Color.clear;
                    continue;
                }

                float lum = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                bool nearBg = (x > 0 && isBg[idx - 1]) || (x + 1 < w && isBg[idx + 1]) ||
                              (y > 0 && isBg[idx - w]) || (y + 1 < h && isBg[idx + w]);

                c.a = (!forceCircularCrop && nearBg) ? Mathf.Clamp01((lum - 0.02f) * 4.0f) : 1f;
                px[idx] = c;
                if (c.a > 0.18f)
                {
                    if (x < minXr) minXr = x;
                    if (x > maxXr) maxXr = x;
                    if (y < minYr) minYr = y;
                    if (y > maxYr) maxYr = y;
                }
            }
        }

        // For circular planets with a dark night limb (e.g. Jupiter), reconstruct symmetric circle crop from lit arc & center
        if (forceCircularCrop && maxXr > minXr && maxYr > minYr)
        {
            float cxImg = (w - 1) * 0.5f;
            float cyImg = (h - 1) * 0.5f;
            float maxRadFromCenter = Mathf.Max(
                Mathf.Max(Mathf.Abs(cxImg - minXr), Mathf.Abs(maxXr - cxImg)),
                Mathf.Max(Mathf.Abs(cyImg - minYr), Mathf.Abs(maxYr - cyImg)));
            minXr = Mathf.Max(0, Mathf.FloorToInt(cxImg - maxRadFromCenter));
            maxXr = Mathf.Min(w - 1, Mathf.CeilToInt(cxImg + maxRadFromCenter));
            minYr = Mathf.Max(0, Mathf.FloorToInt(cyImg - maxRadFromCenter));
            maxYr = Mathf.Min(h - 1, Mathf.CeilToInt(cyImg + maxRadFromCenter));
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cxImg, cyImg));
                    if (d <= maxRadFromCenter * 1.02f)
                        px[idx].a = 1f;
                    else
                        px[idx] = Color.clear;
                }
            }
        }

        WriteCroppedPlanet(px, w, h, outSize, minXr, maxXr, minYr, maxYr, forceCircularCrop, outPath, src);
    }

    private static void WriteCroppedPlanet(Color[] px, int w, int h, int outSize, int minX, int maxX, int minY, int maxY, bool forceCircularCrop, string outPath, Texture2D src)
    {
        var rgbaSrc = new Texture2D(w, h, TextureFormat.RGBA32, false);
        rgbaSrc.SetPixels(px);
        rgbaSrc.Apply();

        if (maxX <= minX || maxY <= minY)
        {
            minX = 0; maxX = w - 1; minY = 0; maxY = h - 1;
        }

        int bw = maxX - minX + 1;
        int bh = maxY - minY + 1;
        int box = Mathf.Max(bw, bh);
        int pad = Mathf.RoundToInt(box * 0.02f);
        int cropSize = box + pad * 2;
        float centerX = (minX + maxX) * 0.5f;
        float centerY = (minY + maxY) * 0.5f;

        var dst = new Texture2D(outSize, outSize, TextureFormat.RGBA32, false);
        var outPx = new Color[outSize * outSize];
        float halfOut = (outSize - 1) * 0.5f;

        for (int y = 0; y < outSize; y++)
        {
            for (int x = 0; x < outSize; x++)
            {
                float u = (centerX + ((x - halfOut) / outSize) * cropSize) / (w - 1);
                float v = (centerY + ((y - halfOut) / outSize) * cropSize) / (h - 1);
                Color col = (u >= 0f && u <= 1f && v >= 0f && v <= 1f)
                    ? rgbaSrc.GetPixelBilinear(u, v)
                    : Color.clear;

                if (forceCircularCrop)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(halfOut, halfOut));
                    float mask = Mathf.Clamp01((halfOut * 0.985f - dist) * 0.72f);
                    col.a *= mask;
                }

                outPx[y * outSize + x] = col;
            }
        }

        dst.SetPixels(outPx);
        dst.Apply();
        File.WriteAllBytes(outPath, dst.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(src);
        UnityEngine.Object.DestroyImmediate(rgbaSrc);
        UnityEngine.Object.DestroyImmediate(dst);
    }

    private static Texture2D ResizeBilinear(Texture2D src, int w, int h, bool opaque)
    {
        var dst = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                Color c = src.GetPixelBilinear(u, v);
                if (opaque) c.a = 1f;
                px[y * w + x] = c;
            }
        }
        dst.SetPixels(px);
        dst.Apply();
        return dst;
    }

    private static float Fbm(float x, float y, int octaves = 4)
    {
        float value = 0f;
        float amp = 0.5f;
        float freq = 1f;
        for (int i = 0; i < octaves; i++)
        {
            value += Mathf.PerlinNoise(x * freq, y * freq) * amp;
            freq *= 2.05f;
            amp *= 0.5f;
        }
        return value;
    }

    private static void BakeJupiterPng(string outPath, int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float rad = size * 0.46f;
        Vector3 lightDir = new Vector3(-0.48f, 0.52f, 0.71f).normalized;

        Color bandCream = new Color(0.95f, 0.87f, 0.74f);
        Color bandOchre = new Color(0.84f, 0.54f, 0.36f);
        Color bandRust = new Color(0.66f, 0.31f, 0.20f);
        Color spotRed = new Color(0.82f, 0.24f, 0.16f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / rad;
                float dy = (y - half) / rad;
                float r2 = dx * dx + dy * dy;
                if (r2 > 1.09f) { px[y * size + x] = Color.clear; continue; }

                float dist = Mathf.Sqrt(r2);
                if (dist > 1f)
                {
                    float glow = Mathf.Clamp01(1f - (dist - 1f) / 0.08f);
                    px[y * size + x] = new Color(1f, 0.72f, 0.42f, glow * glow * 0.35f);
                    continue;
                }

                float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - r2));
                Vector3 n = new Vector3(dx, dy, nz);

                // Spherical longitude/latitude distortion + FBM turbulence
                float turb = Fbm(dx * 3.5f + 12.4f, dy * 6.5f + 4.2f, 4) - 0.5f;
                float lat = dy + turb * 0.14f;
                float b = Mathf.Sin(lat * 16f + Fbm(dx * 5f, dy * 5f, 3) * 2.2f) * 0.5f + 0.5f;
                Color surf = b < 0.45f
                    ? Color.Lerp(bandRust, bandOchre, b / 0.45f)
                    : Color.Lerp(bandOchre, bandCream, (b - 0.45f) / 0.55f);

                // Great Red Spot
                float spotDx = (dx - 0.26f) / 0.22f;
                float spotDy = (dy + 0.20f) / 0.13f;
                float spotR = Mathf.Sqrt(spotDx * spotDx + spotDy * spotDy);
                if (spotR < 1f)
                {
                    float swirl = Mathf.SmoothStep(1f, 0.2f, spotR);
                    surf = Color.Lerp(surf, spotRed, swirl * 0.85f);
                }

                float diff = Mathf.Clamp01(Vector3.Dot(n, lightDir));
                float fresnel = Mathf.Pow(1f - nz, 2.5f);
                Color lit = surf * (0.30f + 0.78f * diff) + new Color(1f, 0.86f, 0.65f) * fresnel * 0.35f;
                lit.a = Mathf.Clamp01((1f - dist) * 40f);
                px[y * size + x] = lit;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void BakeSunPng(string outPath, int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float coreRad = size * 0.40f;

        Color whiteHot = new Color(1.00f, 0.98f, 0.84f);
        Color solarGold = new Color(1.00f, 0.72f, 0.14f);
        Color plasmaOrange = new Color(0.95f, 0.32f, 0.05f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / coreRad;
                float dy = (y - half) / coreRad;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);

                if (dist <= 1f)
                {
                    float z = Mathf.Sqrt(Mathf.Max(0f, 1f - dist * dist));
                    float plasma = Fbm(dx * 4.5f + 3.1f, dy * 4.5f + 7.9f, 4);
                    Color c = Color.Lerp(plasmaOrange, solarGold, plasma);
                    c = Color.Lerp(c, whiteHot, Mathf.Pow(z, 1.3f) * 0.72f);
                    // Hot limb flare rim
                    float limb = Mathf.Pow(1f - z, 3f);
                    c = Color.Lerp(c, whiteHot, limb * 0.4f);
                    c.a = 1f;
                    px[y * size + x] = c;
                }
                else if (dist < 1.24f)
                {
                    float rays = 0.65f + 0.35f * Mathf.Sin(angle * 11f + Fbm(Mathf.Cos(angle) * 2f, Mathf.Sin(angle) * 2f, 2) * 3f);
                    float t = 1f - (dist - 1f) / 0.24f;
                    float glow = Mathf.Pow(Mathf.Clamp01(t), 1.8f) * rays;
                    Color c = Color.Lerp(plasmaOrange, solarGold, glow);
                    c.a = Mathf.Clamp01(glow * 0.92f);
                    px[y * size + x] = c;
                }
                else
                {
                    px[y * size + x] = Color.clear;
                }
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void BakeNeonJarFrame(string outPath, int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        const float corner = 38f;
        float halfW = w * 0.5f;
        float halfH = h * 0.5f;
        float innerW = halfW - corner - 14f;
        float innerH = halfH - corner - 14f;

        Color cyan = Palette.Hex("#38BDF8");
        Color magenta = Palette.Hex("#E879F9");
        Color deepGlass = new Color(0.05f, 0.04f, 0.14f, 0.36f);

        for (int y = 0; y < h; y++)
        {
            float vNorm = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float uNorm = x / (float)(w - 1);
                float qx = Mathf.Abs(x + 0.5f - halfW) - innerW;
                float qy = Mathf.Abs(y + 0.5f - halfH) - innerH;
                float sdf = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) +
                                       Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                            + Mathf.Min(Mathf.Max(qx, qy), 0f) - corner;

                Color neon = Color.Lerp(cyan, magenta, Mathf.SmoothStep(0.12f, 0.88f, vNorm));
                if (sdf <= -3f)
                {
                    float innerEdge = Mathf.Exp((sdf + 3f) * 0.14f);
                    // Subtle top-left curved glass specular streak for depth
                    float glassStreak = Mathf.Exp(-Mathf.Pow((uNorm - 0.18f) * 9f, 2f)) * Mathf.SmoothStep(0.25f, 0.85f, vNorm) * 0.10f;
                    Color c = Color.Lerp(deepGlass, neon, innerEdge * 0.32f) + Color.white * glassStreak;
                    c.a = Mathf.Clamp01(deepGlass.a + innerEdge * 0.28f + glassStreak);
                    px[y * w + x] = c;
                }
                else
                {
                    // Sleeker thinner high-intensity aurora line
                    float ring = Mathf.Exp(-Mathf.Abs(sdf) * 0.36f);
                    float brightLine = Mathf.Clamp01(1f - Mathf.Abs(sdf) * 0.42f);
                    Color c = Color.Lerp(neon, Color.white, brightLine * 0.65f);
                    c.a = Mathf.Clamp01(Mathf.Max(ring * 0.92f, brightLine));
                    px[y * w + x] = c;
                }
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void BakePowerIconBlackHole(string outPath, int size)
    {
        BakeProceduralIcon(outPath, size, (nx, ny) =>
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float a = Mathf.Atan2(ny, nx);
            float spiral = Mathf.Sin(a * 3f + r * 11f) * 0.5f + 0.5f;
            float ring = Mathf.Exp(-Mathf.Abs(r - 0.48f) * 10f);
            float outerRing = Mathf.Exp(-Mathf.Abs(r - 0.68f) * 14f) * (0.5f + 0.5f * spiral);
            float halo = Mathf.Exp(-Mathf.Max(0f, r - 0.25f) * 3.2f) * (0.55f + 0.45f * spiral);
            Color c = Color.Lerp(Palette.Hex("#C084FC"), Palette.Hex("#38BDF8"), spiral * 0.85f);
            c = Color.Lerp(c, Color.white, ring * 0.65f);
            if (r < 0.27f)
            {
                float horizon = Mathf.SmoothStep(0.21f, 0.27f, r);
                c = Color.Lerp(new Color(0.02f, 0.01f, 0.06f, 1f), Palette.Hex("#9333EA"), horizon);
            }
            float edgeFade = 1f - Mathf.SmoothStep(0.78f, 0.98f, r);
            c.a = r < 0.27f ? 1f : Mathf.Clamp01((ring * 1.2f + outerRing * 0.9f + halo * 0.85f) * edgeFade);
            return c;
        });
    }

    private static void BakePowerIconMeteor(string outPath, int size)
    {
        BakeProceduralIcon(outPath, size, (nx, ny) =>
        {
            // Seamless capsule-tapered comet trail + fiery boulder head
            Vector2 p = new Vector2(nx, ny);
            Vector2 head = new Vector2(-0.28f, -0.28f);
            Vector2 tailTip = new Vector2(0.62f, 0.62f);
            Vector2 pa = p - head;
            Vector2 ba = tailTip - head;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            float distToAxis = (pa - ba * h).magnitude;
            float coneRad = Mathf.Lerp(0.30f, 0.04f, h);
            float flameA = Mathf.Exp(-Mathf.Max(0f, distToAxis - coneRad) * 9.5f) * (1f - h * 0.85f);

            float headDist = Vector2.Distance(p, head);
            float coreA = Mathf.Clamp01((0.30f - headDist) * 16f);

            Color rock = Color.Lerp(Palette.Hex("#F97316"), new Color(1f, 0.95f, 0.74f), Mathf.Clamp01((0.24f - headDist) * 4.5f));
            Color flame = Color.Lerp(Palette.Hex("#EA580C"), Palette.FeverGold, Mathf.Clamp01(1f - distToAxis * 3.2f - h * 0.35f));
            Color c = Color.Lerp(flame, rock, coreA);
            c.a = Mathf.Clamp01(Mathf.Max(coreA, flameA));
            return c;
        });
    }

    private static void BakePowerIconShake(string outPath, int size)
    {
        BakeProceduralIcon(outPath, size, (nx, ny) =>
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float w1 = Mathf.Exp(-Mathf.Abs(r - 0.32f) * 16f);
            float w2 = Mathf.Exp(-Mathf.Abs(r - 0.56f) * 15f);
            float w3 = Mathf.Exp(-Mathf.Abs(r - 0.78f) * 14f);
            float waves = Mathf.Max(w1, Mathf.Max(w2 * 0.92f, w3 * 0.82f));
            float centerDot = Mathf.Clamp01((0.18f - r) * 20f);
            Color c = Color.Lerp(Palette.Hex("#06B6D4"), Color.white, Mathf.Clamp01(centerDot * 0.75f + waves * 0.45f));
            c.a = Mathf.Clamp01(Mathf.Max(waves, centerDot));
            return c;
        });
    }

    private static void BakePowerIconUpgrade(string outPath, int size)
    {
        BakeProceduralIcon(outPath, size, (nx, ny) =>
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            // Vivid upward-arrow chevron + radiant magenta/gold starburst + outer ring
            float shaft = (ny >= -0.50f && ny <= 0.22f && Mathf.Abs(nx) < 0.13f) ? 1f : 0f;
            float tipW = Mathf.Lerp(0.46f, 0f, Mathf.Clamp01((ny - 0.08f) / 0.52f));
            float head = (ny >= 0.08f && ny <= 0.60f && Mathf.Abs(nx) < tipW) ? 1f : 0f;
            float arrow = Mathf.Max(shaft, head);
            float ring = Mathf.Exp(-Mathf.Abs(r - 0.74f) * 13f);
            float star = (Mathf.Exp(-(Mathf.Abs(nx - 0.44f) * 10f + Mathf.Abs(ny - 0.44f) * 3f)) +
                          Mathf.Exp(-(Mathf.Abs(ny - 0.44f) * 10f + Mathf.Abs(nx - 0.44f) * 3f))) * 0.9f;
            Color arrowCol = Color.Lerp(Palette.NeonMagenta, Palette.FeverGold, Mathf.Clamp01(ny * 0.6f + 0.55f));
            Color c = Color.Lerp(arrowCol, Color.white, star * 0.8f);
            c.a = Mathf.Clamp01(Mathf.Max(arrow, Mathf.Max(ring * 0.85f, star)));
            return c;
        });
    }

    private static void BakeProceduralIcon(string outPath, int size, Func<float, float, Color> eval)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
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
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    private static void BakeGlossyFruits(string dir)
    {
        var theme = GameManager.CreateFruitsThemeRuntime();
        BakeRuntimeThemeSprites(dir, "fruit", theme, t => SpriteFactory.BuildGlossyFruitSpriteHighRes(t, 256));
    }

    private static void BakeOceanOrbs(string dir)
    {
        var theme = GameManager.CreateOceanThemeRuntime();
        BakeRuntimeThemeSprites(dir, "ocean", theme, t => SpriteFactory.BuildPbrOceanOrbSpriteHighRes(t, 256));
    }

    private static void BakeRuntimeThemeSprites(string dir, string prefix, ThemeConfig theme, Func<MergeTierData, Sprite> build)
    {
        EnsureFolder(dir);
        for (int i = 0; i < theme.tiers.Count; i++)
        {
            string path = $"{dir}/{prefix}_{i}.png";
            var sp = build(theme.tiers[i]);
            File.WriteAllBytes(path, sp.texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sp.texture);
            UnityEngine.Object.DestroyImmediate(sp);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        for (int i = 0; i < theme.tiers.Count; i++)
            ConfigureSprite($"{dir}/{prefix}_{i}.png", 256f);
        UnityEngine.Object.DestroyImmediate(theme);
    }
}
