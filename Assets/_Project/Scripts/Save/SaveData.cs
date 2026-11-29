using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Save
{
    /// <summary>Tudo o que um save guarda. Aumente <see cref="CurrentVersion"/> ao mudar o formato.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int chapter = 1;
        public string checkpointId = "";
        public Vector3 position;
        public float rotationY;
        public float health = -1f; // -1 = vida cheia
        public List<string> clueIds = new();
        public string savedAtUtc = "";

        public string ToJson() => JsonUtility.ToJson(this, true);

        /// <summary>Lê o JSON; devolve null se estiver vazio, corrompido ou de versão futura.</summary>
        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null || data.version <= 0 || data.version > CurrentVersion) return null;
                data.clueIds ??= new List<string>();
                return data;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
