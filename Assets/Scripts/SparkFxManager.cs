using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace DominoSpark
{
    /// <summary>
    /// High-performance pooled VFX manager using UnityEngine.Pool.ObjectPool:
    /// multi-segment electric lightning arcs, curved Quantum Portal warp beams,
    /// live traveling plasma beads, shockwaves, bursts, confetti, floating popups,
    /// fullscreen milestone flash, micro hit-stop, and dynamic camera zoom/shake.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class SparkFxManager : MonoBehaviour
    {
        public static SparkFxManager Instance { get; private set; }

        [SerializeField] private DominoVisualTheme theme;

        private Material spriteDefaultMat;
        private Transform fxRoot;
        private SpriteRenderer screenFlashRenderer;

        private ObjectPool<SpriteRenderer> ringPool;
        private ObjectPool<SpriteRenderer> beadPool;
        private ObjectPool<ParticleSystem> burstPool;
        private ObjectPool<TextMeshPro> popupPool;

        private readonly List<GameObject> activeTransientBeams = new List<GameObject>();
        private Vector3 camBaselinePos;
        private float camBaselineOrtho = 5.5f;
        private bool hasCamBaseline;
        private Coroutine shakeRoutine;
        private Coroutine zoomRoutine;
        private Coroutine flashRoutine;
        private Coroutine hitStopRoutine;

        public int ActiveFxCount => fxRoot != null ? fxRoot.childCount : 0;
        public int PooledBurstInstanceCount { get; private set; }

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

            InitializePools();
            BuildScreenFlashOverlay();
        }

        public void SetTheme(DominoVisualTheme visualTheme)
        {
            theme = visualTheme;
        }

        public void ClearAllFx()
        {
            for (int i = activeTransientBeams.Count - 1; i >= 0; i--)
            {
                if (activeTransientBeams[i] != null)
                {
                    Destroy(activeTransientBeams[i]);
                }
            }
            activeTransientBeams.Clear();
        }

        private void InitializePools()
        {
            ringPool = new ObjectPool<SpriteRenderer>(
                createFunc: () =>
                {
                    var go = new GameObject("PooledRing");
                    go.transform.SetParent(fxRoot, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = ProceduralSprites.Ring(128, 9f, 128f);
                    sr.sortingOrder = 30;
                    if (spriteDefaultMat != null) sr.sharedMaterial = spriteDefaultMat;
                    go.SetActive(false);
                    return sr;
                },
                actionOnGet: sr =>
                {
                    if (sr != null) sr.gameObject.SetActive(true);
                },
                actionOnRelease: sr =>
                {
                    if (sr != null) sr.gameObject.SetActive(false);
                },
                actionOnDestroy: sr =>
                {
                    if (sr != null) Destroy(sr.gameObject);
                },
                collectionCheck: false,
                defaultCapacity: 12,
                maxSize: 48);

            beadPool = new ObjectPool<SpriteRenderer>(
                createFunc: () =>
                {
                    var go = new GameObject("PooledPulseBead");
                    go.transform.SetParent(fxRoot, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = ProceduralSprites.SoftGlow(64, 64f);
                    sr.sortingOrder = 24;
                    if (spriteDefaultMat != null) sr.sharedMaterial = spriteDefaultMat;
                    go.SetActive(false);
                    return sr;
                },
                actionOnGet: sr =>
                {
                    if (sr != null) sr.gameObject.SetActive(true);
                },
                actionOnRelease: sr =>
                {
                    if (sr != null) sr.gameObject.SetActive(false);
                },
                actionOnDestroy: sr =>
                {
                    if (sr != null) Destroy(sr.gameObject);
                },
                collectionCheck: false,
                defaultCapacity: 16,
                maxSize: 64);

            burstPool = new ObjectPool<ParticleSystem>(
                createFunc: () =>
                {
                    PooledBurstInstanceCount++;
                    var go = new GameObject("PooledSparkBurst");
                    go.transform.SetParent(fxRoot, false);
                    var ps = go.AddComponent<ParticleSystem>();
                    var psRenderer = go.GetComponent<ParticleSystemRenderer>();
                    psRenderer.sortingOrder = 32;
                    if (spriteDefaultMat != null) psRenderer.sharedMaterial = spriteDefaultMat;

                    Sprite starSprite = (theme != null && theme.fxSparkStar != null)
                        ? theme.fxSparkStar
                        : ProceduralSprites.Diamond(64, 0.55f, 64f);

                    var texSheet = ps.textureSheetAnimation;
                    texSheet.enabled = true;
                    texSheet.mode = ParticleSystemAnimationMode.Sprites;
                    texSheet.AddSprite(starSprite);

                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = ps.main;
                    main.loop = false;
                    main.playOnAwake = false;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;

                    var sizeOverLife = ps.sizeOverLifetime;
                    sizeOverLife.enabled = true;
                    sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

                    go.SetActive(false);
                    return ps;
                },
                actionOnGet: ps =>
                {
                    if (ps != null) ps.gameObject.SetActive(true);
                },
                actionOnRelease: ps =>
                {
                    if (ps != null)
                    {
                        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        ps.gameObject.SetActive(false);
                    }
                },
                actionOnDestroy: ps =>
                {
                    if (ps != null) Destroy(ps.gameObject);
                },
                collectionCheck: false,
                defaultCapacity: 10,
                maxSize: 32);

            popupPool = new ObjectPool<TextMeshPro>(
                createFunc: () =>
                {
                    var go = new GameObject("PooledFloatingPopup");
                    go.transform.SetParent(fxRoot, false);
                    var tmp = go.AddComponent<TextMeshPro>();
                    tmp.fontSize = 3.3f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.sortingOrder = 40;
                    tmp.rectTransform.sizeDelta = new Vector2(5f, 1.2f);
                    go.SetActive(false);
                    return tmp;
                },
                actionOnGet: tmp =>
                {
                    if (tmp != null) tmp.gameObject.SetActive(true);
                },
                actionOnRelease: tmp =>
                {
                    if (tmp != null) tmp.gameObject.SetActive(false);
                },
                actionOnDestroy: tmp =>
                {
                    if (tmp != null) Destroy(tmp.gameObject);
                },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 24);
        }

        private void BuildScreenFlashOverlay()
        {
            var go = new GameObject("ScreenFlashOverlay");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 0f, -2f);
            go.transform.localScale = new Vector3(24f, 24f, 1f);
            screenFlashRenderer = go.AddComponent<SpriteRenderer>();
            screenFlashRenderer.sprite = ProceduralSprites.RoundedRect(32, 0, 32f);
            screenFlashRenderer.sortingOrder = 80;
            if (spriteDefaultMat != null) screenFlashRenderer.sharedMaterial = spriteDefaultMat;
            screenFlashRenderer.color = new Color(1f, 1f, 1f, 0f);
            go.SetActive(false);
        }

        public void SpawnTouchRipple(Vector3 worldPos, Color color)
        {
            StartCoroutine(RingExpandRoutine(worldPos, color, 0.16f, 0.88f, 0.24f));
        }

        public void SpawnLivePulseBead(Vector3 from, Vector3 to, bool overdrive, float duration = 0.24f)
        {
            StartCoroutine(LivePulseBeadRoutine(from, to, overdrive, duration));
        }

        private IEnumerator LivePulseBeadRoutine(Vector3 from, Vector3 to, bool overdrive, float duration)
        {
            SpriteRenderer sr = beadPool.Get();
            if (sr == null) yield break;

            Color c = overdrive ? DominoPalette.HdrMagenta(1.55f) : DominoPalette.HdrCyan(1.50f);
            sr.color = c;
            sr.transform.localScale = Vector3.one * 0.34f;
            sr.transform.position = from;

            yield return Ease.Tween(duration, t =>
            {
                if (sr == null) return;
                sr.transform.position = Vector3.Lerp(from, to, t);
                float fade = Mathf.Sin(t * Mathf.PI);
                Color col = c;
                col.a = Mathf.Clamp01(0.25f + fade * 0.75f);
                sr.color = col;
            }, null, unscaled: false);

            if (sr != null) beadPool.Release(sr);
        }

        public void SpawnBeamHop(Vector3 from, Vector3 to, bool overdrive, bool fizzle, float travelDuration = 0.10f)
        {
            StartCoroutine(BeamHopRoutine(from, to, overdrive, fizzle, travelDuration));
        }

        private IEnumerator BeamHopRoutine(Vector3 from, Vector3 to, bool overdrive, bool fizzle, float duration)
        {
            Vector3 target = fizzle ? Vector3.Lerp(from, to, 0.54f) : to;
            var go = new GameObject("SparkBeam");
            go.transform.SetParent(fxRoot, false);
            activeTransientBeams.Add(go);

            const int segs = 5;
            var outer = go.AddComponent<LineRenderer>();
            ConfigureLine(outer, 0.17f, overdrive ? DominoPalette.HdrMagenta(1.85f) : DominoPalette.HdrCyan(1.75f), 25, segs);

            var innerGo = new GameObject("BeamCore");
            innerGo.transform.SetParent(go.transform, false);
            var inner = innerGo.AddComponent<LineRenderer>();
            ConfigureLine(inner, 0.065f, DominoPalette.CrispFrost * 1.55f, 26, segs);

            // Moving glowing plasma head bead
            SpriteRenderer headBead = beadPool.Get();
            if (headBead != null)
            {
                headBead.color = overdrive ? DominoPalette.HdrMagenta(2.0f) : DominoPalette.HdrCyan(1.9f);
                headBead.transform.localScale = Vector3.one * 0.50f;
            }

            Vector3 dir = (target - from).normalized;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f);
            float seed = Random.Range(0f, 100f);

            yield return Ease.Tween(duration, t =>
            {
                if (outer == null) return;
                Vector3 head = Vector3.Lerp(from, target, Ease.OutCubic(t));
                UpdateJaggedLine(outer, inner, from, head, perp, 0.055f, seed + t * 18f);
                if (headBead != null) headBead.transform.position = head;
            }, null, unscaled: false);

            if (headBead != null) beadPool.Release(headBead);

            if (fizzle)
            {
                SpawnBurst(target, DominoPalette.SparkAmber, 8, 0.9f);
                yield return Ease.Tween(0.18f, t =>
                {
                    if (outer == null) return;
                    float a = 1f - t;
                    SetLineAlpha(outer, a);
                    SetLineAlpha(inner, a);
                }, Ease.OutCubic, unscaled: false);
                activeTransientBeams.Remove(go);
                if (go != null) Destroy(go);
                yield break;
            }

            // Hold glowing crackling beam softly while wave finishes, then fade smoothly
            float holdTime = 0.52f;
            float elapsed = 0f;
            while (elapsed < holdTime && outer != null)
            {
                elapsed += Time.deltaTime;
                UpdateJaggedLine(outer, inner, from, target, perp, 0.028f, seed + elapsed * 24f);
                yield return null;
            }

            yield return Ease.Tween(0.26f, t =>
            {
                if (outer == null) return;
                float a = 1f - t;
                SetLineAlpha(outer, a);
                SetLineAlpha(inner, a);
            }, Ease.OutCubic, unscaled: false);

            activeTransientBeams.Remove(go);
            if (go != null) Destroy(go);
        }

        public void SpawnPortalWarpArc(Vector3 from, Vector3 to, int portalChannel, bool overdrive, float duration = 0.14f)
        {
            StartCoroutine(PortalWarpArcRoutine(from, to, portalChannel, overdrive, duration));
        }

        private IEnumerator PortalWarpArcRoutine(Vector3 from, Vector3 to, int portalChannel, bool overdrive, float duration)
        {
            var go = new GameObject("PortalWarpArc");
            go.transform.SetParent(fxRoot, false);
            activeTransientBeams.Add(go);

            const int points = 14;
            Color mainCol = overdrive
                ? DominoPalette.HdrMagenta(1.9f)
                : DominoPalette.PortalColor(portalChannel, hdr: true);

            var outer = go.AddComponent<LineRenderer>();
            ConfigureLine(outer, 0.19f, mainCol, 28, points);

            var innerGo = new GameObject("WarpCore");
            innerGo.transform.SetParent(go.transform, false);
            var inner = innerGo.AddComponent<LineRenderer>();
            ConfigureLine(inner, 0.07f, DominoPalette.CrispFrost * 1.6f, 29, points);

            Vector3 mid = (from + to) * 0.5f;
            Vector3 delta = to - from;
            Vector3 normal = new Vector3(-delta.y, delta.x, 0f).normalized;
            float arcHeight = Mathf.Clamp(delta.magnitude * 0.28f, 0.6f, 1.8f);
            Vector3 ctrl = mid + normal * arcHeight;

            Color pCol = DominoPalette.PortalColor(portalChannel, hdr: false);
            SpawnShockwave(from, mainCol, 1.35f, 0.30f);
            SpawnBurst(from, pCol, 12, 1.0f);

            yield return Ease.Tween(duration, t =>
            {
                if (outer == null) return;
                float maxU = Ease.OutCubic(t);
                for (int i = 0; i < points; i++)
                {
                    float u = (i / (float)(points - 1)) * maxU;
                    Vector3 p = QuadraticBezier(from, ctrl, to, u);
                    outer.SetPosition(i, p);
                    inner.SetPosition(i, p);
                }
            }, null, unscaled: false);

            SpawnShockwave(to, mainCol, 1.55f, 0.34f);
            SpawnBurst(to, pCol, 14, 1.15f);

            yield return new WaitForSeconds(0.45f);
            yield return Ease.Tween(0.28f, t =>
            {
                if (outer == null) return;
                float a = 1f - t;
                SetLineAlpha(outer, a);
                SetLineAlpha(inner, a);
            }, Ease.OutCubic, unscaled: false);

            activeTransientBeams.Remove(go);
            if (go != null) Destroy(go);
        }

        private static Vector3 QuadraticBezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float inv = 1f - t;
            return inv * inv * a + 2f * inv * t * b + t * t * c;
        }

        private static void UpdateJaggedLine(
            LineRenderer outer,
            LineRenderer inner,
            Vector3 start,
            Vector3 end,
            Vector3 perp,
            float jitterAmp,
            float phase)
        {
            int count = outer.positionCount;
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)(count - 1);
                Vector3 pt = Vector3.Lerp(start, end, u);
                if (i > 0 && i < count - 1)
                {
                    float wave = Mathf.Sin(phase + i * 3.1f) * Mathf.Cos(phase * 0.7f - i * 2.3f);
                    pt += perp * (wave * jitterAmp);
                }
                outer.SetPosition(i, pt);
                inner.SetPosition(i, pt);
            }
        }

        private void ConfigureLine(LineRenderer lr, float width, Color color, int sortingOrder, int pointCount)
        {
            lr.useWorldSpace = true;
            lr.positionCount = pointCount;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 2;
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
            StartCoroutine(RingExpandRoutine(worldPos, hdrColor, 0.25f, maxScale, duration));
        }

        private IEnumerator RingExpandRoutine(Vector3 worldPos, Color hdrColor, float startScale, float maxScale, float duration)
        {
            SpriteRenderer sr = ringPool.Get();
            if (sr == null) yield break;

            sr.transform.position = worldPos;
            sr.color = hdrColor;

            yield return Ease.Tween(duration, t =>
            {
                if (sr == null) return;
                float s = Mathf.Lerp(startScale, maxScale, Ease.OutCubic(t));
                sr.transform.localScale = new Vector3(s, s, 1f);
                Color c = hdrColor;
                c.a = 1f - t;
                sr.color = c;
            }, null, unscaled: true);

            if (sr != null) ringPool.Release(sr);
        }

        public void SpawnBurst(Vector3 worldPos, Color paletteColor, int count = 14, float speedScale = 1f)
        {
            StartCoroutine(PooledBurstRoutine(worldPos, paletteColor, count, speedScale, isConfetti: false));
        }

        public void SpawnVictoryConfetti(Vector3 worldPos)
        {
            StartCoroutine(PooledBurstRoutine(worldPos + new Vector3(-0.9f, -0.5f, 0f), DominoPalette.ElectricCyan, 20, 1.5f, isConfetti: true));
            StartCoroutine(PooledBurstRoutine(worldPos + new Vector3(0.9f, -0.5f, 0f), DominoPalette.OverdriveMagenta, 20, 1.5f, isConfetti: true));
            StartCoroutine(PooledBurstRoutine(worldPos + new Vector3(0f, 0.2f, 0f), DominoPalette.StarGold, 24, 1.35f, isConfetti: true));
        }

        private IEnumerator PooledBurstRoutine(Vector3 worldPos, Color paletteColor, int count, float speedScale, bool isConfetti)
        {
            ParticleSystem ps = burstPool.Get();
            if (ps == null) yield break;

            ps.transform.position = worldPos;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = isConfetti ? 1.1f : 0.55f;
            main.startLifetime = isConfetti
                ? new ParticleSystem.MinMaxCurve(0.65f, 1.15f)
                : new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
            main.startSpeed = isConfetti
                ? new ParticleSystem.MinMaxCurve(2.4f * speedScale, 5.2f * speedScale)
                : new ParticleSystem.MinMaxCurve(1.4f * speedScale, 3.6f * speedScale);
            main.startSize = isConfetti
                ? new ParticleSystem.MinMaxCurve(0.13f, 0.26f)
                : new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.startColor = paletteColor;
            main.gravityModifier = isConfetti ? 0.95f : 0.25f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = isConfetti ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Circle;
            shape.radius = 0.08f;
            if (isConfetti)
            {
                shape.angle = 36f;
                ps.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
            }
            else
            {
                ps.transform.localEulerAngles = Vector3.zero;
            }

            ps.Play();
            yield return new WaitForSecondsRealtime(isConfetti ? 1.25f : 0.65f);

            if (ps != null) burstPool.Release(ps);
        }

        public void SpawnFloatingPopup(Vector3 worldPos, string label, Color color)
        {
            StartCoroutine(FloatingPopupRoutine(worldPos, label, color));
        }

        private IEnumerator FloatingPopupRoutine(Vector3 worldPos, string label, Color color)
        {
            TextMeshPro tmp = popupPool.Get();
            if (tmp == null) yield break;

            Vector3 startPos = worldPos + new Vector3(0f, 0.24f, -0.5f);
            Vector3 endPos = startPos + new Vector3(0f, 0.78f, 0f);
            tmp.transform.position = startPos;
            tmp.text = label;
            tmp.color = color;

            yield return Ease.Tween(0.66f, t =>
            {
                if (tmp == null) return;
                float pop = t < 0.24f ? Ease.OutBack(t / 0.24f) : 1f;
                tmp.transform.localScale = Vector3.one * pop;
                tmp.transform.position = Vector3.Lerp(startPos, endPos, Ease.OutCubic(t));
                Color c = color;
                c.a = t < 0.55f ? 1f : 1f - ((t - 0.55f) / 0.45f);
                tmp.color = c;
            }, null, unscaled: true);

            if (tmp != null) popupPool.Release(tmp);
        }

        public void TriggerScreenFlash(Color accentColor, float peakAlpha = 0.30f, float duration = 0.14f)
        {
            if (screenFlashRenderer == null) return;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(ScreenFlashRoutine(accentColor, peakAlpha, duration));
        }

        private IEnumerator ScreenFlashRoutine(Color accentColor, float peakAlpha, float duration)
        {
            screenFlashRenderer.gameObject.SetActive(true);
            yield return Ease.Tween(duration, t =>
            {
                if (screenFlashRenderer == null) return;
                Color c = accentColor;
                c.a = peakAlpha * (1f - Ease.OutCubic(t));
                screenFlashRenderer.color = c;
            }, null, unscaled: true);
            if (screenFlashRenderer != null)
            {
                screenFlashRenderer.color = new Color(1f, 1f, 1f, 0f);
                screenFlashRenderer.gameObject.SetActive(false);
            }
            flashRoutine = null;
        }

        public void TriggerHitStop(float unscaledDuration = 0.048f)
        {
            if (hitStopRoutine != null) return;
            hitStopRoutine = StartCoroutine(HitStopRoutine(unscaledDuration));
        }

        private IEnumerator HitStopRoutine(float unscaledDuration)
        {
            float prev = Time.timeScale;
            if (prev <= 0.01f)
            {
                hitStopRoutine = null;
                yield break;
            }
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(unscaledDuration);
            // Only restore if game wasn't paused mid-hitstop
            if (Mathf.Approximately(Time.timeScale, 0.08f))
            {
                Time.timeScale = prev;
            }
            hitStopRoutine = null;
        }

        public void PunchCameraZoom(float zoomDelta = 0.24f, float duration = 0.48f)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            EnsureCameraBaseline(cam);
            if (zoomRoutine != null) StopCoroutine(zoomRoutine);
            zoomRoutine = StartCoroutine(CameraZoomRoutine(cam, zoomDelta, duration));
        }

        private IEnumerator CameraZoomRoutine(Camera cam, float zoomDelta, float duration)
        {
            float targetOrtho = Mathf.Max(3.5f, camBaselineOrtho - zoomDelta);
            yield return Ease.Tween(duration * 0.35f, t =>
            {
                if (cam != null) cam.orthographicSize = Mathf.Lerp(camBaselineOrtho, targetOrtho, Ease.OutCubic(t));
            }, null, unscaled: true);

            yield return Ease.Tween(duration * 0.65f, t =>
            {
                if (cam != null) cam.orthographicSize = Mathf.Lerp(targetOrtho, camBaselineOrtho, Ease.InOutQuad(t));
            }, null, unscaled: true);

            if (cam != null) cam.orthographicSize = camBaselineOrtho;
            zoomRoutine = null;
        }

        public void TriggerCameraShake(float amplitude = 0.08f, float duration = 0.16f)
        {
            if (AudioManager.Instance != null && !AudioManager.Instance.ScreenShakeEnabled)
            {
                return;
            }
            Camera cam = Camera.main;
            if (cam == null) return;
            EnsureCameraBaseline(cam);
            if (shakeRoutine != null)
            {
                StopCoroutine(shakeRoutine);
                cam.transform.position = camBaselinePos;
            }
            shakeRoutine = StartCoroutine(CameraShakeRoutine(cam.transform, amplitude, duration));
        }

        private void EnsureCameraBaseline(Camera cam)
        {
            if (!hasCamBaseline)
            {
                camBaselinePos = cam.transform.position;
                camBaselineOrtho = cam.orthographicSize;
                hasCamBaseline = true;
            }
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
