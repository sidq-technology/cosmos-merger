using UnityEngine;

namespace CosmosMerge.Core
{
    /// <summary>
    /// Single source of truth for the CosmosMerge art-bible palette.
    /// </summary>
    public static class Palette
    {
        public static readonly Color SpaceDeep = Hex("#0D1326");
        public static readonly Color SpaceNebula = Hex("#151F3D");
        public static readonly Color JarWall = Hex("#24335A");
        public static readonly Color JarTrim = Hex("#5273B8");
        public static readonly Color JarInnerBg = Hex("#111936");
        public static readonly Color DangerRed = Hex("#FF4D6D");
        public static readonly Color AccentGold = Hex("#FFD166");
        public static readonly Color UiPanel = Hex("#18223D");
        public static readonly Color UiPanelElevated = Hex("#223055");
        public static readonly Color UiBorder = Hex("#3A4F85");
        public static readonly Color UiTextPrimary = Hex("#F8FAFC");
        public static readonly Color UiTextSecondary = Hex("#CBD5E1");
        public static readonly Color UiTextMuted = Hex("#94A3B8");
        public static readonly Color SuccessMint = Hex("#06D6A0");
        public static readonly Color WarnAmber = Hex("#F59E0B");
        public static readonly Color VipPurple = Hex("#9D4EDD");
        public static readonly Color NeonCyan = Hex("#38BDF8");
        public static readonly Color NeonMagenta = Hex("#E879F9");
        public static readonly Color SpaceVioletDeep = Hex("#0B081E");
        public static readonly Color IceBlue = Hex("#BAE6FD");
        public static readonly Color OrchardViolet = Hex("#26143D");
        public static readonly Color OrchardEmerald = Hex("#10B981");
        public static readonly Color OceanAbyss = Hex("#041A33");
        public static readonly Color OceanAqua = Hex("#22D3EE");
        public static readonly Color FeverGold = Hex("#FDE047");
        public static readonly Color FeverPink = Hex("#F472B6");
        public static readonly Color ScrimDark = new Color(0.035f, 0.031f, 0.105f, 0.86f);
        public static readonly Color AimLine = new Color(0.973f, 0.980f, 0.988f, 0.35f);
        public static readonly Color SpriteIdentity = new Color(1f, 1f, 1f, 1f);

        // Design-system 3D button gradient & lip tokens (cosmos-merge-tokens.json)
        public static readonly Color MintTop = Hex("#52F7C4");
        public static readonly Color MintBot = Hex("#049E76");
        public static readonly Color MintLip = Hex("#036B50");

        public static readonly Color GoldTop = Hex("#FFE875");
        public static readonly Color GoldBot = Hex("#E58E00");
        public static readonly Color GoldLip = Hex("#9E5200");

        public static readonly Color CyanTop = Hex("#7DD3FC");
        public static readonly Color CyanBot = Hex("#0284C7");
        public static readonly Color CyanLip = Hex("#075985");

        public static readonly Color VipTop = Hex("#D98CFF");
        public static readonly Color VipBot = Hex("#6D28D9");
        public static readonly Color VipLip = Hex("#4C1D95");

        public static readonly Color DangerTop = Hex("#FF85A1");
        public static readonly Color DangerBot = Hex("#C9184A");
        public static readonly Color DangerLip = Hex("#800F2F");

        // Neutral surface & calm gameplay rest tokens
        public static readonly Color GlassStrokeSubtle = new Color(1f, 1f, 1f, 0.11f);
        public static readonly Color GlassStrokeFocus = new Color(0.22f, 0.74f, 0.97f, 0.56f);
        public static readonly Color GlassSpecularSubtle = new Color(1f, 1f, 1f, 0.24f);
        public static readonly Color RestDangerLine = new Color(0.75f, 0.86f, 1f, 0.24f);
        public static readonly Color JarFrameRest = new Color(0.45f, 0.56f, 0.78f, 0.34f);

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color)
                ? color
                : new Color(1f, 0f, 1f, 1f);
        }
    }
}
