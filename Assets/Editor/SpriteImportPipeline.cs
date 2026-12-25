using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor
{
    /// <summary>
    /// Automatically configures imported Nano Banana sprites in Assets/Sprites/
    /// and provides a menu utility to strip solid white backgrounds from Assets/Sprites/Raw/.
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
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;

            var webSettings = importer.GetPlatformTextureSettings("WebGL");
            webSettings.overridden = true;
            webSettings.maxTextureSize = 1024;
            webSettings.format = TextureImporterFormat.DXT5Crunched;
            webSettings.compressionQuality = 75;
            importer.SetPlatformTextureSettings(webSettings);

            var androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            androidSettings.maxTextureSize = 1024;
            androidSettings.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(androidSettings);

            var iosSettings = importer.GetPlatformTextureSettings("iPhone");
            iosSettings.overridden = true;
            iosSettings.maxTextureSize = 1024;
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
                Debug.Log("[SpriteImportPipeline] Created Assets/Sprites/Raw/. Drop Nano Banana images there and re-run.");
                return;
            }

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
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (tex == null)
                {
                    Debug.LogWarning($"[SpriteImportPipeline] Could not load {assetPath} as Texture2D.");
                    continue;
                }

                Texture2D cleaned = RemoveBorderWhiteBackground(tex, 0.92f, 0.80f);
                byte[] pngBytes = cleaned.EncodeToPNG();
                Object.DestroyImmediate(cleaned);

                string outPath = Path.Combine(outDir, fileName + ".png");
                File.WriteAllBytes(outPath, pngBytes);
                processed++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[SpriteImportPipeline] Processed {processed} Nano Banana sprite(s) into Assets/Sprites/.");
        }

        private static Texture2D RemoveBorderWhiteBackground(Texture2D source, float hardWhiteThreshold, float softWhiteThreshold)
        {
            int w = source.width;
            int h = source.height;
            Color[] pixels = source.GetPixels();
            bool[] visited = new bool[w * h];
            bool[] isBackground = new bool[w * h];
            var queue = new Queue<int>();

            void TryEnqueue(int x, int y)
            {
                if (x < 0 || x >= w || y < 0 || y >= h) return;
                int idx = y * w + x;
                if (visited[idx]) return;
                visited[idx] = true;
                Color c = pixels[idx];
                float minChannel = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                if (minChannel >= softWhiteThreshold)
                {
                    isBackground[idx] = true;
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

            for (int i = 0; i < pixels.Length; i++)
            {
                if (!isBackground[i]) continue;
                Color c = pixels[i];
                float minChannel = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                if (minChannel >= hardWhiteThreshold)
                {
                    pixels[i] = new Color(c.r, c.g, c.b, 0f);
                }
                else
                {
                    float t = Mathf.InverseLerp(hardWhiteThreshold, softWhiteThreshold, minChannel);
                    pixels[i] = new Color(c.r, c.g, c.b, Mathf.Clamp01(t));
                }
            }

            var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
            result.SetPixels(pixels);
            result.Apply();
            return result;
        }
    }
}
