using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Akim.EditorTools
{
    /// <summary>
    /// art-source/svg'den basilan PNG'leri Unity sprite'i olarak dogru ayarlarla ice aktarir.
    ///
    /// Onemli karar: her sprite'in "Pixels Per Unit" degeri kendi genisligine esitlenir.
    /// Boylece HER sprite tam 1x1 dunya birimi olur ve gercek boyut tamamen
    /// ScriptableObject'teki visualSize alanindan kontrol edilir.
    /// </summary>
    public static class AkimSpriteImporter
    {
        public const string SpriteFolder = "Assets/_Project/Art/Generated/Sprites";

        public static Dictionary<string, Sprite> ImportAll(bool forceReimport = false)
        {
            var result = new Dictionary<string, Sprite>(64);

            if (!Directory.Exists(SpriteFolder))
            {
                Debug.LogWarning($"[AKIM] Sprite klasoru yok: {SpriteFolder}\n" +
                                 "Once 'node tools/art/render.mjs' calistirilmali.");
                return result;
            }

            var files = Directory.GetFiles(SpriteFolder, "*.png", SearchOption.TopDirectoryOnly);
            if (files.Length == 0)
            {
                Debug.LogWarning("[AKIM] Hic PNG bulunamadi. 'node tools/art/render.mjs' calistirildi mi?");
                return result;
            }

            try
            {
                AssetDatabase.StartAssetEditing();

                foreach (var file in files)
                {
                    string path = file.Replace('\\', '/');
                    ConfigureImporter(path, forceReimport);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh();
            }

            foreach (var file in files)
            {
                string path = file.Replace('\\', '/');
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null) result[Path.GetFileNameWithoutExtension(path)] = sprite;
            }

            Debug.Log($"[AKIM] {result.Count} sprite ice aktarildi.");
            return result;
        }

        /// <summary>
        /// 9-dilim kenarliklari: (sol, alt, sag, ust), dokunun GENISLIGINE oran olarak.
        /// Arayuz kiti parcalari bununla her boyuta kose bicimini bozmadan gerilir.
        /// </summary>
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "ui_fill",  new Vector4(0.3125f, 0.3125f, 0.3125f, 0.3125f) },
            { "ui_frame", new Vector4(0.3125f, 0.3125f, 0.3125f, 0.3125f) },
            { "ui_glow",  new Vector4(0.41f, 0.41f, 0.41f, 0.41f) },
            { "ui_bar",   new Vector4(0.20f, 0f, 0.20f, 0f) },
        };

        static void ConfigureImporter(string path, bool force)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            int width = 512, height = 512;
            GetSize(importer, ref width, ref height);

            Vector4 border = Vector4.zero;
            if (Borders.TryGetValue(Path.GetFileNameWithoutExtension(path), out var ratio))
                border = new Vector4(Mathf.Round(ratio.x * width), Mathf.Round(ratio.y * width),
                                     Mathf.Round(ratio.z * width), Mathf.Round(ratio.w * width));

            bool needsChange = force
                               || importer.textureType != TextureImporterType.Sprite
                               || !Mathf.Approximately(importer.spritePixelsPerUnit, width)
                               || importer.mipmapEnabled
                               || importer.spriteBorder != border;

            if (!needsChange) return;

            importer.spriteBorder = border;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Mathf.Max(1, width);
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect; // havuzlu nesnede daha ucuz
            importer.SetTextureSettings(settings);

            // mobil icin makul bellek
            var android = new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 512,
                format = TextureImporterFormat.ASTC_6x6,
                compressionQuality = 50
            };
            importer.SetPlatformTextureSettings(android);

            importer.SaveAndReimport();
        }

        static void GetSize(TextureImporter importer, ref int width, ref int height)
        {
            // TextureImporter.GetSourceTextureWidthAndHeight public degil; yansima ile okunur.
            var method = typeof(TextureImporter).GetMethod("GetWidthAndHeight",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (method != null)
            {
                object[] args = { 0, 0 };
                method.Invoke(importer, args);
                width = (int)args[0];
                height = (int)args[1];
                if (width > 0 && height > 0) return;
            }

            // yedek yol: dokuyu yukleyip olc
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(importer.assetPath);
            if (tex != null)
            {
                width = tex.width;
                height = tex.height;
            }
        }
    }
}
