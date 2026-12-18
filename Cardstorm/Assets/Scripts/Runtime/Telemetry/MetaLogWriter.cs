using System;
using System.IO;
using System.Text;
using Cardstorm.Progression;
using UnityEngine;

namespace Cardstorm.Telemetry
{
    // Añade filas a persistentDataPath/telemetria/meta.csv. Un fallo de escritura solo avisa en la consola.
    public static class MetaLogWriter
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "telemetria", "meta.csv");

        public static void Append(string evt, string nodeId = "", int level = 0, int cost = 0)
        {
            string path = FilePath;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                bool isNew = !File.Exists(path);
                // Con BOM, para que Excel lea bien los acentos, como los otros CSV.
                using var writer = new StreamWriter(path, append: true, new UTF8Encoding(isNew));
                if (isNew) writer.WriteLine(MetaLog.Header);
                writer.WriteLine(MetaLog.Line(PlayerCodeStore.GetOrCreate(), DateTime.Now, evt, nodeId, level, cost, CurrencyStore.Total));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"No se pudo escribir en {path}: {e.Message}");
            }
        }
    }
}
