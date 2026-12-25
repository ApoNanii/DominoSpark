using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Renders an atmospheric, low-cost 2D horology backdrop behind the Domino Spark board:
    /// reactive radial nebula glow (shifts with chapter & live charge), rotating precision
    /// clockwork rings, subtle parallax circuit grid, and ambient drifting light motes.
    /// </summary>
    public class DominoBackdropController : MonoBehaviour
    {
        [SerializeField] private DominoVisualTheme theme;

        private SpriteRenderer coreAuraRenderer;
        private SpriteRenderer topAccentAuraRenderer;
        private Transform outerRingTr;
        private Transform innerRingTr;
        private Transform gridParallaxTr;
        private ParticleSystem ambientMotes;

        private Color targetAccent = DominoPalette.ElectricCyan;
        private Color currentAccent = DominoPalette.ElectricCyan;
        private float targetChargeRatio;
        private float currentChargeRatio;
        private float surgeBoost;

        public void SetTheme(DominoVisualTheme visualTheme)
        {
            theme = visualTheme;
        }

        public void SetChapterAndCharge(int chapter, float chargeRatio)
        {
            targetAccent = DominoPalette.ChapterAccent(chapter);
            targetChargeRatio = Mathf.Clamp01(chargeRatio);
        }

        public void TriggerSurgeGlow(float intensity = 1f)
        {
            surgeBoost = Mathf.Max(surgeBoost, intensity);
        }

        private void Awake()
        {
            BuildBackdropLayers();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            currentAccent = Color.Lerp(currentAccent, targetAccent, Mathf.Clamp01(dt * 3.5f));
            currentChargeRatio = Mathf.Lerp(currentChargeRatio, targetChargeRatio, Mathf.Clamp01(dt * 5.0f));
            surgeBoost = Mathf.MoveTowards(surgeBoost, 0f, dt * 1.4f);

            float t = Time.unscaledTime;

            if (outerRingTr != null)
            {
                outerRingTr.Rotate(0f, 0f, 2.2f * dt);
            }
            if (innerRingTr != null)
            {
                innerRingTr.Rotate(0f, 0f, -3.6f * dt);
            }
            if (gridParallaxTr != null)
            {
                float px = Mathf.Sin(t * 0.22f) * 0.16f;
                float py = Mathf.Cos(t * 0.18f) * 0.12f;
                gridParallaxTr.localPosition = new Vector3(px, py, 0f);
            }

            if (coreAuraRenderer != null)
            {
                float breath = 0.88f + 0.12f * Mathf.Sin(t * 1.4f);
                float alpha = Mathf.Lerp(0.14f, 0.34f, currentChargeRatio) * breath + surgeBoost * 0.22f;
                Color c = Color.Lerp(DominoPalette.MidnightNebula, currentAccent, 0.35f + currentChargeRatio * 0.45f);
                c.a = Mathf.Clamp(alpha, 0.08f, 0.58f);
                coreAuraRenderer.color = c;
                float scale = 8.4f + currentChargeRatio * 1.2f + surgeBoost * 0.8f;
                coreAuraRenderer.transform.localScale = new Vector3(scale, scale * 1.15f, 1f);
            }

            if (topAccentAuraRenderer != null)
            {
                Color c2 = Color.Lerp(currentAccent, DominoPalette.SparkAmber, 0.35f);
                c2.a = 0.10f + 0.05f * Mathf.Sin(t * 1.1f + 1.4f) + surgeBoost * 0.10f;
                topAccentAuraRenderer.color = c2;
            }
        }

        private void BuildBackdropLayers()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }

            // 1. Deep central radial aura behind the board
            var auraGo = new GameObject("CoreNebulaAura");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.position = new Vector3(0f, 0.2f, 2f);
            coreAuraRenderer = auraGo.AddComponent<SpriteRenderer>();
            coreAuraRenderer.sprite = ProceduralSprites.SoftGlow(128, 128f);
            coreAuraRenderer.sortingOrder = -40;
            coreAuraRenderer.color = new Color(0.14f, 0.26f, 0.45f, 0.22f);
            auraGo.transform.localScale = new Vector3(8.5f, 9.6f, 1f);

            // 2. Secondary warm top-corner aura for depth separation
            var topAuraGo = new GameObject("SecondaryAura");
            topAuraGo.transform.SetParent(transform, false);
            topAuraGo.transform.position = new Vector3(-2.1f, 3.6f, 2f);
            topAccentAuraRenderer = topAuraGo.AddComponent<SpriteRenderer>();
            topAccentAuraRenderer.sprite = ProceduralSprites.SoftGlow(128, 128f);
            topAccentAuraRenderer.sortingOrder = -39;
            topAccentAuraRenderer.color = new Color(0.24f, 0.65f, 0.85f, 0.12f);
            topAuraGo.transform.localScale = new Vector3(6.2f, 6.2f, 1f);

            // 3. Subtle geometric horology rings rotating slowly behind board
            var outerGo = new GameObject("HorologyOuterRing");
            outerGo.transform.SetParent(transform, false);
            outerGo.transform.position = new Vector3(0f, 0.1f, 1.8f);
            outerRingTr = outerGo.transform;
            var outerSr = outerGo.AddComponent<SpriteRenderer>();
            outerSr.sprite = ProceduralSprites.Ring(128, 1.8f, 128f);
            outerSr.sortingOrder = -35;
            outerSr.color = new Color(0.24f, 0.40f, 0.66f, 0.16f);
            outerGo.transform.localScale = Vector3.one * 7.8f;

            // Add 12 subtle clock-dial tick marks around outer ring
            Sprite tickSp = ProceduralSprites.RoundedRect(32, 6, 32f);
            for (int i = 0; i < 12; i++)
            {
                float ang = i * 30f * Mathf.Deg2Rad;
                var tickGo = new GameObject($"DialTick_{i}");
                tickGo.transform.SetParent(outerRingTr, false);
                tickGo.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.485f, Mathf.Sin(ang) * 0.485f, 0f);
                tickGo.transform.localEulerAngles = new Vector3(0f, 0f, i * 30f);
                tickGo.transform.localScale = new Vector3(i % 3 == 0 ? 0.032f : 0.018f, 0.005f, 1f);
                var tSr = tickGo.AddComponent<SpriteRenderer>();
                tSr.sprite = tickSp;
                tSr.sortingOrder = -34;
                tSr.color = new Color(0.32f, 0.56f, 0.82f, i % 3 == 0 ? 0.28f : 0.14f);
            }

            var innerGo = new GameObject("HorologyInnerRing");
            innerGo.transform.SetParent(transform, false);
            innerGo.transform.position = new Vector3(0f, 0.1f, 1.8f);
            innerRingTr = innerGo.transform;
            var innerSr = innerGo.AddComponent<SpriteRenderer>();
            innerSr.sprite = ProceduralSprites.Ring(128, 1.5f, 128f);
            innerSr.sortingOrder = -35;
            innerSr.color = new Color(0.28f, 0.50f, 0.78f, 0.12f);
            innerGo.transform.localScale = Vector3.one * 5.9f;

            // 4. Subtle parallax circuit grid lines
            var gridGo = new GameObject("CircuitGridParallax");
            gridGo.transform.SetParent(transform, false);
            gridParallaxTr = gridGo.transform;
            Color gridCol = new Color(0.18f, 0.28f, 0.48f, 0.13f);
            for (int x = -3; x <= 3; x++)
            {
                var lineGo = new GameObject($"GridV_{x}");
                lineGo.transform.SetParent(gridParallaxTr, false);
                lineGo.transform.localPosition = new Vector3(x * 1.15f, 0f, 1.9f);
                lineGo.transform.localScale = new Vector3(0.014f, 12.5f, 1f);
                var sr = lineGo.AddComponent<SpriteRenderer>();
                sr.sprite = tickSp;
                sr.sortingOrder = -37;
                sr.color = gridCol;
            }
            for (int y = -5; y <= 5; y++)
            {
                var lineGo = new GameObject($"GridH_{y}");
                lineGo.transform.SetParent(gridParallaxTr, false);
                lineGo.transform.localPosition = new Vector3(0f, y * 1.15f, 1.9f);
                lineGo.transform.localScale = new Vector3(8.5f, 0.014f, 1f);
                var sr = lineGo.AddComponent<SpriteRenderer>();
                sr.sprite = tickSp;
                sr.sortingOrder = -37;
                sr.color = gridCol;
            }

            // 5. Slow-drifting ambient light motes (vfx.md recipe)
            BuildAmbientMotes();
        }

        private void BuildAmbientMotes()
        {
            var go = new GameObject("AmbientMotes");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 0f, 1.2f);

            ambientMotes = go.AddComponent<ParticleSystem>();
            var psRenderer = go.GetComponent<ParticleSystemRenderer>();
            psRenderer.sortingOrder = -20;
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                psRenderer.sharedMaterial = new Material(sh);
            }

            Sprite moteSprite = (theme != null && theme.fxSparkStar != null)
                ? theme.fxSparkStar
                : ProceduralSprites.SoftGlow(64, 64f);

            var texSheet = ambientMotes.textureSheetAnimation;
            texSheet.enabled = true;
            texSheet.mode = ParticleSystemAnimationMode.Sprites;
            texSheet.AddSprite(moteSprite);

            ambientMotes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ambientMotes.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = 24;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.10f, 0.28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(DominoPalette.ElectricCyan.r, DominoPalette.ElectricCyan.g, DominoPalette.ElectricCyan.b, 0.34f),
                new Color(DominoPalette.SparkAmber.r, DominoPalette.SparkAmber.g, DominoPalette.SparkAmber.b, 0.28f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;

            var emission = ambientMotes.emission;
            emission.rateOverTime = 3.2f;

            var shape = ambientMotes.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6.4f, 10.6f, 0.1f);

            var colorOverLife = ambientMotes.colorOverLifetime;
            colorOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.85f, 0.25f),
                    new GradientAlphaKey(0.85f, 0.75f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLife.color = grad;

            ambientMotes.Play();
        }
    }
}
