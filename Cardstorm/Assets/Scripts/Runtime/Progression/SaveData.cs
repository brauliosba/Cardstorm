using System;
using System.Collections.Generic;

namespace Cardstorm.Progression
{
    [Serializable]
    public class NodeLevel
    {
        public string id;
        public int level;
    }

    // Lo que se guarda entre partidas: piedras y nodos comprados.
    [Serializable]
    public class SaveData
    {
        // Piedras con las que empieza un guardado nuevo o reseteado. 0 en la build final.
        public const int StartingCurrency = 500;

        public int version = 1;
        public int currency = StartingCurrency;
        public List<NodeLevel> nodes = new();

        public int Level(string id)
        {
            if (nodes == null) return 0;
            foreach (var n in nodes)
                if (n != null && n.id == id) return n.level;
            return 0;
        }

        public void SetLevel(string id, int level)
        {
            nodes ??= new List<NodeLevel>();
            foreach (var n in nodes)
            {
                if (n != null && n.id == id)
                {
                    n.level = level;
                    return;
                }
            }
            nodes.Add(new NodeLevel { id = id, level = level });
        }
    }
}
