using System.IO;
using UnityEngine;

namespace Lysogenic.Core
{
    /// <summary>
    /// One save, as text. In the browser it lives in browser storage; on desktop and mobile it's a JSON file in the
    /// app's data folder, written to a temporary file first so a crash mid-write can't corrupt the old save.
    /// </summary>
    public static class SaveStore
    {
        /// <summary>Which save to use. Tests use their own so they never touch a real one.</summary>
        public static string Slot { get; set; } = "save";

        private static string Key => "lysogenic." + Slot;
        private static string FilePath => Path.Combine(Application.persistentDataPath, Slot + ".json");

#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool Exists => PlayerPrefs.HasKey(Key);

        public static void Write(string json)
        {
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
        }

        public static string Read() => PlayerPrefs.GetString(Key, null);

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
#else
        public static bool Exists => File.Exists(FilePath);

        public static void Write(string json)
        {
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, json);
            if (!File.Exists(FilePath))
            {
                File.Move(tmp, FilePath);
                return;
            }
            try
            {
                File.Replace(tmp, FilePath, null);
            }
            catch (System.PlatformNotSupportedException)
            {
                File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
        }

        public static string Read() => File.Exists(FilePath) ? File.ReadAllText(FilePath) : null;

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
#endif
    }
}
