using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Renders an interactive 2D Domino Spark tile using Nano Banana sprites + precision machined tracks,
    /// supporting real-time live energy flow, independent Bridge N-S / E-W lighting, Quantum Portal vortexes,
    /// Crystal sockets, tactile press squash, specular gleam, and domino wave entrances.
    /// </summary>
    public class TileView : MonoBehaviour
    {
        public int GridX { get; private set; }
        public int GridY { get; private set; }
        public CellData Data { get; private set; }

        private DominoVisualTheme theme;
        private Transform visualRoot;
        private Transform rotorRoot;
        private SpriteRenderer underglowRenderer;
        private SpriteRenderer bevelRenderer;
        private SpriteRenderer bodyRenderer;
        private SpriteRenderer specularFlashRenderer;
        private SpriteRenderer centerEmblemRenderer;
        private SpriteRenderer crystalAuraRenderer;
        private SpriteRenderer hintRingRenderer;

        private readonly List<SpriteRenderer> trackRenderers = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> filamentRenderers = new List<SpriteRenderer>();

        // Separate track lists for insulated Bridge overpass (NS) vs underpass (EW)
        private readonly List<SpriteRenderer> bridgeNsTracks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> bridgeNsFilaments = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> bridgeEwTracks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> bridgeEwFilaments = new List<SpriteRenderer>();

        private Vector3 baseLocalScale = Vector3.one;
        private Vector3 emblemUnitScale = Vector3.one;
        private Coroutine animRoutine;
        private Coroutine flashRoutine;
        private Coroutine entranceRoutine;

        private bool isLive;
        private bool isLiveOverdrive;
        private bool isCascadePowered;
        private bool isCascadeOverdrive;
        private bool bridgeLiveNs;
        private bool bridgeOverNs;
        private bool bridgeLiveEw;
        private bool bridgeOverEw;
        private bool hasKissingNeighbor;
        private bool isPressed;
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

            isLive = false;
            isLiveOverdrive = false;
            isCascadePowered = false;
            isCascadeOverdrive = false;
            bridgeLiveNs = false;
            bridgeOverNs = false;
            bridgeLiveEw = false;
            bridgeOverEw = false;
            isPressed = false;

            BuildHierarchy();
            ApplyVisualState(immediateRotation: true);
        }

        public void PlayEntrancePop(float delay)
        {
            if (Data.kind == TileKind.Empty) return;
            if (entranceRoutine != null) StopCoroutine(entranceRoutine);
            entranceRoutine = StartCoroutine(EntrancePopRoutine(delay));
        }

        public void SetPressed(bool pressed)
        {
            if (isPressed == pressed || !Data.IsRotatable) return;
            isPressed = pressed;
            if (animRoutine == null)
            {
                transform.localScale = pressed ? baseLocalScale * 0.92f : baseLocalScale;
            }
        }

        public void UpdateData(CellData newData, bool animateRotation)
        {
            int prevRot = Data.rotation;
            Data = newData;
            isPressed = false;

            if (animateRotation && prevRot != Data.rotation)
            {
                if (animRoutine != null) StopCoroutine(animRoutine);
                animRoutine = StartCoroutine(RotatePopRoutine(Data.rotation));
                TriggerSpecularFlash(DominoPalette.CrispFrost, 0.30f);
            }
            else
            {
                ApplyVisualState(immediateRotation: true);
            }
        }

        public void SetPreviewAlignment(bool kissing)
        {
            hasKissingNeighbor = kissing;
            RefreshTrackColors();
        }

        /// <summary>
        /// Real-time live energy state updated immediately after every rotation while playing.
        /// </summary>
        public void SetLiveCircuitState(
            bool live,
            bool overdrive,
            bool bNsLive = false,
            bool bNsOver = false,
            bool bEwLive = false,
            bool bEwOver = false)
        {
            bool newlyLit = live && !isLive;
            isLive = live;
            isLiveOverdrive = overdrive;
            bridgeLiveNs = bNsLive;
            bridgeOverNs = bNsOver;
            bridgeLiveEw = bEwLive;
            bridgeOverEw = bEwOver;

            RefreshTrackColors();
            RefreshEmblem();
            RefreshUnderglow();

            if (newlyLit && Data.kind == TileKind.Crystal && animRoutine == null && gameObject.activeInHierarchy)
            {
                animRoutine = StartCoroutine(SubtleChargePopRoutine());
            }
        }

        /// <summary>
        /// Full Domino Spark cascade ignition state (overrides live glow with intense HDR surge).
        /// </summary>
        public void SetPoweredState(bool powered, bool overdrive, bool animateIgnite = false, int bridgeLane = 0)
        {
            isCascadePowered = powered;
            isCascadeOverdrive = overdrive;

            if (Data.kind == TileKind.Bridge)
            {
                if (!powered)
                {
                    bridgeLiveNs = false;
                    bridgeOverNs = false;
                    bridgeLiveEw = false;
                    bridgeOverEw = false;
                }
                else if (bridgeLane == 1)
                {
                    bridgeLiveNs = true;
                    bridgeOverNs = overdrive;
                }
                else if (bridgeLane == 2)
                {
                    bridgeLiveEw = true;
                    bridgeOverEw = overdrive;
                }
            }

            RefreshTrackColors();
            RefreshEmblem();
            RefreshUnderglow();

            if (animateIgnite && powered && gameObject.activeInHierarchy)
            {
                if (animRoutine != null) StopCoroutine(animRoutine);
                animRoutine = StartCoroutine(IgnitePopRoutine());
                TriggerSpecularFlash(overdrive ? DominoPalette.OverdriveMagenta : DominoPalette.ElectricCyan, 0.42f);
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
            float t = Time.unscaledTime;

            if (centerEmblemRenderer != null)
            {
                if (Data.kind == TileKind.Source)
                {
                    float baseSize = (theme != null && theme.nodeSource != null) ? 0.86f : 0.60f;
                    float pulse = 1f + (isCascadePowered ? 0.08f : 0.045f) * Mathf.Sin(t * 4.0f + idlePhase);
                    centerEmblemRenderer.transform.localScale = emblemUnitScale * (baseSize * pulse);
                }
                else if (Data.kind == TileKind.Crystal)
                {
                    bool lit = isCascadePowered || isLive;
                    float baseSize = (theme != null && theme.nodeCrystalOff != null) ? 0.72f : 0.62f;
                    float speed = isCascadePowered ? 5.2f : (isLive ? 3.8f : 2.6f);
                    float amp = isCascadePowered ? 0.085f : (isLive ? 0.055f : 0.025f);
                    float bob = 1f + amp * Mathf.Sin(t * speed + idlePhase);
                    centerEmblemRenderer.transform.localScale = emblemUnitScale * (baseSize * bob);

                    if (crystalAuraRenderer != null && crystalAuraRenderer.gameObject.activeSelf)
                    {
                        crystalAuraRenderer.transform.Rotate(0f, 0f, (lit ? 42f : 12f) * Time.unscaledDeltaTime);
                    }
                }
                else if (Data.kind == TileKind.Overdrive)
                {
                    float pulse = 1f + ((isCascadePowered || isLive) ? 0.075f : 0.04f) * Mathf.Sin(t * 4.6f + idlePhase);
                    float sz = (theme != null && theme.nodeOverdrive != null) ? 0.86f : 0.56f;
                    centerEmblemRenderer.transform.localScale = emblemUnitScale * (sz * pulse);
                    if (theme == null || theme.nodeOverdrive == null)
                    {
                        centerEmblemRenderer.transform.Rotate(0f, 0f, -42f * Time.unscaledDeltaTime);
                    }
                }
                else if (Data.kind == TileKind.Portal)
                {
                    float rotSpeed = (isCascadePowered || isLive) ? -95f : -36f;
                    centerEmblemRenderer.transform.Rotate(0f, 0f, rotSpeed * Time.unscaledDeltaTime);
                    float pulse = 1f + ((isCascadePowered || isLive) ? 0.08f : 0.045f) * Mathf.Sin(t * 4.5f + idlePhase);
                    centerEmblemRenderer.transform.localScale = emblemUnitScale * (0.86f * pulse);
                }
            }

            if (underglowRenderer != null && underglowRenderer.gameObject.activeSelf)
            {
                float breath = 1f + 0.08f * Mathf.Sin(t * 4.2f + idlePhase);
                underglowRenderer.transform.localScale = Vector3.one * (1.38f * breath);
            }

            if (hintRingRenderer != null && hintRingRenderer.gameObject.activeSelf)
            {
                float s = 1.01f + 0.03f * Mathf.Sin(t * 6.5f);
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
            bridgeNsTracks.Clear();
            bridgeNsFilaments.Clear();
            bridgeEwTracks.Clear();
            bridgeEwFilaments.Clear();
            crystalAuraRenderer = null;
            centerEmblemRenderer = null;
            underglowRenderer = null;
            specularFlashRenderer = null;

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

            // Soft radial underglow behind active/live tiles
            underglowRenderer = CreateChildSprite(visualRoot, "LiveUnderglow", ProceduralSprites.SoftGlow(128, 128f), 0);
            underglowRenderer.transform.localScale = Vector3.one * 1.38f;
            underglowRenderer.gameObject.SetActive(false);

            // Recessed bevel shadow
            bevelRenderer = CreateChildSprite(visualRoot, "Bevel", ProceduralSprites.RoundedRect(128, 26, 128f), 1);
            bevelRenderer.transform.localPosition = new Vector3(0f, -0.055f, 0f);

            // Choose Nano Banana tile body sprite
            Sprite bodySprite = ProceduralSprites.RoundedRect(128, 26, 128f);
            bool usingCustomBody = false;
            if (theme != null)
            {
                if (Data.kind == TileKind.Bridge && theme.nodeBridge != null)
                {
                    bodySprite = theme.nodeBridge;
                    usingCustomBody = true;
                }
                else if (Data.kind == TileKind.Crystal && theme.tileCrystalSocket != null)
                {
                    bodySprite = theme.tileCrystalSocket;
                    usingCustomBody = true;
                }
                else if (Data.kind == TileKind.Portal && theme.tileCrystalSocket != null)
                {
                    bodySprite = theme.tileCrystalSocket;
                    usingCustomBody = true;
                }
                else if (Data.locked && Data.kind != TileKind.Source && Data.kind != TileKind.Crystal &&
                         Data.kind != TileKind.Overdrive && theme.tileLocked != null)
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
                bevelRenderer.color = new Color(0.03f, 0.05f, 0.10f, 0.62f);
            }
            else if (Data.kind == TileKind.Source || Data.kind == TileKind.Crystal ||
                     Data.kind == TileKind.Overdrive || Data.kind == TileKind.Portal)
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

            // Specular gleam flash overlay (triggers on tap & ignition)
            specularFlashRenderer = CreateChildSprite(visualRoot, "SpecularFlash", ProceduralSprites.RoundedRect(128, 26, 128f), 14);
            specularFlashRenderer.color = new Color(1f, 1f, 1f, 0f);
            specularFlashRenderer.transform.localScale = Vector3.one * 0.96f;

            // Sleek square rounded hint outline hugging tile edges cleanly
            hintRingRenderer = CreateChildSprite(visualRoot, "HintHalo", ProceduralSprites.RoundedOutline(128, 26, 4.5f, 128f), 18);
            hintRingRenderer.color = DominoPalette.HdrCyan(1.40f);
            hintRingRenderer.gameObject.SetActive(false);

            // Rotor holds directional arms at base rotation (0), rotated by -90 * Data.rotation
            var rotorGo = new GameObject("Rotor");
            rotorGo.transform.SetParent(visualRoot, false);
            rotorRoot = rotorGo.transform;

            if (Data.kind == TileKind.Bridge)
            {
                BuildBridgeTracks();
            }
            else
            {
                BuildTrackArms();
            }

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

        private void BuildBridgeTracks()
        {
            // Horizontal underpass (E-W): split left & right so it visibly passes UNDER the vertical arch
            float[] ewOffsets = { -0.34f, 0.34f };
            foreach (float xOff in ewOffsets)
            {
                var tr = CreateChildSprite(rotorRoot, $"BridgeEW_{xOff}", ProceduralSprites.RoundedRect(64, 10, 64f), 4);
                tr.transform.localPosition = new Vector3(xOff, 0f, 0f);
                tr.transform.localScale = new Vector3(0.32f, 0.16f, 1f);
                bridgeEwTracks.Add(tr);

                var fil = CreateChildSprite(rotorRoot, $"BridgeEWCore_{xOff}", ProceduralSprites.RoundedRect(64, 8, 64f), 5);
                fil.transform.localPosition = new Vector3(xOff, 0f, 0f);
                fil.transform.localScale = new Vector3(0.32f, 0.065f, 1f);
                bridgeEwFilaments.Add(fil);
            }

            // If fallback without custom Nano Banana bridge sprite, draw raised ceramic bridge body
            if (theme == null || theme.nodeBridge == null)
            {
                var arch = CreateChildSprite(rotorRoot, "BridgeArchFallback", ProceduralSprites.RoundedRect(64, 12, 64f), 6);
                arch.transform.localScale = new Vector3(0.38f, 1.0f, 1f);
                arch.color = DominoPalette.MatteCeramic;

                var railL = CreateChildSprite(rotorRoot, "BridgeRailL", ProceduralSprites.RoundedRect(32, 6, 32f), 7);
                railL.transform.localPosition = new Vector3(-0.18f, 0f, 0f);
                railL.transform.localScale = new Vector3(0.05f, 1.0f, 1f);
                railL.color = DominoPalette.LockedBronze;

                var railR = CreateChildSprite(rotorRoot, "BridgeRailR", ProceduralSprites.RoundedRect(32, 6, 32f), 7);
                railR.transform.localPosition = new Vector3(0.18f, 0f, 0f);
                railR.transform.localScale = new Vector3(0.05f, 1.0f, 1f);
                railR.color = DominoPalette.LockedBronze;
            }

            // Vertical overpass (N-S) glowing channel running continuously along center of the raised arch
            var nsTrack = CreateChildSprite(rotorRoot, "BridgeNS", ProceduralSprites.RoundedRect(64, 10, 64f), 8);
            nsTrack.transform.localScale = new Vector3(0.13f, 0.98f, 1f);
            bridgeNsTracks.Add(nsTrack);

            var nsCore = CreateChildSprite(rotorRoot, "BridgeNSCore", ProceduralSprites.RoundedRect(64, 8, 64f), 9);
            nsCore.transform.localScale = new Vector3(0.055f, 0.98f, 1f);
            bridgeNsFilaments.Add(nsCore);
        }

        private void BuildTrackArms()
        {
            if (Data.kind == TileKind.Crystal || Data.kind == TileKind.Empty || Data.kind == TileKind.Portal)
            {
                return;
            }

            if (Data.kind == TileKind.Source && theme != null && theme.nodeSource != null)
            {
                var tip = CreateChildSprite(rotorRoot, "SourceTip", ProceduralSprites.RoundedRect(64, 14, 64f), 9);
                tip.transform.localPosition = new Vector3(0f, 0.42f, 0f);
                tip.transform.localScale = new Vector3(0.13f, 0.16f, 1f);
                trackRenderers.Add(tip);
                return;
            }

            DirMask baseMask = CircuitRules.BaseMask(Data.kind);

            var hubRim = CreateChildSprite(rotorRoot, "TrackHubRim", ProceduralSprites.Circle(64, 64f), 5);
            hubRim.transform.localScale = Vector3.one * 0.33f;
            hubRim.color = new Color(0.09f, 0.13f, 0.23f, 0.88f);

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
                rim.color = new Color(0.09f, 0.13f, 0.23f, 0.88f);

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
                centerEmblemRenderer.transform.localScale = emblemUnitScale * ((theme != null && theme.nodeSource != null) ? 0.86f : 0.60f);
            }
            else if (Data.kind == TileKind.Crystal)
            {
                crystalAuraRenderer = CreateChildSprite(visualRoot, "CrystalAuraRing", ProceduralSprites.Ring(128, 6f, 128f), 9);
                crystalAuraRenderer.transform.localScale = Vector3.one * 0.82f;
                crystalAuraRenderer.color = new Color(DominoPalette.ElectricCyan.r, DominoPalette.ElectricCyan.g, DominoPalette.ElectricCyan.b, 0.25f);
                crystalAuraRenderer.gameObject.SetActive(false);

                Sprite sp = (theme != null && theme.nodeCrystalOff != null)
                    ? theme.nodeCrystalOff
                    : ProceduralSprites.Diamond(128, 0.78f, 128f);
                centerEmblemRenderer = CreateChildSprite(visualRoot, "CrystalGem", sp, 10);
                emblemUnitScale = ComputeUnitScale(centerEmblemRenderer);
                centerEmblemRenderer.transform.localScale = emblemUnitScale * ((theme != null && theme.nodeCrystalOff != null) ? 0.72f : 0.62f);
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
            else if (Data.kind == TileKind.Portal)
            {
                Sprite sp = (theme != null && theme.nodePortal != null)
                    ? theme.nodePortal
                    : ProceduralSprites.Ring(128, 18f, 128f);
                centerEmblemRenderer = CreateChildSprite(visualRoot, "PortalCore", sp, 10);
                emblemUnitScale = ComputeUnitScale(centerEmblemRenderer);
                centerEmblemRenderer.transform.localScale = emblemUnitScale * 0.86f;

                // Subtle channel indicator ring (Violet vs Emerald for double-portal levels)
                var ring = CreateChildSprite(visualRoot, "PortalChannelRing", ProceduralSprites.Ring(128, 6f, 128f), 11);
                ring.transform.localScale = Vector3.one * 0.94f;
                ring.color = DominoPalette.PortalColor(Data.portalChannel, hdr: true);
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
            RefreshUnderglow();
        }

        private void RefreshTrackColors()
        {
            if (Data.kind == TileKind.Bridge)
            {
                RefreshBridgeLaneColors(bridgeNsTracks, bridgeNsFilaments, bridgeLiveNs, bridgeOverNs);
                RefreshBridgeLaneColors(bridgeEwTracks, bridgeEwFilaments, bridgeLiveEw, bridgeOverEw);
                return;
            }

            Color trackColor;
            Color coreColor;

            if (Data.kind == TileKind.Source)
            {
                trackColor = isCascadePowered ? DominoPalette.HdrAmber(1.65f) : DominoPalette.HdrAmber(1.20f);
                coreColor = DominoPalette.CrispFrost * 1.4f;
            }
            else if (isCascadePowered)
            {
                trackColor = isCascadeOverdrive ? DominoPalette.HdrMagenta(1.85f) : DominoPalette.HdrCyan(1.70f);
                coreColor = DominoPalette.CrispFrost * 1.55f;
            }
            else if (isLive)
            {
                trackColor = isLiveOverdrive ? DominoPalette.HdrMagenta(1.38f) : DominoPalette.HdrCyan(1.26f);
                coreColor = DominoPalette.CrispFrost * 1.25f;
            }
            else if (hasKissingNeighbor)
            {
                trackColor = DominoPalette.TrackPreview;
                coreColor = DominoPalette.ElectricCyan * 0.65f;
            }
            else
            {
                trackColor = Data.locked ? DominoPalette.CrispFrost * 0.68f : DominoPalette.TrackGroove;
                coreColor = new Color(0.22f, 0.29f, 0.45f, 0.50f);
            }

            for (int i = 0; i < trackRenderers.Count; i++)
            {
                if (trackRenderers[i] != null) trackRenderers[i].color = trackColor;
            }
            for (int i = 0; i < filamentRenderers.Count; i++)
            {
                if (filamentRenderers[i] != null) filamentRenderers[i].color = coreColor;
            }
        }

        private void RefreshBridgeLaneColors(List<SpriteRenderer> tracks, List<SpriteRenderer> filaments, bool active, bool over)
        {
            Color tc = active
                ? (over
                    ? DominoPalette.HdrMagenta(isCascadePowered ? 1.85f : 1.38f)
                    : DominoPalette.HdrCyan(isCascadePowered ? 1.70f : 1.28f))
                : new Color(0.17f, 0.24f, 0.39f, 0.90f);

            Color fc = active
                ? DominoPalette.CrispFrost * (isCascadePowered ? 1.5f : 1.2f)
                : new Color(0.22f, 0.34f, 0.50f, 0.42f);

            for (int i = 0; i < tracks.Count; i++)
                if (tracks[i] != null) tracks[i].color = tc;
            for (int i = 0; i < filaments.Count; i++)
                if (filaments[i] != null) filaments[i].color = fc;
        }

        private void RefreshEmblem()
        {
            if (centerEmblemRenderer == null) return;

            bool lit = isCascadePowered || isLive;
            bool over = isCascadePowered ? isCascadeOverdrive : isLiveOverdrive;

            if (Data.kind == TileKind.Source)
            {
                bool hasCustom = theme != null && theme.nodeSource != null;
                centerEmblemRenderer.color = hasCustom
                    ? (isCascadePowered ? Color.white * 1.35f : Color.white * 1.08f)
                    : DominoPalette.HdrAmber(isCascadePowered ? 1.6f : 1.2f);
            }
            else if (Data.kind == TileKind.Crystal)
            {
                if (crystalAuraRenderer != null)
                {
                    crystalAuraRenderer.gameObject.SetActive(lit);
                    if (lit)
                    {
                        crystalAuraRenderer.color = over
                            ? DominoPalette.HdrMagenta(isCascadePowered ? 1.75f : 1.25f)
                            : DominoPalette.HdrCyan(isCascadePowered ? 1.65f : 1.15f);
                    }
                }

                if (theme != null && theme.nodeCrystalOn != null && theme.nodeCrystalOff != null)
                {
                    centerEmblemRenderer.sprite = lit ? theme.nodeCrystalOn : theme.nodeCrystalOff;
                    emblemUnitScale = ComputeUnitScale(centerEmblemRenderer);
                    centerEmblemRenderer.transform.localScale = emblemUnitScale * 0.72f;
                    centerEmblemRenderer.color = isCascadePowered
                        ? Color.white * 1.42f
                        : (isLive ? Color.white * 1.18f : Color.white);
                }
                else
                {
                    centerEmblemRenderer.color = lit
                        ? DominoPalette.HdrMagenta(isCascadePowered ? 1.85f : 1.35f)
                        : DominoPalette.DormantQuartz;
                }
            }
            else if (Data.kind == TileKind.Overdrive)
            {
                bool hasCustom = theme != null && theme.nodeOverdrive != null;
                centerEmblemRenderer.color = hasCustom
                    ? (isCascadePowered ? Color.white * 1.42f : (isLive ? Color.white * 1.22f : Color.white))
                    : (lit ? DominoPalette.HdrMagenta(1.8f) : DominoPalette.ElectricCyan);
            }
            else if (Data.kind == TileKind.Portal)
            {
                bool hasCustom = theme != null && theme.nodePortal != null;
                Color tint = Data.portalChannel == 2
                    ? new Color(0.68f, 1.0f, 0.88f, 1f)
                    : Color.white;
                float mult = isCascadePowered ? 1.45f : (isLive ? 1.22f : 1.0f);
                centerEmblemRenderer.color = hasCustom
                    ? tint * mult
                    : DominoPalette.PortalColor(Data.portalChannel, hdr: lit);
            }
        }

        private void RefreshUnderglow()
        {
            if (underglowRenderer == null) return;

            bool anyLit = isCascadePowered || isLive || bridgeLiveNs || bridgeLiveEw ||
                          Data.kind == TileKind.Source || Data.kind == TileKind.Portal;
            underglowRenderer.gameObject.SetActive(anyLit);
            if (!anyLit) return;

            Color c;
            if (Data.kind == TileKind.Source)
            {
                c = DominoPalette.SparkAmber;
                c.a = isCascadePowered ? 0.58f : 0.34f;
            }
            else if (Data.kind == TileKind.Portal)
            {
                c = DominoPalette.PortalColor(Data.portalChannel, hdr: false);
                c.a = (isCascadePowered || isLive) ? 0.56f : 0.28f;
            }
            else
            {
                bool over = isCascadePowered ? isCascadeOverdrive : (isLiveOverdrive || bridgeOverNs || bridgeOverEw);
                c = over ? DominoPalette.OverdriveMagenta : DominoPalette.ElectricCyan;
                c.a = isCascadePowered ? 0.54f : 0.28f;
            }
            underglowRenderer.color = c;
        }

        private void TriggerSpecularFlash(Color flashColor, float peakAlpha)
        {
            if (specularFlashRenderer == null || !gameObject.activeInHierarchy) return;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(SpecularFlashRoutine(flashColor, peakAlpha));
        }

        private IEnumerator SpecularFlashRoutine(Color flashColor, float peakAlpha)
        {
            yield return Ease.Tween(0.18f, t =>
            {
                if (specularFlashRenderer == null) return;
                Color c = flashColor;
                c.a = peakAlpha * (1f - Ease.OutCubic(t));
                specularFlashRenderer.color = c;
            }, null, unscaled: true);
            if (specularFlashRenderer != null) specularFlashRenderer.color = new Color(1f, 1f, 1f, 0f);
            flashRoutine = null;
        }

        private IEnumerator EntrancePopRoutine(float delay)
        {
            transform.localScale = Vector3.zero;
            if (delay > 0f)
            {
                yield return new WaitForSecondsRealtime(delay);
            }
            yield return Ease.Tween(0.24f, t =>
            {
                transform.localScale = baseLocalScale * Ease.OutBack(t);
            }, null, unscaled: true);
            transform.localScale = baseLocalScale;
            entranceRoutine = null;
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
                float pop = 1f + 0.13f * Mathf.Sin(t * Mathf.PI);
                transform.localScale = baseLocalScale * pop;
            }, null, unscaled: true);

            if (rotorRoot != null) rotorRoot.localEulerAngles = new Vector3(0f, 0f, -90f * targetRot);
            transform.localScale = baseLocalScale;
            RefreshTrackColors();
            animRoutine = null;
        }

        private IEnumerator SubtleChargePopRoutine()
        {
            yield return Ease.Tween(0.16f, t =>
            {
                float pop = 1f + 0.14f * Mathf.Sin(t * Mathf.PI);
                transform.localScale = baseLocalScale * pop;
            }, null, unscaled: true);
            transform.localScale = baseLocalScale;
            animRoutine = null;
        }

        private IEnumerator IgnitePopRoutine()
        {
            yield return Ease.Tween(0.22f, t =>
            {
                float pop = 1f + 0.24f * Mathf.Sin(t * Mathf.PI);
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
                float x = Mathf.Sin(t * Mathf.PI * 5f) * 0.075f * damp;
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
