using System;
using UnityEngine;

namespace Cardstorm.Progression
{
    public enum MetaEffect { Stat, Revive, FreeShopRefresh, FreeGemRefresh, FreeRemoval }

    // Nodo del árbol de desbloqueos.
    [Serializable]
    public class MetaNode
    {
        public string id;
        [Tooltip("Vacío en la raíz.")]
        public string parentId;
        [Tooltip("Piedras del primer nivel.")]
        [Min(0)] public int cost;
        [Min(1)] public int maxLevel = 1;
        public MetaEffect effect;
        [Tooltip("Solo en los nodos de estadística.")]
        public StatType stat;
        [Tooltip("Por nivel, en unidades absolutas. Los nodos especiales no lo usan.")]
        public float amount;
    }
}
