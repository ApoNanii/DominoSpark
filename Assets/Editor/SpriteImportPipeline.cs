using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor
{
    /// <summary>
    /// Automatically configures imported Nano Banana sprites in Assets/Sprites/
    /// and strips solid white backgrounds from Assets/Sprites/Raw/ with de-spill + tight square auto-crop.
    /// </summary>
    public class SpriteImportPipeline : AssetPostprocessor
    {
        private const string SpritesRoot = "Assets/Sprites/";
        private const string RawRoot = "Assets/Sprites/Raw/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(SpritesRoot))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;

            if (assetPath.StartsWith(RawRoot))
            {
                importer.textureType = TextureImporterType.Default;
                importer.isReadable = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.Compressed;

            var webSettings = importer.GetPlatformTextureSettings("WebGL");
            webSettings.overridden = true;
            webSettings.maxTextureSize = 512;
            webSettings.format = TextureImporterFormat.DXT5Crunched;
            webSettings.compressionQuality = 80;
            importer.SetPlatformTextureSettings(webSettings);

            var androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            androidSettings.maxTextureSize = 512;
            androidSettings.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(androidSettings);

            var iosSettings = importer.GetPlatformTextureSettings("iPhone");
            iosSettings.overridden = true;
            iosSettings.maxTextureSize = 512;
            iosSettings.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(iosSettings);
        }

        [MenuItem("Tools/Studio/Process Nano Banana Sprites")]
        public static void ProcessRawNanoBananaSprites()
        {
            string rawDir = Path.Combine(Application.dataPath, "Sprites", "Raw");
            string outDir = Path.Combine(Application.dataPath, "Sprites");

            if (!Directory.Exists(rawDir))
            {
                Directory.CreateDirectory(rawDir);
                AssetDatabase.Refresh();
                return;
            }

            AssetDatabase.Refresh();

            string[] extensions = { "*.png", "*.jpg", "*.jpeg" };
            var files = new List<string>();
            foreach (string ext in extensions)
            {
                files.AddRange(Directory.GetFiles(rawDir, ext, SearchOption.TopDirectoryOnly));
            }

            int processed = 0;
            foreach (string fullPath in files)
            {
                string fileName = Path.GetFileNameWithoutExtension(fullPath);
                string assetPath = RawRoot + Path.GetFileName(fullPath);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (tex == null)
                {
                    Debug.LogWarning($"[SpriteImportPipeline] Could not load {assetPath} as Texture2D.");
                    continue;
                }

                Texture2D cleaned = RemoveBorderWhiteAndAutoTrim(tex, 0.94f, 0.80f, 512);
                byte[] pngBytes = cleaned.EncodeToPNG();
                Object.DestroyImmediate(cleaned);

                string outPath = Path.Combine(outDir, fileName + ".png");
                File.WriteAllBytes(outPath, pngBytes);
                processed++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[SpriteImportPipeline] Processed {processed} Nano Banana sprite(s) into Assets/Sprites/.");
        }

        private static Texture2D RemoveBorderWhiteAndAutoTrim(
            Texture2D source,
            float hardWhiteThreshold,
            float softWhiteThreshold,
            int targetResolution)
        {
            int w = source.width;
            int h = source.height;
            Color[] pixels = source.GetPixels();
            bool[] visited = new bool[w * h];
            bool[] isBg = new bool[w * h];
            var queue = new Queue<int>();

            bool IsNearWhite(Color c)
            {
                float minCh = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                float maxCh = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                // Require both high brightness and low saturation so colored highlights aren't eaten
                return minCh >= softWhiteThreshold && (maxCh - minCh) < 0.14f;
            }

            void TryEnqueue(int x, int y)
            {
                if (x < 0 || x >= w || y < 0 || y >= h) return;
                int idx = y * w + x;
                if (visited[idx]) return;
                visited[idx] = true;
                if (IsNearWhite(pixels[idx]))
                {
                    isBg[idx] = true;
                    queue.Enqueue(idx);
                }
            }

            for (int x = 0; x < w; x++)
            {
                TryEnqueue(x, 0);
                TryEnqueue(x, h - 1);
            }
            for (int y = 0; y < h; y++)
            {
                TryEnqueue(0, y);
                TryEnqueue(w - 1, y);
            }

            while (queue.Count > 0)
            {
                int idx = queue.Dequeue();
                int x = idx % w;
                int y = idx / w;
                TryEnqueue(x + 1, y);
                TryEnqueue(x - 1, y);
                TryEnqueue(x, y + 1);
                TryEnqueue(x, y - 1);
            }

            // Erode 1-pixel fringe adjacent to flood-filled white background (de-spill JPEG halo)
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    Color c = pixels[idx];
                    if (isBg[idx])
                    {
                        float minCh = Mathf.Min(c.r, Mathf.Min(c.g, c.g));
                        minCh = Mathf.Min(minCh, c.b);
                        if (minCh >= hardWhiteThreshold)
                        {
                            pixels[idx] = new Color(c.r, c.g, c.b, 0f);
                        }
                        else
                        {
                            float alpha = Mathf.Clamp01(Mathf.InverseLerp(hardWhiteThreshold, softWhiteThreshold, minCh));
                            // De-spill white from semi-transparent edge RGB
                            float inv = 1f / Mathf.Max(alpha, 0.15f);
                            float r = Mathf.Clamp01((c.r - (1f - alpha)) * inv);
                            float g = Mathf.Clamp01((c.g - (1f - alpha)) * inv);
                            float b = Mathf.Clamp01((c.b - (1f - alpha)) * inv);
                            pixels[idx] = new Color(r, g, b, alpha);
                        }
                    }
                    else
                    {
                        // Soft feather if touching background
                        bool touchesBg =
                            (x > 0 && isBg[idx - 1]) || (x < w - 1 && isBg[idx + 1]) ||
                            (y > 0 && isBg[idx - w]) || (y < h - 1 && isBg[idx + w]);
                        if (touchesBg)
                        {
                            float lum = (c.r + c.g + c.b) / 3f;
                            if (lum > 0.88f)
                            {
                                pixels[idx] = new Color(c.r * 0.85f, c.g * 0.88f, c.b * 0.92f, 0.65f);
                            }
                        }
                    }
                }
            }

            // Compute tight opaque bounding box
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (pixels[y * w + x].a > 0.08f)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < minX || maxY < minY)
            {
                minX = 0; minY = 0; maxX = w - 1; maxY = h - 1;
            }

            int bw = maxX - minX + 1;
            int bh = maxY - minY + 1;
            int side = Mathf.Max(bw, bh) + 8; // 4px anti-aliased margin on each side
            float cx = (minX + maxX) * 0.5f;
            float cy = (minY + maxY) * 0.5f;

            var fullTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            fullTex.SetPixels(pixels);
            fullTex.Apply();

            var outTex = new Texture2D(targetResolution, targetResolution, TextureFormat.RGBA32, false);
            var outPixels = new Color[targetResolution * targetResolution];

            float halfSide = side * 0.5f;
            for (int oy = 0; oy < targetResolution; oy++)
            {
                float sy = (cy - halfSide) + ((oy + 0.5f) / targetResolution) * side;
                float v = sy / h;
                for (int ox = 0; ox < targetResolution; ox++)
                {
                    float sx = (cx - halfSide) + ((ox + 0.5f) / targetResolution) * side;
                    float u = sx / w;
                    if (u < 0f || u > 1f || v < 0f || v > 1f)
                    {
                        outPixels[oy * targetResolution + ox] = Color.clear;
                    }
                    else
                    {
                        outPixels[oy * targetResolution + ox] = fullTex.GetPixelBilinear(u, v);
                    }
                }
            }

            Object.DestroyImmediate(fullTex);
            outTex.SetPixels(outPixels);
            outTex.Apply();
            return outTex;
        }
    }
}
