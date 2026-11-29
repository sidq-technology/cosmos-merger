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

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color)
                ? color
                : new Color(1f, 0f, 1f, 1f);
        }
    }
}
