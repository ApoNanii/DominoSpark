using UnityEngine;

namespace DominoSpark
{
    [CreateAssetMenu(fileName = "DominoVisualTheme", menuName = "DominoSpark/Visual Theme")]
    public class DominoVisualTheme : ScriptableObject
    {
        [Header("v3.0 Glossy 3D-Style Gem Block Sprites (Nano Banana)")]
        public Sprite gemRuby;
        public Sprite gemAmber;
        public Sprite gemEmerald;
        public Sprite gemSapphire;
        public Sprite gemAmethyst;
        public Sprite gemSpark;

        [Header("Shared UI & VFX Sprites")]
        public Sprite fxSparkStar;
        public Sprite iconStar;

        [Header("Legacy v1/v2 Sprites (Kept for backward compatibility)")]
        public Sprite tileBase;
        public Sprite tileLocked;
        public Sprite tileCrystalSocket;
        public Sprite nodeSource;
        public Sprite nodeCrystalOff;
        public Sprite nodeCrystalOn;
        public Sprite nodeOverdrive;
        public Sprite nodeBridge;
        public Sprite nodePortal;

        public bool HasCustomSprites =>
            gemRuby != null || gemSapphire != null || gemSpark != null;

        public Sprite GetGemSprite(int colorIndex, bool isSpark)
        {
            if (isSpark && gemSpark != null) return gemSpark;
            switch (colorIndex % 5)
            {
                case 0:  return gemRuby;
                case 1:  return gemAmber;
                case 2:  return gemEmerald;
                case 3:  return gemSapphire;
                default: return gemAmethyst;
            }
        }

        public static Color GetGemAccentColor(int colorIndex, bool isSpark)
        {
            if (isSpark) return DominoPalette.StarGold;
            switch (colorIndex % 5)
            {
                case 0:  return DominoPalette.Hex("#FF3B6B"); // Ruby
                case 1:  return DominoPalette.Hex("#FFAE2B"); // Amber
                case 2:  return DominoPalette.Hex("#2EE572"); // Emerald
                case 3:  return DominoPalette.Hex("#24C8FF"); // Sapphire
                default: return DominoPalette.Hex("#A84CFF"); // Amethyst
            }
        }
    }
}
