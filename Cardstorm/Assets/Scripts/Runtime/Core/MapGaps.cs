using System.Collections.Generic;
using UnityEngine;

namespace Cardstorm.Core
{
    // Tramo libre de una fila o columna entre el borde y el primer bloqueo.
    public readonly struct MapGap
    {
        public readonly Vector2Int From;   // Celda pegada al borde
        public readonly Vector2Int To;     // Última celda libre antes del bloqueo
        public readonly int Width;

        public MapGap(Vector2Int from, Vector2Int to, int width)
        {
            From = from;
            To = to;
            Width = width;
        }
    }

    // Busca rendijas entre los obstáculos y el borde del área jugable.
    public static class MapGaps
    {
        static readonly Vector2Int[] Neighbours = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        [System.Flags]
        enum Side { None = 0, Left = 1, Right = 2, Bottom = 4, Top = 8 }

        public static List<MapGap> Find(ICollection<Vector2Int> blocked, RectInt playArea, int minGap)
        {
            var touching = TouchingSides(blocked, playArea);
            var gaps = new List<MapGap>();

            for (int y = playArea.yMin; y < playArea.yMax; y++)
            {
                Scan(new Vector2Int(playArea.xMin, y), Vector2Int.right, playArea.width, Side.Left);
                Scan(new Vector2Int(playArea.xMax - 1, y), Vector2Int.left, playArea.width, Side.Right);
            }
            for (int x = playArea.xMin; x < playArea.xMax; x++)
            {
                Scan(new Vector2Int(x, playArea.yMin), Vector2Int.up, playArea.height, Side.Bottom);
                Scan(new Vector2Int(x, playArea.yMax - 1), Vector2Int.down, playArea.height, Side.Top);
            }
            return gaps;

            void Scan(Vector2Int start, Vector2Int step, int length, Side side)
            {
                for (int i = 0; i < length; i++)
                {
                    var cell = start + step * i;
                    if (!blocked.Contains(cell))
                        continue;
                    // Un obstáculo pegado a este borde no deja rendija, solo muescas de su forma
                    if (i > 0 && i < minGap && (touching[cell] & side) == 0)
                        gaps.Add(new MapGap(start, start + step * (i - 1), i));
                    return;
                }
            }
        }

        // Grupos de celdas bloqueadas conectadas dentro del área: cada uno es un obstáculo.
        public static List<List<Vector2Int>> Groups(ICollection<Vector2Int> blocked, RectInt area)
        {
            var groups = new List<List<Vector2Int>>();
            var seen = new HashSet<Vector2Int>();
            var stack = new Stack<Vector2Int>();

            foreach (var seed in blocked)
            {
                if (!area.Contains(seed) || !seen.Add(seed))
                    continue;

                var group = new List<Vector2Int>();
                stack.Push(seed);
                while (stack.Count > 0)
                {
                    var c = stack.Pop();
                    group.Add(c);
                    foreach (var d in Neighbours)
                    {
                        var n = c + d;
                        if (area.Contains(n) && blocked.Contains(n) && seen.Add(n))
                            stack.Push(n);
                    }
                }
                groups.Add(group);
            }
            return groups;
        }

        // Desplazamiento que pega el obstáculo a los bordes con los que deja rendija; cero si no deja ninguna.
        public static Vector2Int BorderShift(IReadOnlyList<Vector2Int> group, RectInt area, int minGap)
        {
            var min = group[0];
            var max = group[0];
            foreach (var c in group)
            {
                min = Vector2Int.Min(min, c);
                max = Vector2Int.Max(max, c);
            }

            int left = min.x - area.xMin, right = area.xMax - 1 - max.x;
            int bottom = min.y - area.yMin, top = area.yMax - 1 - max.y;
            var shift = Vector2Int.zero;
            if (left > 0 && left < minGap) shift.x = -left;
            else if (right > 0 && right < minGap) shift.x = right;
            if (bottom > 0 && bottom < minGap) shift.y = -bottom;
            else if (top > 0 && top < minGap) shift.y = top;
            return shift;
        }

        // Bordes que toca cada celda, según su grupo.
        static Dictionary<Vector2Int, Side> TouchingSides(ICollection<Vector2Int> blocked, RectInt area)
        {
            var result = new Dictionary<Vector2Int, Side>();
            foreach (var group in Groups(blocked, area))
            {
                var sides = Side.None;
                foreach (var c in group)
                {
                    if (c.x == area.xMin) sides |= Side.Left;
                    if (c.x == area.xMax - 1) sides |= Side.Right;
                    if (c.y == area.yMin) sides |= Side.Bottom;
                    if (c.y == area.yMax - 1) sides |= Side.Top;
                }
                foreach (var c in group)
                    result[c] = sides;
            }
            return result;
        }
    }
}
