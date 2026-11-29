using System;
using System.IO;
using UnityEngine;

namespace Ecos.Save
{
    /// <summary>
    /// Salva em JSON no Application.persistentDataPath (Windows:
    /// %USERPROFILE%/AppData/LocalLow/&lt;empresa&gt;/&lt;jogo&gt;/). Grava num .tmp e troca, para não corromper.
    /// </summary>
    public static class SaveSystem
    {
        public const string FileName = "save_slot1.json";

        public static string PathFor(string fileName = FileName) => Path.Combine(Application.persistentDataPath, fileName);

        public static bool Exists(string fileName = FileName) => File.Exists(PathFor(fileName));

        public static void Write(SaveData data, string fileName = FileName)
        {
            data.version = SaveData.CurrentVersion;
            data.savedAtUtc = DateTime.UtcNow.ToString("o");
            string path = PathFor(fileName);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, data.ToJson());
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static SaveData Read(string fileName = FileName)
        {
            string path = PathFor(fileName);
            return File.Exists(path) ? SaveData.FromJson(File.ReadAllText(path)) : null;
        }

        public static void Delete(string fileName = FileName)
        {
            string path = PathFor(fileName);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
