using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace Akim.EditorTools
{
    /// <summary>
    /// ANDROID MANIFEST DUZELTICI. Oyun tamamen cevrimdisi; ama Unity web modulu
    /// yuzunden pakete yine de INTERNET izni ekleniyordu. Gereksiz izin hem
    /// magazada guven kaybettirir hem de gizlilik politikasiyla celisir.
    /// Gradle projesi uretildikten sonra launcher manifest'ine
    /// tools:node="remove" kurali eklenir; birlestirmede izin dusurulur.
    /// Dogrulama: aapt dump permissions Build/Glowline.apk
    /// </summary>
    public class AkimManifestFixer : IPostGenerateGradleAndroidProject
    {
        const string AndroidNs = "http://schemas.android.com/apk/res/android";
        const string ToolsNs = "http://schemas.android.com/tools";
        static readonly string[] Removed = { "android.permission.INTERNET" };

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string root = Path.GetDirectoryName(unityLibraryPath);
            Strip(Path.Combine(unityLibraryPath, "src", "main", "AndroidManifest.xml"), false);
            Strip(Path.Combine(root, "launcher", "src", "main", "AndroidManifest.xml"), true);
        }

        static void Strip(string path, bool addRemoveRule)
        {
            if (!File.Exists(path)) return;
            var doc = new XmlDocument();
            doc.Load(path);
            var manifest = doc.DocumentElement;
            if (manifest == null) return;

            foreach (var perm in Removed)
            {
                // dogrudan tanimlari sil
                var nodes = manifest.SelectNodes("uses-permission");
                if (nodes != null)
                    foreach (XmlElement n in nodes)
                        if (n.GetAttribute("name", AndroidNs) == perm && n.GetAttribute("node", ToolsNs) != "remove")
                            manifest.RemoveChild(n);

                if (!addRemoveRule) continue;

                // diger kutuphanelerden gelirse birlestirmede dusur
                if (manifest.GetAttributeNode("xmlns:tools") == null)
                    manifest.SetAttribute("xmlns:tools", ToolsNs);
                var rule = doc.CreateElement("uses-permission");
                rule.SetAttribute("name", AndroidNs, perm);
                rule.SetAttribute("node", ToolsNs, "remove");
                manifest.PrependChild(rule);
            }

            doc.Save(path);
            Debug.Log($"[AKIM] Manifest duzeltildi ({Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(path))))}): INTERNET izni kaldirildi");
        }
    }
}
