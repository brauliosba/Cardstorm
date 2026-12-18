using UnityEngine;

namespace Cardstorm.Progression
{
    // Asset con los nodos del árbol de desbloqueos.
    [CreateAssetMenu(menuName = "Cardstorm/Árbol de desbloqueos", fileName = "MetaTree")]
    public class MetaTreeDefinition : ScriptableObject
    {
        [Tooltip("Cada nivel comprado encarece el siguiente en esta fracción del coste inicial.")]
        [Min(0f)] public float levelCostGrowth = 0.5f;
        public MetaNode[] nodes;

        public MetaTree Build() => new MetaTree(nodes, levelCostGrowth);
    }
}
