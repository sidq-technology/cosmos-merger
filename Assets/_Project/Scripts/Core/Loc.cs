using System.Collections.Generic;

namespace CosmosMerge.Core
{
    /// <summary>
    /// Lightweight centralized localization & external legal links catalog.
    /// Keeps all user-facing copy out of hardcoded scatter across UI builders.
    /// </summary>
    public static class Loc
    {
        public const string PrivacyPolicyUrl = "https://sidq-technology.github.io/cosmos-merger/privacy";
        public const string TermsOfServiceUrl = "https://sidq-technology.github.io/cosmos-merger/terms";
        public const string SupportUrl = "https://github.com/sidq-technology/cosmos-merger/issues";

        public static string CurrentLanguage { get; private set; } = "en";

        private static readonly Dictionary<string, string> EnStrings = new Dictionary<string, string>
        {
            // Navigation & Home
            ["home.daily"] = "DAILY",
            ["home.chest"] = "CHEST",
            ["home.settings"] = "SETTINGS",
            ["home.evolve_header"] = "MERGE TO EVOLVE",
            ["home.nav_levels"] = "LEVELS",
            ["home.nav_atlas"] = "ATLAS",
            ["home.nav_ranks"] = "RANKS",
            ["home.nav_vip"] = "VIP",
            ["home.endless"] = "ENDLESS MODE",
            ["home.play_level"] = "PLAY LEVEL {0}",
            ["home.done"] = "DONE",

            // Map & Modals
            ["map.title"] = "ADVENTURE MAP",
            ["map.subtitle"] = "30 CAMPAIGN LEVELS  •  3 WORLDS",
            ["map.scroll_cue"] = "▼  SCROLL FOR ALL 30 LEVELS & ENDLESS  ▼",
            ["map.current"] = "CURRENT",
            ["map.play"] = "PLAY",
            ["map.relaxed"] = "RELAXED",

            // Settings & Pause
            ["pause.title"] = "PAUSED",
            ["pause.sub"] = "AUDIO, ACCESSIBILITY & WORLDS",
            ["settings.title"] = "SETTINGS",
            ["settings.sub"] = "AUDIO, ACCESSIBILITY & WORLDS",
            ["settings.music"] = "MUSIC",
            ["settings.track"] = "TRACK",
            ["settings.sfx"] = "SOUND FX",
            ["settings.haptics"] = "HAPTICS",
            ["settings.reduced_motion"] = "REDUCED MOTION",
            ["settings.tier_labels"] = "TIER NUMBERS",
            ["settings.large_text"] = "LARGE TEXT",
            ["settings.worlds"] = "LIVING WORLD THEME",
            ["settings.continue"] = "CONTINUE",
            ["settings.done"] = "DONE",
            ["settings.go_vip"] = "GO VIP",
            ["settings.restore"] = "RESTORE",
            ["settings.support"] = "SUPPORT",
            ["settings.retry"] = "RETRY",
            ["settings.home"] = "HOME",
            ["settings.how_to_play"] = "HOW TO PLAY",
            ["settings.privacy_terms"] = "PRIVACY & TERMS",
            ["settings.reset_data"] = "RESET DATA",
            ["settings.reset_arm"] = "CONFIRM RESET?",
            ["settings.reset_done"] = "DATA CLEARED",

            // Legal & Consent
            ["consent.title"] = "PRIVACY & AGE GATE",
            ["consent.subtitle"] = "WELCOME TO COSMOS MERGE",
            ["consent.age_toggle"] = "I confirm I am 13+ years old and agree to the Privacy Policy & Terms",
            ["consent.privacy_btn"] = "PRIVACY POLICY",
            ["consent.terms_btn"] = "TERMS OF USE",
            ["consent.accept"] = "ACCEPT & CONTINUE",
            ["consent.decline"] = "DECLINE & EXIT",

            // Gameplay HUD
            ["hud.fever"] = "2X FEVER!",
            ["hud.relaxed"] = "RELAXED",
            ["hud.drops"] = "{0} DROPS",
            ["hud.melt_ice"] = "Melt Ice {0}/{1}",
            ["hud.power.clear"] = "CLEAR",
            ["hud.power.meteor"] = "METEOR",
            ["hud.power.shake"] = "SHAKE",
            ["hud.power.upgrade"] = "UP+1",
            ["hud.cost.vip"] = "VIP",
            ["hud.cost.ad"] = "WATCH AD",
            ["hud.emerg.drops"] = "+5 DROPS",
            ["hud.emerg.time"] = "+20s",
        };

        public static void SetLanguage(string langCode)
        {
            CurrentLanguage = string.IsNullOrEmpty(langCode) ? "en" : langCode.ToLowerInvariant();
        }

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (EnStrings.TryGetValue(key, out string val)) return val;
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            string fmt = Get(key);
            return args == null || args.Length == 0 ? fmt : string.Format(fmt, args);
        }
    }
}
