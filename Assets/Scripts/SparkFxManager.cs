using System.Collections;
using TMPro;
using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Spawns glowing Domino Spark beam bolts, shockwave rings, palette-colored particle bursts,
    /// rising floating score popups, and camera micro-shakes.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class SparkFxManager : MonoBehaviour
    {
        public static SparkFxManager Instance { get; private set; }

        [SerializeField] private DominoVisualTheme theme;

        private Material spriteDefaultMat;
        private Transform fxRoot;
        private Vector3 camBaselinePos;
        private bool hasCamBaseline;
        private Coroutine shakeRoutine;

        public int ActiveFxCount => fxRoot != null ? fxRoot.childCount : 0;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            var fxGo = new GameObject("FxContainer");
            fxGo.transform.SetParent(transform, false);
            fxRoot = fxGo.transform;

            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                spriteDefaultMat = new Material(sh);
            }
        }

        public void SetTheme(DominoVisualTheme visualTheme)
        {
            theme = visualTheme;
        }

        public void ClearAllFx()
        {
            if (fxRoot == null) return;
            for (int i = fxRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(fxRoot.GetChild(i).gameObject);
            }
        }

        public void SpawnBeamHop(Vector3 from, Vector3 to, bool overdrive, bool fizzle, float travelDuration = 0.11f)
        {
            StartCoroutine(BeamHopRoutine(from, to, overdrive, fizzle, travelDuration));
        }

        private IEnumerator BeamHopRoutine(Vector3 from, Vector3 to, bool overdrive, bool fizzle, float duration)
        {
            Vector3 target = fizzle ? Vector3.Lerp(from, to, 0.52f) : to;
            var go = new GameObject("SparkBeam");
            go.transform.SetParent(fxRoot, false);

            var outer = go.AddComponent<LineRenderer>();
            ConfigureLine(outer, 0.15f, overdrive ? DominoPalette.HdrMagenta(1.8f) : DominoPalette.HdrCyan(1.7f), 25);

            var innerGo = new GameObject("BeamCore");
            innerGo.transform.SetParent(go.transform, false);
            var inner = innerGo.AddComponent<LineRenderer>();
            ConfigureLine(inner, 0.06f, DominoPalette.CrispFrost * 1.4f, 26);

            outer.SetPosition(0, from);
            outer.SetPosition(1, from);
            inner.SetPosition(0, from);
            inner.SetPosition(1, from);

            yield return Ease.Tween(duration, t =>
            {
                if (outer == null) return;
                Vector3 head = Vector3.Lerp(from, target, t);
                outer.SetPosition(1, head);
                inner.SetPosition(1, head);
            }, Ease.OutCubic, unscaled: false);

            if (fizzle)
            {
                SpawnBurst(target, DominoPalette.SparkAmber, 6, 0.85f);
                yield return Ease.Tween(0.18f, t =>
                {
                    if (outer == null) return;
                    float a = 1f - t;
                    SetLineAlpha(outer, a);
                    SetLineAlpha(inner, a);
                }, Ease.OutCubic, unscaled: false);
                if (go != null) Destroy(go);
                yield break;
            }

            // Hold glowing beam softly while wave finishes, then fade
            yield return new WaitForSeconds(0.55f);
            yield return Ease.Tween(0.28f, t =>
            {
                if (outer == null) return;
                float a = 1f - t;
                SetLineAlpha(outer, a);
                SetLineAlpha(inner, a);
            }, Ease.OutCubic, unscaled: false);

            if (go != null) Destroy(go);
        }

        private void ConfigureLine(LineRenderer lr, float width, Color color, int sortingOrder)
        {
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 4;
            lr.sortingOrder = sortingOrder;
            if (spriteDefaultMat != null)
            {
                lr.sharedMaterial = spriteDefaultMat;
            }
            lr.startColor = color;
            lr.endColor = color;
        }

        private static void SetLineAlpha(LineRenderer lr, float alpha)
        {
            Color sc = lr.startColor;
            sc.a = alpha;
            lr.startColor = sc;
            lr.endColor = sc;
        }

        public void SpawnShockwave(Vector3 worldPos, Color hdrColor, float maxScale = 1.55f, float duration = 0.34f)
        {
            StartCoroutine(ShockwaveRoutine(worldPos, hdrColor, maxScale, duration));
        }

        private IEnumerator ShockwaveRoutine(Vector3 worldPos, Color hdrColor, float maxScale, float duration)
        {
            var go = new GameObject("ShockwaveRing");
            go.transform.SetParent(fxRoot, false);
            go.transform.position = worldPos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.Ring(128, 9f, 128f);
            sr.sortingOrder = 30;
            if (spriteDefaultMat != null) sr.sharedMaterial = spriteDefaultMat;
            sr.color = hdrColor;

            yield return Ease.Tween(duration, t =>
            {
                if (go == null) return;
                float s = Mathf.Lerp(0.25f, maxScale, Ease.OutCubic(t));
                go.transform.localScale = new Vector3(s, s, 1f);
                Color c = hdrColor;
                c.a = 1f - t;
                sr.color = c;
            }, null, unscaled: true);

            if (go != null) Destroy(go);
        }

        public void SpawnBurst(Vector3 worldPos, Color paletteColor, int count = 14, float speedScale = 1f)
        {
            var go = new GameObject("SparkBurst");
            go.transform.SetParent(fxRoot, false);
            go.transform.position = worldPos;

            var ps = go.AddComponent<ParticleSystem>();
            var psRenderer = go.GetComponent<ParticleSystemRenderer>();
            psRenderer.sortingOrder = 32;
            if (spriteDefaultMat != null)
            {
                psRenderer.sharedMaterial = spriteDefaultMat;
            }

            Sprite starSprite = (theme != null && theme.fxSparkStar != null)
                ? theme.fxSparkStar
                : ProceduralSprites.Diamond(64, 0.55f, 64f);

            var texSheet = ps.textureSheetAnimation;
            texSheet.enabled = true;
            texSheet.mode = ParticleSystemAnimationMode.Sprites;
            texSheet.AddSprite(starSprite);

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f * speedScale, 3.6f * speedScale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.startColor = paletteColor;
            main.gravityModifier = 0.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.08f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            ps.Play();
            Destroy(go, 0.85f);
        }

        public void SpawnFloatingPopup(Vector3 worldPos, string label, Color color)
        {
            StartCoroutine(FloatingPopupRoutine(worldPos, label, color));
        }

        private IEnumerator FloatingPopupRoutine(Vector3 worldPos, string label, Color color)
        {
            var go = new GameObject("FloatingScorePopup");
            go.transform.SetParent(fxRoot, false);
            go.transform.position = worldPos + new Vector3(0f, 0.22f, -0.5f);

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = label;
            tmp.fontSize = 3.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.sortingOrder = 40;
            tmp.rectTransform.sizeDelta = new Vector2(4f, 1f);

            Vector3 startPos = go.transform.position;
            Vector3 endPos = startPos + new Vector3(0f, 0.72f, 0f);

            yield return Ease.Tween(0.62f, t =>
            {
                if (go == null) return;
                float pop = t < 0.25f ? Ease.OutBack(t / 0.25f) : 1f;
                go.transform.localScale = Vector3.one * pop;
                go.transform.position = Vector3.Lerp(startPos, endPos, Ease.OutCubic(t));
                Color c = color;
                c.a = t < 0.55f ? 1f : 1f - ((t - 0.55f) / 0.45f);
                tmp.color = c;
            }, null, unscaled: true);

            if (go != null) Destroy(go);
        }

        public void TriggerCameraShake(float amplitude = 0.08f, float duration = 0.16f)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            if (!hasCamBaseline)
            {
                camBaselinePos = cam.transform.position;
                hasCamBaseline = true;
            }
            if (shakeRoutine != null)
            {
                StopCoroutine(shakeRoutine);
                cam.transform.position = camBaselinePos;
            }
            shakeRoutine = StartCoroutine(CameraShakeRoutine(cam.transform, amplitude, duration));
        }

        private IEnumerator CameraShakeRoutine(Transform camTr, float amplitude, float duration)
        {
            yield return Ease.Tween(duration, t =>
            {
                if (camTr == null) return;
                float damper = 1f - t;
                Vector2 offset = Random.insideUnitCircle * (amplitude * damper);
                camTr.position = camBaselinePos + new Vector3(offset.x, offset.y, 0f);
            }, null, unscaled: true);

            if (camTr != null) camTr.position = camBaselinePos;
            shakeRoutine = null;
        }
    }
}
