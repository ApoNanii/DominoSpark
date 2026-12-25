using UnityEngine;

namespace DominoSpark
{
    [CreateAssetMenu(fileName = "DominoVisualTheme", menuName = "DominoSpark/Visual Theme")]
    public class DominoVisualTheme : ScriptableObject
    {
        [Header("Nano Banana Sprites (Optional — falls back to crisp primitives when null)")]
        public Sprite tileBase;
        public Sprite tileLocked;
        public Sprite tileCrystalSocket;
        public Sprite nodeSource;
        public Sprite nodeCrystalOff;
        public Sprite nodeCrystalOn;
        public Sprite nodeOverdrive;
        public Sprite nodeBridge;
        public Sprite nodePortal;
        public Sprite fxSparkStar;
        public Sprite iconStar;

        public bool HasCustomSprites =>
            tileBase != null || nodeSource != null || nodeCrystalOn != null;
    }
}
