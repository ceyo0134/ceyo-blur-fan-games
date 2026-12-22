using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CeyoRush
{
    // Kayit yedegi: ilerleme PlayerPrefs'te durur (guncellemede korunur). Ek olarak
    //  1) kayit dosyasina yedeklenir (PlayerPrefs bozulursa geri yuklenir),
    //  2) "kayit kodu" olarak panoya kopyalanabilir: uygulama silinse bile kodu yapistirip geri yuklenir.
    public static class SaveBackup
    {
        const string Magic = "BCLUR1:";
        static readonly string[] IntKeys = { "c_fans", "c_tier", "c_boss", "model", "color", "mod", "gq", "tod", "blur", "track" };
        static readonly string[] FloatKeys = { "vol", "mus" };

        static string FilePath { get { return Path.Combine(Application.persistentDataPath, "bclur_save.txt"); } }

        static IEnumerable<string> AllIntKeys()
        {
            foreach (var k in IntKeys) yield return k;
            for (int i = 0; i < 40; i++) { yield return "c_l" + i; yield return "c_d" + i; }
            for (int i = 0; i < 12; i++) yield return "c_cu" + i;
        }

        // Kayit kodu uretir.
        public static string Export()
        {
            var sb = new StringBuilder();
            foreach (var k in AllIntKeys()) if (PlayerPrefs.HasKey(k)) sb.Append(k).Append('=').Append(PlayerPrefs.GetInt(k)).Append(';');
            foreach (var k in FloatKeys) if (PlayerPrefs.HasKey(k)) sb.Append(k).Append('=').Append(PlayerPrefs.GetFloat(k).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('f').Append(';');
            return Magic + Convert.ToBase64String(Encoding.UTF8.GetBytes(sb.ToString()));
        }

        // Kayit kodunu yukler. Basarisizsa false.
        public static bool Import(string code)
        {
            if (string.IsNullOrEmpty(code)) return false;
            code = code.Trim();
            int at = code.IndexOf(Magic, StringComparison.Ordinal);
            if (at < 0) return false;
            code = code.Substring(at + Magic.Length).Trim();
            string data;
            try { data = Encoding.UTF8.GetString(Convert.FromBase64String(code)); } catch { return false; }
            int n = 0;
            foreach (var part in data.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                string k = part.Substring(0, eq), v = part.Substring(eq + 1);
                if (v.EndsWith("f"))
                {
                    float f; if (float.TryParse(v.Substring(0, v.Length - 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) { PlayerPrefs.SetFloat(k, f); n++; }
                }
                else
                {
                    int i; if (int.TryParse(v, out i)) { PlayerPrefs.SetInt(k, i); n++; }
                }
            }
            PlayerPrefs.Save();
            return n > 0;
        }

        public static void WriteFile()
        {
            try { File.WriteAllText(FilePath, Export()); } catch { }
        }

        // Acilista: PlayerPrefs bossa ve yedek dosya varsa geri yukler.
        public static void RestoreIfEmpty()
        {
            try
            {
                if (PlayerPrefs.HasKey("c_fans") || PlayerPrefs.HasKey("c_tier")) return;
                if (File.Exists(FilePath)) Import(File.ReadAllText(FilePath));
            }
            catch { }
        }
    }
}
