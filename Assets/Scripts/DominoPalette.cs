using System.Collections.Generic;
using UnityEngine;

namespace DominoSpark
{
    /// <summary>
    /// Fixed Art Bible color tokens and procedural primitive sprite factory
    /// (used for geometric accents, glowing halos, UI frames, and fallbacks under Nano Banana sprites).
    /// </summary>
    public static class DominoPalette
    {
        public static readonly Color SlateNight       = Hex("#0D1322");
        public static readonly Color MidnightNebula   = Hex("#15203B");
        public static readonly Color DeepChassis      = Hex("#1C2947");
        public static readonly Color EmptySlot        = Hex("#131C32");
        public static readonly Color MatteCeramic     = Hex("#EDF2FA");
        public static readonly Color CeramicBevel     = Hex("#C5D2E8");
        public static readonly Color LockedSlate      = Hex("#2A3654");
        public static readonly Color LockedBronze     = Hex("#D49B63");
        public static readonly Color TrackGroove      = Hex("#232E4B");
        public static readonly Color TrackPreview     = Hex("#2A6F93");
        public static readonly Color TrackLiveCyan    = Hex("#2ED4F5");
        public static readonly Color SparkAmber       = Hex("#FFB347");
        public static readonly Color ElectricCyan     = Hex("#3BE8FF");
        public static readonly Color OverdriveMagenta = Hex("#FF4D8D");
        public static readonly Color PortalViolet     = Hex("#A970FF");
        public static readonly Color PortalEmerald    = Hex("#36F0B6");
        public static readonly Color StreakFlame      = Hex("#FF7B3D");
        public static readonly Color DormantQuartz    = Hex("#4A587E");
        public static readonly Color StarGold         = Hex("#FFC947");
        public static readonly Color CrispFrost       = Hex("#F4F7FF");
        public static readonly Color MutedText        = Hex("#92A3C9");
        public static readonly Color CardSurface      = Hex("#17223D");
        public static readonly Color CardElevated     = Hex("#1F2E52");
        public static readonly Color CardBorder       = Hex("#344B7D");
        public static readonly Color ScrimDark        = new Color(0.04f, 0.06f, 0.13f, 0.84f);

        // HDR glow multipliers for URP Bloom
        public static Color HdrCyan(float intensity = 1.65f)    => ElectricCyan * intensity;
        public static Color HdrMagenta(float intensity = 1.85f) => OverdriveMagenta * intensity;
        public static Color HdrAmber(float intensity = 1.55f)   => SparkAmber * intensity;
        public static Color HdrViolet(float intensity = 1.75f)  => PortalViolet * intensity;
        public static Color HdrEmerald(float intensity = 1.65f) => PortalEmerald * intensity;
        public static Color HdrGold(float intensity = 1.50f)    => StarGold * intensity;

        public static Color ChapterAccent(int chapter)
        {
            switch (chapter)
            {
                case 1:  return ElectricCyan;
                case 2:  return OverdriveMagenta;
                case 3:  return SparkAmber;
                case 4:  return PortalViolet;
                default: return PortalEmerald;
            }
        }

        public static string ChapterName(int chapter)
        {
            switch (chapter)
            {
                case 1:  return "CHAPITRE I · HORLOGERIE";
                case 2:  return "CHAPITRE II · SURCHARGE";
                case 3:  return "CHAPITRE III · VIADUCS";
                case 4:  return "CHAPITRE IV · SINGULARITÉ";
                default: return "MODE INFINI · NOVA";
            }
        }

