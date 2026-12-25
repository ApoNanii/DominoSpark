using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Renders an interactive 2D Domino Spark tile in either pure geometric primitives
    /// or layered Nano Banana sprites, with snappy 90-degree OutBack rotation and HDR ignition.
    /// </summary>
    public class TileView : MonoBehaviour
    {
        public int GridX { get; private set; }
        public int GridY { get; private set; }
        public CellData Data { get; private set; }

        private DominoVisualTheme theme;
        private Transform visualRoot;
        private Transform rotorRoot;
        private SpriteRenderer bevelRenderer;
        private SpriteRenderer bodyRenderer;
        private SpriteRenderer centerEmblemRenderer;
        private SpriteRenderer hintRingRenderer;
        private readonly List<SpriteRenderer> trackRenderers = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> filamentRenderers = new List<SpriteRenderer>();

        private Vector3 baseLocalScale = Vector3.one;
        private Vector3 emblemUnitScale = Vector3.one;
        private Coroutine animRoutine;
        private bool isPowered;
        private bool isOverdrive;
        private bool hasKissingNeighbor;
        private float idlePhase;

        public void Initialize(int x, int y, CellData data, float tileWorldSize, DominoVisualTheme visualTheme)
        {
            GridX = x;
            GridY = y;
            Data = data;
            theme = visualTheme;
            baseLocalScale = Vector3.one * (tileWorldSize * 0.92f);
            transform.localScale = baseLocalScale;
            idlePhase = (x * 0.7f + y * 1.1f);

            BuildHierarchy();
            ApplyVisualState(immediateRotation: true);
        }

        public void UpdateData(CellData newData, bool animateRotation)
        {
            int prevRot = Data.rotation;
            Data = newData;

            if (animateRotation && prevRot != Data.rotation)
            {
                if (animRoutine != null) StopCoroutine(animRoutine);
                animRoutine = StartCoroutine(RotatePopRoutine(Data.rotation));
            }
            else
            {
                ApplyVisualState(immediateRotation: true);
            }
        }

        public void SetPreviewAlignment(bool kissing)
        {
            hasKissingNeighbor = kissing;
            if (!isPowered)
            {
                RefreshTrackColors();
            }
        }

        public void SetPoweredState(bool powered, bool overdrive, bool animateIgnite = false)
        {
            isPowered = powered;
            isOverdrive = overdrive;
            RefreshTrackColors();
            RefreshEmblem();

            if (animateIgnite && powered)
            {
                if (animRoutine != null) StopCoroutine(animRoutine);
                animRoutine = StartCoroutine(IgnitePopRoutine());
            }
        }

        public void ShowHintHalo(bool active)
        {
            if (hintRingRenderer != null)
            {
                hintRingRenderer.gameObject.SetActive(active);
            }
        }

        public void PlayLockedFeedback()
        {
            if (animRoutine != null) StopCoroutine(animRoutine);
            animRoutine = StartCoroutine(LockedShakeRoutine());
        }

        private void Update()
        {
            if (centerEmblemRenderer == null) return;

            if (Data.kind == TileKind.Source)
            {
                float baseSize = (theme != null && theme.nodeSource != null) ? 0.84f : 0.58f;
                float pulse = 1f + 0.045f * Mathf.Sin(Time.unscaledTime * 3.6f + idlePhase);
                centerEmblemRenderer.transform.localScale = emblemUnitScale * (baseSize * pulse);
            }
            else if (Data.kind == TileKind.Crystal)
            {
                float baseSize = (theme != null && theme.nodeCrystalOff != null) ? 0.74f : 0.64f;
                float bob = 1f + (isPowered ? 0.075f : 0.03f) * Mathf.Sin(Time.unscaledTime * 3.0f + idlePhase);
                centerEmblemRenderer.transform.localScale = emblemUnitScale * (baseSize * bob);
            }
            else if (Data.kind == TileKind.Overdrive)
            {
                if (theme != null && theme.nodeOverdrive != null)
                {
                    float pulse = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4.4f + idlePhase);
                    centerEmblemRenderer.transform.localScale = emblemUnitScale * (0.86f * pulse);
                }
                else
                {
                    centerEmblemRenderer.transform.Rotate(0f, 0f, -38f * Time.unscaledDeltaTime);
                }
            }

            if (hintRingRenderer != null && hintRingRenderer.gameObject.activeSelf)
            {
                float s = 1.06f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f);
                hintRingRenderer.transform.localScale = Vector3.one * s;
            }
        }

        private void BuildHierarchy()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
            trackRenderers.Clear();
            filamentRenderers.Clear();

            var rootGo = new GameObject("VisualRoot");
            rootGo.transform.SetParent(transform, false);
            visualRoot = rootGo.transform;

            if (Data.kind == TileKind.Empty)
            {
                var slotSr = CreateChildSprite(visualRoot, "EmptySlot", ProceduralSprites.RoundedRect(128, 24, 128f), 0);
                slotSr.color = DominoPalette.EmptySlot;
                slotSr.transform.localScale = Vector3.one * 0.94f;
                return;
            }

            // Subtle recessed bevel shadow
            bevelRenderer = CreateChildSprite(visualRoot, "Bevel", ProceduralSprites.RoundedRect(128, 26, 128f), 1);
            bevelRenderer.transform.localPosition = new Vector3(0f, -0.05f, 0f);

            // Tile body (Nano Banana sprite if available, crisp rounded ceramic primitive otherwise)
            Sprite bodySprite = ProceduralSprites.RoundedRect(128, 26, 128f);
            bool usingCustomBody = false;
            if (theme != null)
            {
                if (Data.locked && Data.kind != TileKind.Source && Data.kind != TileKind.Crystal && theme.tileLocked != null)
                {
                    bodySprite = theme.tileLocked;
                    usingCustomBody = true;
                }
                else if (!Data.locked && theme.tileBase != null &&
                         (Data.kind == TileKind.Straight || Data.kind == TileKind.Corner || Data.kind == TileKind.Splitter))
                {
                    bodySprite = theme.tileBase;
                    usingCustomBody = true;
                }
            }

            bodyRenderer = CreateChildSprite(visualRoot, "Body", bodySprite, 2);
            FitSpriteToUnitSquare(bodyRenderer, 1.0f);

            if (usingCustomBody)
            {
                bodyRenderer.color = Color.white;
                bevelRenderer.color = new Color(0.04f, 0.06f, 0.12f, 0.55f);
            }
            else if (Data.kind == TileKind.Source || Data.kind == TileKind.Crystal || Data.kind == TileKind.Overdrive)
            {
                bodyRenderer.color = DominoPalette.LockedSlate;
                bevelRenderer.color = DominoPalette.EmptySlot;
            }
            else if (Data.locked)
            {
                bodyRenderer.color = DominoPalette.LockedSlate;
                bevelRenderer.color = DominoPalette.EmptySlot;
                BuildCornerRivets(visualRoot);
            }
            else
            {
                bodyRenderer.color = DominoPalette.MatteCeramic;
                bevelRenderer.color = DominoPalette.CeramicBevel;
            }

            // Hint ring
            hintRingRenderer = CreateChildSprite(visualRoot, "HintHalo", ProceduralSprites.Ring(128, 8f, 128f), 18);
            hintRingRenderer.color = DominoPalette.HdrCyan(1.5f);
            hintRingRenderer.gameObject.SetActive(false);

            // Rotor holds directional arms at base rotation (0), rotated by -90 * Data.rotation
            var rotorGo = new GameObject("Rotor");
            rotorGo.transform.SetParent(visualRoot, false);
            rotorRoot = rotorGo.transform;

            BuildTrackArms();
            BuildCenterEmblem();
        }

        private void BuildCornerRivets(Transform parent)
        {
            float off = 0.34f;
            Vector2[] corners =
            {
                new Vector2(-off, off), new Vector2(off, off),
                new Vector2(off, -off), new Vector2(-off, -off)
            };
            foreach (Vector2 c in corners)
            {
                var rivet = CreateChildSprite(parent, "Rivet", ProceduralSprites.Circle(64, 64f), 5);
                rivet.color = DominoPalette.LockedBronze;
                rivet.transform.localPosition = new Vector3(c.x, c.y, 0f);
                rivet.transform.localScale = Vector3.one * 0.09f;
            }
        }

        private void BuildTrackArms()
        {
            if (Data.kind == TileKind.Crystal || Data.kind == TileKind.Empty)
            {
                return;
            }

            if (Data.kind == TileKind.Source && theme != null && theme.nodeSource != null)
            {
                // Subtle emitter tip at top edge matching the Nano Banana hexagonal nozzle
                var tip = CreateChildSprite(rotorRoot, "SourceTip", ProceduralSprites.RoundedRect(64, 14, 64f), 9);
                tip.transform.localPosition = new Vector3(0f, 0.42f, 0f);
                tip.transform.localScale = new Vector3(0.13f, 0.16f, 1f);
                trackRenderers.Add(tip);
                return;
            }

            DirMask baseMask = CircuitRules.BaseMask(Data.kind);

            // Recessed outer channel rim for precision-machined clockwork depth
            var hubRim = CreateChildSprite(rotorRoot, "TrackHubRim", ProceduralSprites.Circle(64, 64f), 5);
            hubRim.transform.localScale = Vector3.one * 0.33f;
            hubRim.color = new Color(0.10f, 0.14f, 0.24f, 0.85f);

            var hub = CreateChildSprite(rotorRoot, "TrackHub", ProceduralSprites.Circle(64, 64f), 6);
            hub.transform.localScale = Vector3.one * 0.25f;
            trackRenderers.Add(hub);

            var hubCore = CreateChildSprite(rotorRoot, "TrackHubCore", ProceduralSprites.Circle(64, 64f), 7);
            hubCore.transform.localScale = Vector3.one * 0.12f;
            filamentRenderers.Add(hubCore);

            foreach (DirMask dir in CircuitRules.CardinalDirs)
            {
                if ((baseMask & dir) == 0) continue;
                Vector2Int step = CircuitRules.StepOffset(dir);

                var rim = CreateChildSprite(rotorRoot, $"ArmRim_{dir}", ProceduralSprites.RoundedRect(64, 14, 64f), 5);
                rim.transform.localPosition = new Vector3(step.x * 0.24f, step.y * 0.24f, 0f);
                rim.transform.localScale = step.x != 0
                    ? new Vector3(0.54f, 0.28f, 1f)
                    : new Vector3(0.28f, 0.54f, 1f);
                rim.color = new Color(0.10f, 0.14f, 0.24f, 0.85f);

                var arm = CreateChildSprite(rotorRoot, $"Arm_{dir}", ProceduralSprites.RoundedRect(64, 14, 64f), 6);
                arm.transform.localPosition = new Vector3(step.x * 0.24f, step.y * 0.24f, 0f);
                arm.transform.localScale = step.x != 0
                    ? new Vector3(0.52f, 0.21f, 1f)
                    : new Vector3(0.21f, 0.52f, 1f);
                trackRenderers.Add(arm);

                var core = CreateChildSprite(rotorRoot, $"ArmCore_{dir}", ProceduralSprites.RoundedRect(64, 12, 64f), 7);
                core.transform.localPosition = new Vector3(step.x * 0.24f, step.y * 0.24f, 0f);
                core.transform.localScale = step.x != 0
                    ? new Vector3(0.50f, 0.085f, 1f)
                    : new Vector3(0.085f, 0.50f, 1f);
                filamentRenderers.Add(core);
            }
        }

        private void BuildCenterEmblem()
        {
            if (Data.kind == TileKind.Source)
            {
                Sprite sp = (theme != null && theme.nodeSource != null)
                    ? theme.nodeSource
                    : ProceduralSprites.Hexagon(128, 128f);
                centerEmblemRenderer = CreateChildSprite(rotorRoot, "SourceCore", sp, 10);
                emblemUnitScale = ComputeUnitScale(centerEmblemRenderer);
                centerEmblemRenderer.transform.localScale = emblemUnitScale * ((theme != null && theme.nodeSource != null) ? 0.84f : 0.58f);
            }
            else if (Data.kind == TileKind.Crystal)
            {
                Sprite sp = (theme != null && theme.nodeCrystalOff != null)
                    ? theme.nodeCrystalOff
                    : ProceduralSprites.Diamond(128, 0.78f, 128f);
                centerEmblemRenderer = CreateChildSprite(visualRoot, "CrystalGem", sp, 10);
                emblemUnitScale = ComputeUnitScale(centerEmblemRenderer);
                centerEmblemRenderer.transform.localScale = emblemUnitScale * ((theme != null && theme.nodeCrystalOff != null) ? 0.74f : 0.64f);
            }
            else if (Data.kind == TileKind.Overdrive)
            {
                Sprite sp = (theme != null && theme.nodeOverdrive != null)
                    ? theme.nodeOverdrive
                    : ProceduralSprites.Ring(128, 18f, 128f);
                centerEmblemRenderer = CreateChildSprite(visualRoot, "OverdriveCore", sp, 10);
                emblemUnitScale = ComputeUnitScale(centerEmblemRenderer);
                centerEmblemRenderer.transform.localScale = emblemUnitScale * ((theme != null && theme.nodeOverdrive != null) ? 0.86f : 0.56f);
            }
        }

        private void ApplyVisualState(bool immediateRotation)
        {
            if (rotorRoot != null && immediateRotation)
            {
                rotorRoot.localEulerAngles = new Vector3(0f, 0f, -90f * Data.rotation);
            }
            RefreshTrackColors();
            RefreshEmblem();
        }

        private void RefreshTrackColors()
        {
            Color trackColor;
            if (Data.kind == TileKind.Source)
            {
                trackColor = isPowered ? DominoPalette.HdrAmber(1.45f) : DominoPalette.SparkAmber;
            }
            else if (isPowered)
            {
                trackColor = isOverdrive ? DominoPalette.HdrMagenta(1.75f) : DominoPalette.HdrCyan(1.6f);
            }
            else if (hasKissingNeighbor)
            {
                trackColor = DominoPalette.TrackPreview;
            }
            else
            {
                trackColor = Data.locked ? DominoPalette.CrispFrost * 0.72f : DominoPalette.TrackGroove;
            }

            for (int i = 0; i < trackRenderers.Count; i++)
            {
                if (trackRenderers[i] != null)
                {
                    trackRenderers[i].color = trackColor;
                }
            }

            Color coreColor = isPowered
                ? DominoPalette.CrispFrost * 1.45f
                : (hasKissingNeighbor ? DominoPalette.ElectricCyan * 0.85f : new Color(0.24f, 0.31f, 0.48f, 0.55f));

            for (int i = 0; i < filamentRenderers.Count; i++)
            {
                if (filamentRenderers[i] != null)
                {
                    filamentRenderers[i].color = coreColor;
                }
            }
        }

        private void RefreshEmblem()
        {
            if (centerEmblemRenderer == null) return;

            if (Data.kind == TileKind.Source)
            {
                bool hasCustom = theme != null && theme.nodeSource != null;
                centerEmblemRenderer.color = hasCustom
                    ? (isPowered ? Color.white * 1.25f : Color.white)
                    : DominoPalette.HdrAmber(isPowered ? 1.5f : 1.15f);
            }
            else if (Data.kind == TileKind.Crystal)
            {
                if (theme != null && theme.nodeCrystalOn != null && theme.nodeCrystalOff != null)
                {
                    centerEmblemRenderer.sprite = isPowered ? theme.nodeCrystalOn : theme.nodeCrystalOff;
                    emblemUnitScale = ComputeUnitScale(centerEmblemRenderer);
                    centerEmblemRenderer.transform.localScale = emblemUnitScale * 0.74f;
                    centerEmblemRenderer.color = isPowered ? Color.white * 1.35f : Color.white;
                }
                else
                {
                    centerEmblemRenderer.color = isPowered
                        ? DominoPalette.HdrMagenta(1.8f)
                        : DominoPalette.DormantQuartz;
                }
            }
            else if (Data.kind == TileKind.Overdrive)
            {
                bool hasCustom = theme != null && theme.nodeOverdrive != null;
                centerEmblemRenderer.color = hasCustom
                    ? (isPowered ? Color.white * 1.35f : Color.white)
                    : (isPowered ? DominoPalette.HdrMagenta(1.8f) : DominoPalette.ElectricCyan);
            }
        }

        private IEnumerator RotatePopRoutine(int targetRot)
        {
            Quaternion startQ = rotorRoot != null ? rotorRoot.localRotation : Quaternion.identity;
            Quaternion endQ = Quaternion.Euler(0f, 0f, -90f * targetRot);

            yield return Ease.Tween(0.15f, t =>
            {
                float eased = Ease.OutBack(t);
                if (rotorRoot != null)
                {
                    rotorRoot.localRotation = Quaternion.SlerpUnclamped(startQ, endQ, eased);
                }
                float pop = 1f + 0.14f * Mathf.Sin(t * Mathf.PI);
                transform.localScale = baseLocalScale * pop;
            }, null, unscaled: true);

            if (rotorRoot != null) rotorRoot.localEulerAngles = new Vector3(0f, 0f, -90f * targetRot);
            transform.localScale = baseLocalScale;
            RefreshTrackColors();
            animRoutine = null;
        }

        private IEnumerator IgnitePopRoutine()
        {
            yield return Ease.Tween(0.20f, t =>
            {
                float pop = 1f + 0.22f * Mathf.Sin(t * Mathf.PI);
                transform.localScale = baseLocalScale * pop;
            }, null, unscaled: true);

            transform.localScale = baseLocalScale;
            animRoutine = null;
        }

        private IEnumerator LockedShakeRoutine()
        {
            Vector3 origin = visualRoot.localPosition;
            yield return Ease.Tween(0.16f, t =>
            {
                float damp = 1f - t;
                float x = Mathf.Sin(t * Mathf.PI * 5f) * 0.07f * damp;
                visualRoot.localPosition = new Vector3(x, 0f, 0f);
            }, null, unscaled: true);

            visualRoot.localPosition = origin;
            transform.localScale = baseLocalScale;
            animRoutine = null;
        }

        private static SpriteRenderer CreateChildSprite(Transform parent, string name, Sprite sprite, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private static Vector3 ComputeUnitScale(SpriteRenderer sr)
        {
            if (sr == null || sr.sprite == null) return Vector3.one;
            Vector2 bounds = sr.sprite.bounds.size;
            float maxAxis = Mathf.Max(bounds.x, bounds.y, 0.001f);
            float scale = 1f / maxAxis;
            return new Vector3(scale, scale, 1f);
        }

        private static void FitSpriteToUnitSquare(SpriteRenderer sr, float desiredSize)
        {
            sr.transform.localScale = ComputeUnitScale(sr) * desiredSize;
        }
    }
}
