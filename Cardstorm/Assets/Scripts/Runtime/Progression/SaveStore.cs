using System;
using System.IO;
using UnityEngine;

namespace Cardstorm.Progression
{
    // Guardado entre partidas en persistentDataPath/save.json.
    public static class SaveStore
    {
        // Clave antigua de las piedras, de antes de save.json.
        const string LegacyCurrencyKey = "meta.currency";

        static SaveData data;

        public static event Action Changed;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        // Vuelve a leer el fichero al entrar en Play, aunque no se recargue el dominio.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearCache()
        {
            data = null;
            Changed = null;
        }

        public static void Save()
        {
            try
            {
                SaveFile.Write(FilePath, Data, d => JsonUtility.ToJson(d, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"No se pudo escribir save.json: {e.Message}");
            }
            Changed?.Invoke();
        }

        public static void Reset()
        {
            data = new SaveData();
            Save();
        }

        static void Load()
        {
            SaveData read = null;
            try
            {
                read = SaveFile.Read(FilePath, JsonUtility.FromJson<SaveData>, Debug.LogWarning);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"No se pudo leer save.json: {e.Message}");
            }

            data = read ?? new SaveData();
            if (read == null && PlayerPrefs.HasKey(LegacyCurrencyKey))
            {
                data.currency = Mathf.Max(0, PlayerPrefs.GetInt(LegacyCurrencyKey, 0));
                Save();
                PlayerPrefs.DeleteKey(LegacyCurrencyKey);
                PlayerPrefs.Save();
            }
        }
    }
}