        public static Color PortalColor(int channel, bool hdr = false)
        {
            if (channel == 2)
            {
                return hdr ? HdrEmerald(1.70f) : PortalEmerald;
            }
            return hdr ? HdrViolet(1.75f) : PortalViolet;
        }

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                return c;
            }
            return Color.white;
        }
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ProceduralSprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite RoundedRect(int size = 128, int radius = 24, float ppu = 128f)
        {
            string key = $"rr_{size}_{radius}_{ppu}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            float r = radius;
            float half = size * 0.5f;
            float box = half - r - 1.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - box, 0f);
                    float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - box, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            Cache[key] = s;
            return s;
        }

        public static Sprite RoundedOutline(int size = 128, int radius = 24, float thickness = 4f, float ppu = 128f)
        {
            string key = $"rro_{size}_{radius}_{thickness}_{ppu}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            float r = radius;
            float half = size * 0.5f;
            float box = half - r - 1.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - box, 0f);
                    float dy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - box, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    float outerA = Mathf.Clamp01(0.5f - dist);
                    float innerA = Mathf.Clamp01(0.5f + (dist + thickness));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, outerA * innerA);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            Cache[key] = s;
            return s;
        }

        public static Sprite Circle(int size = 128, float ppu = 128f)
        {
            string key = $"circle_{size}_{ppu}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float rad = half - 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) - rad;
                    float a = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
            Cache[key] = s;
            return s;
        }

        public static Sprite SoftGlow(int size = 128, float ppu = 128f)
        {
            string key = $"glow_{size}_{ppu}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    float falloff = Mathf.Clamp01(1f - dist);
                    float a = falloff * falloff * (3f - 2f * falloff) * falloff;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
            Cache[key] = s;
            return s;
        }

        public static Sprite Ring(int size = 128, float thickness = 10f, float ppu = 128f)
        {
            string key = $"ring_{size}_{thickness}_{ppu}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float outer = half - 2f;
            float inner = outer - thickness;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half));
                    float aOuter = Mathf.Clamp01(0.5f - (dist - outer));
                    float aInner = Mathf.Clamp01(0.5f + (dist - inner));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, aOuter * aInner);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
            Cache[key] = s;
            return s;
        }

        public static Sprite Diamond(int size = 128, float aspectX = 0.75f, float ppu = 128f)
        {
            string key = $"diamond_{size}_{aspectX}_{ppu}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float rad = half - 3f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs(x + 0.5f - half) / aspectX;
                    float ny = Mathf.Abs(y + 0.5f - half);
                    float d = (nx + ny) - rad;
                    float a = Mathf.Clamp01(0.6f - d * 0.75f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
            Cache[key] = s;
            return s;
        }

        public static Sprite Hexagon(int size = 128, float ppu = 128f)
        {
            string key = $"hex_{size}_{ppu}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float rad = half - 3f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);
                    float d = Mathf.Max(px * 0.8660254f + py * 0.5f, py) - rad * 0.8660254f;
                    float a = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
            Cache[key] = s;
            return s;
        }

        public static Sprite Star5(int size = 128, float ppu = 128f)
        {
            string key = $"star5_{size}_{ppu}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float r = (i % 2 == 0) ? (half - 4f) : (half - 4f) * 0.44f;
                float ang = i * Mathf.PI / 5f + Mathf.PI * 0.5f;
                pts[i] = new Vector2(half + Mathf.Cos(ang) * r, half + Mathf.Sin(ang) * r);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = PointInPolygon(p, pts);
                    float minEdge = MinEdgeDistance(p, pts);
                    float signedDist = inside ? -minEdge : minEdge;
                    float a = Mathf.Clamp01(0.5f - signedDist);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
            Cache[key] = s;
            return s;
        }

        public static Sprite PointerCursor(int size = 128, float ppu = 128f)
        {
            string key = $"cursor_{size}_{ppu}";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            var poly = new[]
            {
                new Vector2(size * 0.24f, size * 0.88f),
                new Vector2(size * 0.24f, size * 0.22f),
                new Vector2(size * 0.44f, size * 0.39f),
                new Vector2(size * 0.59f, size * 0.14f),
                new Vector2(size * 0.71f, size * 0.21f),
                new Vector2(size * 0.56f, size * 0.45f),
                new Vector2(size * 0.80f, size * 0.47f)
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = PointInPolygon(p, poly);
                    float minEdge = MinEdgeDistance(p, poly);
                    float signedDist = inside ? -minEdge : minEdge;
                    float a = Mathf.Clamp01(0.5f - signedDist);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.24f, 0.88f), ppu);
            Cache[key] = s;
            return s;
        }

        private static bool PointInPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                    (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y + 1e-6f) + poly[i].x))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static float MinEdgeDistance(Vector2 p, Vector2[] poly)
        {
            float best = float.MaxValue;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i];
                Vector2 b = poly[(i + 1) % poly.Length];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / (ab.sqrMagnitude + 1e-6f));
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) best = d;
            }
            return best;
        }
    }
}
