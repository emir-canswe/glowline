using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.EditorTools
{
    /// <summary>Oyunun renk paleti ve arayuz kurarken kullanilan yardimcilar.</summary>
    public static class AkimPalette
    {
        public static readonly Color Background = Hex("#060A14");
        public static readonly Color GridLine = Hex("#121A2E");
        public static readonly Color PlayerLight = Hex("#7CFFB2");
        public static readonly Color Bullet = Hex("#FFE066");
        public static readonly Color Xp = Hex("#2EE6FF");
        public static readonly Color Gold = Hex("#FFC447");
        public static readonly Color EnemyNormal = Hex("#8B5CF6");
        public static readonly Color EnemyDanger = Hex("#FF3B6B");
        public static readonly Color EnemyElite = Hex("#9BD4FF");
        public static readonly Color Boss = Hex("#FF6A00");

        public static readonly Color PanelFill = new Color(0.035f, 0.055f, 0.105f, 0.96f);
        public static readonly Color CardFill = new Color(0.07f, 0.10f, 0.17f, 0.98f);
        public static readonly Color TextPrimary = Hex("#E6F2FF");
        public static readonly Color TextDim = new Color(0.70f, 0.80f, 0.90f, 0.75f);

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        static Sprite roundedSprite;

        /// <summary>Unity'nin gomulu yuvarlak kose sprite'i. Panel ve butonlar icin.</summary>
        /// <summary>
        /// Panellerin ve butonlarin ortak zemini: kirpik koseli kit dolgusu.
        /// Adi tarihsel — eskiden Unity'nin varsayilan yuvarlak sprite'iydi ve
        /// butun arayuz "bos Unity projesi" gibi gorunuyordu.
        /// </summary>
        public static Sprite RoundedSprite
        {
            get
            {
                if (roundedSprite == null) roundedSprite = Kit("ui_fill");
                if (roundedSprite == null)
                    roundedSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                return roundedSprite;
            }
        }

        /// <summary>Arayuz kitinden bir parca (art-source/svg/ui_*.svg).</summary>
        public static Sprite Kit(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{AkimSpriteImporter.SpriteFolder}/{name}.png");
        }

        /// <summary>Verilen dikdortgenin uzerine ince neon cerceve cizer.</summary>
        public static Image AddFrame(RectTransform target, Color color, string name = "Frame")
        {
            var frame = CreateImage(name, target, color, false);
            frame.sprite = Kit("ui_frame");
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;
            Stretch(frame.rectTransform);
            return frame;
        }

        /// <summary>
        /// Zemin + cerceve: oyunun her yerindeki panel. Donen Image zemindir
        /// (renk/tiklama hedefi olarak kullanilir).
        /// </summary>
        public static Image CreatePanel(string name, Transform parent, Color fill, Color frame)
        {
            var bg = CreateImage(name, parent, fill, true);
            AddFrame(bg.rectTransform, frame);
            return bg;
        }

        /// <summary>
        /// Egik uclu bar: zemin + dolgu. Dolgu UiFill.Set ile surulur (sag capa
        /// kayar), boylece uclar her dolulukta bicimini korur.
        /// </summary>
        public static Image CreateBar(string name, Transform parent, Color back, Color fill, out Image fillImage,
                                      float inset = 4f)
        {
            var bg = CreateImage(name, parent, back, false);
            bg.sprite = Kit("ui_bar");
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;

            fillImage = CreateBarFill("Fill", bg.rectTransform, fill, inset);
            return bg;
        }

        public static Image CreateBarFill(string name, RectTransform bar, Color color, float inset = 4f)
        {
            var fill = CreateImage(name, bar, color, false);
            fill.sprite = Kit("ui_bar");
            fill.type = Image.Type.Sliced;
            fill.raycastTarget = false;

            var rect = fill.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            return fill;
        }

        /// <summary>Kit ikonu ya da herhangi bir sprite icin oran koruyan gorsel.</summary>
        public static Image CreateIcon(string name, Transform parent, Sprite sprite, float size)
        {
            var icon = CreateImage(name, parent, Color.white, false);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.sizeDelta = new Vector2(size, size);
            return icon;
        }

        // ------------------------------------------------------------------
        // UI kurma yardimcilari
        // ------------------------------------------------------------------

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image CreateImage(string name, Transform parent, Color color, bool rounded = true)
        {
            var rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            if (rounded)
            {
                image.sprite = RoundedSprite;
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        /// <summary>
        /// Yazının işi. Tipografi tek bir fontla yapılmaz: başlık uzaktan
        /// okunmak için geniş ve seyrek, arayüz yazısı sıkışık yerde okunmak
        /// için dar olmalı. Rolü burada seçiyoruz ki her çağrı yerinde
        /// ayrı ayrı karar verilmesin.
        /// </summary>
        public enum FontRole
        {
            /// <summary>Ekran başlıkları, boss adı, zafer yazısı. Orbitron, geniş aralıklı.</summary>
            Display,
            /// <summary>Butonlar, HUD, kart başlıkları, rakamlar. Chakra Petch Bold.</summary>
            Ui,
            /// <summary>Açıklama ve ipucu satırları. Chakra Petch Regular.</summary>
            Body
        }

        public static TMPro.TextMeshProUGUI CreateText(string name, Transform parent, string content,
            float size, Color color, TMPro.TextAlignmentOptions alignment = TMPro.TextAlignmentOptions.Center,
            FontRole? role = null)
        {
            var rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;

            // Rol verilmediyse BOYUT karar verir: tipografik hiyerarsi tek yerde
            // dursun, her cagri kendi kafasina gore font secmesin.
            //   56 ve ustu  -> BASLIK (ekran basliklari)
            //   30 ve alti  -> GOVDE  (aciklama, ipucu)
            //   arasi       -> ARAYUZ (buton, kart basligi, rakam)
            var resolved = role ?? (size >= 56f ? FontRole.Display
                                  : size <= 30f ? FontRole.Body
                                  : FontRole.Ui);

            ApplyFont(text, resolved);

            // sabit yazilar secili dile cevrilsin (kodla degisenlere dokunmaz)
            if (!string.IsNullOrEmpty(content) &&
                System.Text.RegularExpressions.Regex.IsMatch(content, "[A-Za-zÇĞİÖŞÜçğıöşü]"))
                rect.gameObject.AddComponent<Akim.UI.LocalizedText>().source = content;
            return text;
        }

        /// <summary>Role göre yazı tipini ve harf aralığını uygular.</summary>
        public static void ApplyFont(TMPro.TextMeshProUGUI text, FontRole role)
        {
            if (text == null) return;

            var asset = role switch
            {
                FontRole.Display => AkimFonts.Display,
                FontRole.Body => AkimFonts.Body,
                _ => AkimFonts.Ui
            };

            if (asset != null) text.font = asset;

            // Harf aralığı: başlıkta hafif açık (teknik/neon his), gövdede nötr.
            // Russo One kalın ve sık; hafif açmak neon hissini verir, fazlası taşırır.
            text.characterSpacing = role switch
            {
                FontRole.Display => 3f,
                FontRole.Ui => 1f,
                _ => 0f
            };

            // Küçük punto SDF yazılar ince kalıyor; hafif kalınlaştırma
            // telefonda okunurluğu belirgin artırıyor.
            if (role != FontRole.Display) text.fontStyle = TMPro.FontStyles.Normal;

            text.overflowMode = TMPro.TextOverflowModes.Overflow;

            if (role == FontRole.Display)
            {
                // Baslik tek satirdir ve kutusuna SIGAR: Orbitron genis bir font,
                // uzun bir seviye adi kutudan tasip yanindaki ogeye biniyordu.
                text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                text.enableAutoSizing = true;
                text.fontSizeMax = text.fontSize;
                text.fontSizeMin = text.fontSize * 0.5f;
            }
            else
            {
                text.textWrappingMode = TMPro.TextWrappingModes.Normal;
            }
        }

        /// <summary>Anchor'lari tek satirda ayarlar.</summary>
        public static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        public static void Stretch(RectTransform rect, float padding = 0f)
        {
            SetAnchors(rect, Vector2.zero, Vector2.one,
                new Vector2(padding, padding), new Vector2(-padding, -padding));
        }

        /// <summary>Sabit boyutlu, verilen noktaya tutturulmus eleman.</summary>
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
        }
    }
}
