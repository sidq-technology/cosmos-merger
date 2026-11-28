using System;
using System.Collections.Generic;
using UnityEngine;

namespace CosmosMerge.Core
{
    public enum DecorationType
    {
        None,
        Cratered,
        PlanetRing,
        SunRays,
        LeafStem,
        SeedSpecks,
        OceanCaustics
    }

    [Serializable]
    public class MergeTierData
    {
        public int tierIndex;
        public string displayName;
        public float radius = 0.25f;
        public int scoreValue = 2;
        public Color primaryColor;
        public Color accentColor;
        public DecorationType decoration = DecorationType.None;
        [TextArea(1, 2)]
        public string funFact;
        public Sprite customSprite;
    }

    /// <summary>
    /// Data-driven theme definition allowing one physics engine to run Space Planets,
    /// Cute Fruits, and future EdTech packs.
    /// </summary>
    [CreateAssetMenu(fileName = "ThemeConfig", menuName = "CosmosMerge/ThemeConfig")]
    public class ThemeConfig : ScriptableObject
    {
        public string themeId;
        public string themeTitle;
        public string subtitle;
        public bool unlockedByDefault;
        public Color backgroundColor;
        public Color jarTintColor;
        public Color trimColor;
        public List<MergeTierData> tiers = new List<MergeTierData>();

        public MergeTierData GetTier(int index)
        {
            if (tiers == null || tiers.Count == 0) return null;
            int clamped = Mathf.Clamp(index, 0, tiers.Count - 1);
            return tiers[clamped];
        }

        public int MaxTierIndex => tiers != null ? tiers.Count - 1 : 0;
    }
}
