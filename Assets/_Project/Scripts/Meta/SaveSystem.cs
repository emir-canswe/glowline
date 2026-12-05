using System;
using System.IO;
using UnityEngine;

namespace Akim.Meta
{
    /// <summary>
    /// Kayit dosyasini diske yazar / okur.
    ///
    /// Iki guvenlik onlemi var ve ikisi de bilincli:
    ///  1. ONCE gecici dosyaya yazar, sonra yerine tasir. Yazma sirasinda oyun
    ///     kapanirsa kayit bozulmaz — mobilde uygulama her an oldurulebilir.
    ///  2. Bozuk kayit okunursa yedegi dener, o da bozuksa SIFIRDAN baslar ve
    ///     oyunu acilmaz hale getirmez.
    /// </summary>
    public static class SaveSystem
    {
        const string FileName = "akim_save.json";
        const string BackupName = "akim_save_backup.json";

        static string Path => System.IO.Path.Combine(Application.persistentDataPath, FileName);
        static string BackupPath => System.IO.Path.Combine(Application.persistentDataPath, BackupName);
        static string TempPath => Path + ".tmp";

        public static SaveData Load()
        {
            var data = TryRead(Path);
            if (data != null) return data;

            Debug.LogWarning("[AKIM] Kayit okunamadi, yedek deneniyor.");
            data = TryRead(BackupPath);
            if (data != null) return data;

            Debug.Log("[AKIM] Yeni kayit olusturuluyor.");
            return new SaveData();
        }

        static SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;

                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;

                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) return null;

                // listeler null gelirse sonraki kullanimlarda patlamasin
                if (data.metaUpgrades == null) data.metaUpgrades = new System.Collections.Generic.List<SaveData.LevelEntry>();
                if (data.unlockedCharacters == null) data.unlockedCharacters = new System.Collections.Generic.List<string>();
                if (data.records == null) data.records = new System.Collections.Generic.List<SaveData.BestEntry>();
                if (data.levels == null) data.levels = new System.Collections.Generic.List<SaveData.LevelRecord>();

                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AKIM] Kayit okuma hatasi ({path}): {e.Message}");
                return null;
            }
        }

        public static bool Save(SaveData data)
        {
            if (data == null) return false;

            try
            {
                string json = JsonUtility.ToJson(data, true);

                // once gecici dosyaya yaz
                File.WriteAllText(TempPath, json);

                // mevcut kaydi yedekle
                if (File.Exists(Path))
                {
                    if (File.Exists(BackupPath)) File.Delete(BackupPath);
                    File.Move(Path, BackupPath);
                }

                File.Move(TempPath, Path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[AKIM] Kayit yazilamadi: {e.Message}");
                return false;
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(Path)) File.Delete(Path);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                if (File.Exists(TempPath)) File.Delete(TempPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[AKIM] Kayit silinemedi: {e.Message}");
            }
        }

        /// <summary>Hata ayiklama icin: kayit dosyasinin tam yolu.</summary>
        public static string FilePath => Path;
    }
}
