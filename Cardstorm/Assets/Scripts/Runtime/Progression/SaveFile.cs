using System;
using System.Collections.Generic;
using System.IO;

namespace Cardstorm.Progression
{
    // Lectura y escritura de save.json. El serializador lo pone quien llama.
    public static class SaveFile
    {
        // Null si no hay fichero. Si está corrupto, lo deja en .bak y devuelve uno vacío.
        public static SaveData Read(string path, Func<string, SaveData> fromJson, Action<string> warn)
        {
            if (!File.Exists(path)) return null;

            string text = File.ReadAllText(path);
            SaveData data = null;
            string error = "vacío o nulo";
            try
            {
                data = fromJson(text);
            }
            catch (Exception e)
            {
                error = e.Message;
            }

            if (data == null)
            {
                warn?.Invoke($"save.json corrupto ({error}). Se guarda una copia en {path}.bak y se empieza de cero.");
                File.Copy(path, path + ".bak", overwrite: true);
                File.Delete(path);
                return new SaveData();
            }

            data.nodes ??= new List<NodeLevel>();
            if (data.currency < 0) data.currency = 0;
            return data;
        }

        // Escribe primero en .tmp para no dejar un fichero a medias.
        public static void Write(string path, SaveData data, Func<SaveData, string> toJson)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, toJson(data));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }
    }
}
