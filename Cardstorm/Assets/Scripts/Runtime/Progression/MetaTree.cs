using System;
using System.Collections.Generic;

namespace Cardstorm.Progression
{
    public enum MetaBuyCheck { Ok, Unknown, Maxed, ParentLocked, NotEnough }

    // Ventajas de los nodos especiales para una partida.
    public readonly struct MetaPerks
    {
        public readonly int Revives;
        public readonly int FreeShopRefreshes;
        public readonly int FreeGemRefreshes;
        public readonly int FreeRemovals;

        public MetaPerks(int revives, int freeShopRefreshes, int freeGemRefreshes, int freeRemovals)
        {
            Revives = revives;
            FreeShopRefreshes = freeShopRefreshes;
            FreeGemRefreshes = freeGemRefreshes;
            FreeRemovals = freeRemovals;
        }

        public static MetaPerks None => default;
    }

    // Reglas de compra del árbol sobre un guardado.
    public class MetaTree
    {
        readonly List<MetaNode> nodes = new();
        readonly Dictionary<string, MetaNode> byId = new();
        readonly float levelCostGrowth;

        public IReadOnlyList<MetaNode> Nodes => nodes;

        public MetaTree(IReadOnlyList<MetaNode> nodes, float levelCostGrowth)
        {
            this.levelCostGrowth = levelCostGrowth;
            if (nodes == null) return;
            foreach (var n in nodes)
            {
                if (n == null || string.IsNullOrEmpty(n.id) || byId.ContainsKey(n.id)) continue;
                this.nodes.Add(n);
                byId[n.id] = n;
            }
        }

        public MetaNode Find(string id) =>
            id != null && byId.TryGetValue(id, out var node) ? node : null;

        // Recortado al máximo del nodo; 0 si el id ya no existe.
        public int Level(SaveData save, string id)
        {
            var node = Find(id);
            if (node == null || save == null) return 0;
            return Math.Clamp(save.Level(id), 0, Math.Max(1, node.maxLevel));
        }

        public int NextCost(MetaNode node, int currentLevel) =>
            (int)Math.Round(node.cost * (1f + levelCostGrowth * currentLevel), MidpointRounding.AwayFromZero);

        public MetaBuyCheck Check(SaveData save, string id)
        {
            var node = Find(id);
            if (node == null) return MetaBuyCheck.Unknown;
            int level = Level(save, id);
            if (level >= Math.Max(1, node.maxLevel)) return MetaBuyCheck.Maxed;
            if (!string.IsNullOrEmpty(node.parentId) && Level(save, node.parentId) < 1) return MetaBuyCheck.ParentLocked;
            if (save.currency < NextCost(node, level)) return MetaBuyCheck.NotEnough;
            return MetaBuyCheck.Ok;
        }

        // Resta las piedras y sube el nivel. No guarda.
        public bool TryBuy(SaveData save, string id, out int price)
        {
            price = 0;
            if (Check(save, id) != MetaBuyCheck.Ok) return false;
            var node = Find(id);
            int level = Level(save, id);
            price = NextCost(node, level);
            save.currency -= price;
            save.SetLevel(id, level + 1);
            return true;
        }

        public MetaPerks Perks(SaveData save)
        {
            int revives = 0, shop = 0, gems = 0, removals = 0;
            foreach (var node in nodes)
            {
                int level = Level(save, node.id);
                switch (node.effect)
                {
                    case MetaEffect.Revive: revives += level; break;
                    case MetaEffect.FreeShopRefresh: shop += level; break;
                    case MetaEffect.FreeGemRefresh: gems += level; break;
                    case MetaEffect.FreeRemoval: removals += level; break;
                }
            }
            return new MetaPerks(revives, shop, gems, removals);
        }

        // Suma a las estadísticas los nodos de estadística comprados.
        public void ApplyStats(SaveData save, PlayerStats stats)
        {
            foreach (var node in nodes)
            {
                if (node.effect != MetaEffect.Stat) continue;
                int level = Level(save, node.id);
                if (level > 0) stats.AddPermanent(node.stat, node.amount * level);
            }
        }
    }
}
