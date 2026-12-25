using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Zero-text animated tap guide shown over the first misaligned tile on Level 1
    /// until the player performs their first rotation.
    /// </summary>
    public class TutorialHandView : MonoBehaviour
    {
        private Transform pointerRoot;
        private SpriteRenderer cursorSr;
        private SpriteRenderer rippleOuterSr;
        private SpriteRenderer rippleInnerSr;
        private Vector3 targetWorldPos;
        private bool isShowing;
        private float showTimer;

        private void Awake()
        {
            BuildVisuals();
            HideImmediate();
        }

        public void ShowAt(Vector3 worldPos)
        {
            targetWorldPos = worldPos;
            transform.position = worldPos;
            isShowing = true;
            showTimer = 0f;
            gameObject.SetActive(true);
        }

        public void HideImmediate()
        {
            isShowing = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!isShowing) return;

            showTimer += Time.unscaledDeltaTime;
            float cycle = (showTimer % 1.25f) / 1.25f;

            // Tap motion: hover slightly up-right, press down sharply onto tile center, hold, release
            float pressPhase;
            if (cycle < 0.28f)
            {
                pressPhase = Ease.OutCubic(cycle / 0.28f);
            }
            else if (cycle < 0.45f)
            {
                pressPhase = 1f;
            }
            else if (cycle < 0.75f)
            {
                pressPhase = 1f - Ease.OutCubic((cycle - 0.45f) / 0.30f);
            }
            else
            {
                pressPhase = 0f;
            }

            if (pointerRoot != null)
            {
                Vector3 hoverOffset = new Vector3(0.24f, -0.26f, -0.4f);
                Vector3 tapOffset = new Vector3(0.06f, -0.06f, -0.4f);
                pointerRoot.localPosition = Vector3.Lerp(hoverOffset, tapOffset, pressPhase);
                float s = Mathf.Lerp(1.06f, 0.88f, pressPhase);
                pointerRoot.localScale = Vector3.one * s;
            }

            // Concentric tap ripple timed right as cursor lands
            if (rippleOuterSr != null && rippleInnerSr != null)
            {
                float rT = Mathf.Clamp01((cycle - 0.24f) / 0.56f);
                bool activeRipple = cycle >= 0.24f && cycle <= 0.85f;
                rippleOuterSr.enabled = activeRipple;
                rippleInnerSr.enabled = activeRipple;
                if (activeRipple)
                {
                    float e = Ease.OutCubic(rT);
                    rippleOuterSr.transform.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.35f, e);
                    Color c1 = DominoPalette.HdrCyan(1.5f);
                    c1.a = (1f - rT) * 0.85f;
                    rippleOuterSr.color = c1;

                    float rT2 = Mathf.Clamp01((rT - 0.16f) / 0.84f);
                    rippleInnerSr.transform.localScale = Vector3.one * Mathf.Lerp(0.18f, 0.95f, Ease.OutCubic(rT2));
                    Color c2 = DominoPalette.CrispFrost;
                    c2.a = (1f - rT2) * 0.65f;
                    rippleInnerSr.color = c2;
                }
            }
        }

        private void BuildVisuals()
        {
            rippleOuterSr = CreateSprite(transform, "RippleOuter", ProceduralSprites.Ring(128, 7f, 128f), 45);
            rippleOuterSr.color = DominoPalette.HdrCyan(1.5f);

            rippleInnerSr = CreateSprite(transform, "RippleInner", ProceduralSprites.Ring(128, 5f, 128f), 46);
            rippleInnerSr.color = DominoPalette.CrispFrost;

            var ptrGo = new GameObject("PointerRoot");
            ptrGo.transform.SetParent(transform, false);
            pointerRoot = ptrGo.transform;

            var shadowSr = CreateSprite(pointerRoot, "CursorShadow", ProceduralSprites.PointerCursor(128, 128f), 48);
            shadowSr.color = new Color(0.03f, 0.05f, 0.11f, 0.65f);
            shadowSr.transform.localPosition = new Vector3(0.04f, -0.05f, 0f);
            shadowSr.transform.localScale = Vector3.one * 0.62f;

            cursorSr = CreateSprite(pointerRoot, "Cursor", ProceduralSprites.PointerCursor(128, 128f), 49);
            cursorSr.color = DominoPalette.CrispFrost;
            cursorSr.transform.localScale = Vector3.one * 0.60f;
        }

        private static SpriteRenderer CreateSprite(Transform parent, string name, Sprite sp, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
