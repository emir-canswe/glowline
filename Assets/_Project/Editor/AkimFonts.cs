using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Akim.EditorTools
{
    /// <summary>
    /// TİPOGRAFİ — oyunun yazı tipi sistemi.
    ///
    /// Önceden her yazı Unity'nin varsayılan LiberationSans'ıyla çiziliyordu.
    /// Tek başına bu bile oyunu "prototip" gösteriyor: tipografi, oyuncunun
    /// kaliteyi okuduğu ilk sinyal ve hiçbir parlak efekt onu kurtarmıyor.
    ///
    /// İki yazı tipi, iki ayrı iş:
    ///   BAŞLIK + ARAYÜZ (Russo One) — kalın, yuvarlak köşeli; telefonda küçük
    ///                            boyda bile okunur. Başlıklar, butonlar, HUD.
    ///                            (Önce Orbitron: Ğ/İ/Ş yoktu. Sonra Michroma:
    ///                            ince ve geniş, telefonda zayıf kaldı. Russo One
    ///                            kullanıcıya karşılaştırma görselinden seçtirildi —
    ///                            docs/art-preview/font_secenekleri.png.
    ///                            Yeni font eklerken kapsamı ÖLÇ: tools/font_check.py)
    ///   GÖVDE (Chakra Petch)   — köşeli ama dar; açıklamalar ve uzun metin.
    ///
    /// İkisi de SIL Open Font License 1.1 (ticari kullanım serbest) ve
    /// Türkçe harflerin tamamını taşıyor — yani ARTIK GERÇEK TÜRKÇE yazabiliyoruz.
    /// Lisans metinleri fontların yanında duruyor.
    /// </summary>
    public static class AkimFonts
    {
        public const string FontFolder = "Assets/_Project/Art/Fonts";
        public const string DisplayAsset = FontFolder + "/AKIM Display SDF.asset";
        public const string UiAsset = FontFolder + "/AKIM UI SDF.asset";
        public const string BodyAsset = FontFolder + "/AKIM Body SDF.asset";

        /// <summary>
        /// Atlas'a önceden basılan karakterler. Türkçe harfler burada olmazsa
        /// oyunda sessizce kare kutu çıkar — en can sıkıcı hata türü.
        /// </summary>
        const string CharacterSet =
            " !\"#$%&'()*+,-./0123456789:;<=>?@" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`" +
            "abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÇĞİÖŞÜçğıöşüÂâÎîÛû" +
            "•·×—–…“”‘’₺";

        [MenuItem("Tools/AKIM/Yazi Tiplerini Kur", false, 22)]
        public static void CreateAll()
        {
            Build("RussoOne-Regular.ttf", DisplayAsset, 90, "BASLIK");
            Build("RussoOne-Regular.ttf", UiAsset, 78, "ARAYUZ");
            Build("ChakraPetch-Regular.ttf", BodyAsset, 72, "GOVDE");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>Üç yazı tipi de yerinde mi? Kurulum bunu her seferinde kontrol eder.</summary>
        public static bool AllPresent()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DisplayAsset) != null
                && AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiAsset) != null
                && AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyAsset) != null;
        }

        public static TMP_FontAsset Display => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DisplayAsset);
        public static TMP_FontAsset Ui => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiAsset);
        public static TMP_FontAsset Body => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyAsset);

        // ------------------------------------------------------------------

        static void Build(string ttfName, string assetPath, int samplingSize, string label)
        {
            string ttfPath = $"{FontFolder}/{ttfName}";

            var source = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (source == null)
            {
                Debug.LogError($"[AKIM] Yazı tipi dosyası yok: {ttfPath}");
                return;
            }

            // Var olan varlığı silip yeniden üretiyoruz: ayar değişince eski
            // atlas elde kalıyor ve neyin basıldığı belirsizleşiyor.
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);

            var asset = TMP_FontAsset.CreateFontAsset(
                source,
                samplingSize,
                9,                              // kenar yumuşatma payı
                GlyphRenderMode.SDFAA,
                1024, 1024,
                AtlasPopulationMode.Dynamic,    // eksik karakter runtime'da eklenir
                true);

            if (asset == null)
            {
                Debug.LogError($"[AKIM] {label} yazı tipi üretilemedi: {ttfName}");
                return;
            }

            asset.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(asset, assetPath);

            // DİKKAT: materyal ve atlas dokusu alt-varlık olarak eklenmezse
            // yeniden yüklemede KAYBOLUYOR ve yazılar macenta çıkıyor.
            // (Aynı hatayı daha önce VolumeProfile'da yaşadık.)
            if (asset.material != null)
            {
                asset.material.name = asset.name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }

            if (asset.atlasTextures != null)
            {
                for (int i = 0; i < asset.atlasTextures.Length; i++)
                {
                    if (asset.atlasTextures[i] == null) continue;
                    asset.atlasTextures[i].name = $"{asset.name} Atlas {i}";
                    AssetDatabase.AddObjectToAsset(asset.atlasTextures[i], asset);
                }
            }

            // Türkçe dahil bütün karakterleri şimdi bas: cihazda ilk karede
            // atlas üretmek takılma yaratır.
            asset.TryAddCharacters(CharacterSet, out string missing);
            if (!string.IsNullOrEmpty(missing))
                Debug.LogWarning($"[AKIM] {label}: şu karakterler yazı tipinde yok -> {missing}");

            EditorUtility.SetDirty(asset);
            Debug.Log($"[AKIM] {label} yazı tipi hazır: {asset.name} ({ttfName})");
        }
    }
}
