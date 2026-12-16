using System.Collections.Generic;
using System.Text;
using Cardstorm.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Cardstorm.EditorTools
{
    // Busca las rendijas entre los obstáculos del tilemap Walls y el borde, y pega esos obstáculos al borde.
    public static class MapGapReport
    {
        const float DrawSeconds = 30f;

        [MenuItem("Cardstorm/Mapa/Buscar rendijas")]
        static void Run()
        {
            if (!Load(out var walls, out var playArea, out int minGap, out var blocked))
                return;

            var gaps = MapGaps.Find(blocked, playArea, minGap);
            if (gaps.Count == 0)
            {
                Debug.Log($"[Rendijas] Ninguna: todos los obstáculos tocan el borde o dejan al menos {minGap} celdas.");
                return;
            }

            var groups = Group(gaps);
            var log = new StringBuilder($"[Rendijas] {groups.Count} con menos de {minGap} celdas hasta el borde:");
            for (int g = 0; g < groups.Count; g++)
            {
                var min = groups[g][0];
                var max = groups[g][0];
                foreach (var c in groups[g])
                {
                    min = Vector2Int.Min(min, c);
                    max = Vector2Int.Max(max, c);
                }
                log.Append($"\n  {g + 1}. x {min.x}..{max.x}, y {min.y}..{max.y} ({groups[g].Count} celdas)");
                DrawBox(walls, min, max);
            }
            Debug.LogWarning(log.ToString());
            SceneView.RepaintAll();
        }

        [MenuItem("Cardstorm/Mapa/Pegar al borde los obstáculos con rendija")]
        static void SnapToBorder()
        {
            if (!Load(out var walls, out var playArea, out int minGap, out var blocked))
                return;

            Undo.RecordObject(walls, "Pegar obstáculos al borde");
            var log = new StringBuilder();
            int moved = 0, skipped = 0;
            foreach (var group in MapGaps.Groups(blocked, playArea))
            {
                var shift = MapGaps.BorderShift(group, playArea, minGap);
                if (shift == Vector2Int.zero)
                    continue;

                var own = new HashSet<Vector2Int>(group);
                bool free = true;
                foreach (var c in group)
                {
                    var target = c + shift;
                    if (!playArea.Contains(target) || (blocked.Contains(target) && !own.Contains(target)))
                    {
                        free = false;
                        break;
                    }
                }
                string where = $"obstáculo en ({group[0].x}, {group[0].y}), {group.Count} celdas";
                if (!free)
                {
                    skipped++;
                    log.Append($"\n  Sin mover: {where}. Choca con otro obstáculo al desplazarlo {shift}.");
                    continue;
                }

                Move(walls, group, shift);
                foreach (var c in group) blocked.Remove(c);
                foreach (var c in group) blocked.Add(c + shift);
                moved++;
                log.Append($"\n  Movido {shift}: {where}");
            }

            if (moved == 0 && skipped == 0)
            {
                Debug.Log("[Rendijas] No hay obstáculos que mover.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(walls.gameObject.scene);
            Debug.Log($"[Rendijas] {moved} movidos y {skipped} sin mover. Guarda la escena para conservarlo.{log}");
            Run();
        }

        // Mueve las celdas conservando tile, color y transformación.
        static void Move(Tilemap walls, List<Vector2Int> group, Vector2Int shift)
        {
            var tiles = new TileBase[group.Count];
            var colors = new Color[group.Count];
            var matrices = new Matrix4x4[group.Count];
            for (int i = 0; i < group.Count; i++)
            {
                var cell = (Vector3Int)group[i];
                tiles[i] = walls.GetTile(cell);
                colors[i] = walls.GetColor(cell);
                matrices[i] = walls.GetTransformMatrix(cell);
                walls.SetTile(cell, null);
            }
            for (int i = 0; i < group.Count; i++)
            {
                var cell = (Vector3Int)(group[i] + shift);
                walls.SetTile(cell, tiles[i]);
                if (colors[i] == walls.GetColor(cell) && matrices[i] == walls.GetTransformMatrix(cell))
                    continue;
                walls.SetTileFlags(cell, TileFlags.None);
                walls.SetColor(cell, colors[i]);
                walls.SetTransformMatrix(cell, matrices[i]);
            }
        }

        static bool Load(out Tilemap walls, out RectInt playArea, out int minGap, out HashSet<Vector2Int> blocked)
        {
            walls = null;
            playArea = default;
            minGap = 0;
            blocked = null;
            foreach (var t in Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == "Walls") { walls = t; break; }
            var bounds = Object.FindFirstObjectByType<MapBounds>(FindObjectsInactive.Include);
            if (walls == null || bounds == null)
            {
                Debug.LogError("[Rendijas] La escena abierta necesita un Tilemap llamado Walls y un MapBounds.");
                return false;
            }

            Rect rect = bounds.Rect;
            playArea = new RectInt(Mathf.RoundToInt(rect.xMin), Mathf.RoundToInt(rect.yMin),
                Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height));
            minGap = Mathf.RoundToInt(MapLayout.DefaultSettings(rect).MinGap);

            blocked = new HashSet<Vector2Int>();
            foreach (var cell in walls.cellBounds.allPositionsWithin)
                if (walls.HasTile(cell))
                    blocked.Add((Vector2Int)cell);
            return true;
        }

        // Une las rendijas que se tocan; cada grupo es la lista de sus celdas.
        static List<List<Vector2Int>> Group(List<MapGap> gaps)
        {
            var owner = new Dictionary<Vector2Int, int>();
            var parent = new int[gaps.Count];
            for (int i = 0; i < gaps.Count; i++)
            {
                parent[i] = i;
                foreach (var c in Cells(gaps[i]))
                {
                    if (owner.TryGetValue(c, out int other)) Union(i, other);
                    else owner[c] = i;
                }
            }
            foreach (var pair in owner)
            {
                foreach (var d in new[] { Vector2Int.right, Vector2Int.up })
                    if (owner.TryGetValue(pair.Key + d, out int other))
                        Union(pair.Value, other);
            }

            var byRoot = new Dictionary<int, List<Vector2Int>>();
            foreach (var pair in owner)
            {
                int root = Root(pair.Value);
                if (!byRoot.TryGetValue(root, out var list)) byRoot[root] = list = new List<Vector2Int>();
                list.Add(pair.Key);
            }
            return new List<List<Vector2Int>>(byRoot.Values);

            int Root(int i) => parent[i] == i ? i : parent[i] = Root(parent[i]);
            void Union(int a, int b) => parent[Root(a)] = Root(b);
        }

        static IEnumerable<Vector2Int> Cells(MapGap gap)
        {
            var step = new Vector2Int(System.Math.Sign(gap.To.x - gap.From.x), System.Math.Sign(gap.To.y - gap.From.y));
            for (int i = 0; i < gap.Width; i++)
                yield return gap.From + step * i;
        }

        static void DrawBox(Tilemap walls, Vector2Int min, Vector2Int max)
        {
            Vector3 a = walls.CellToWorld((Vector3Int)min);
            Vector3 b = walls.CellToWorld((Vector3Int)(max + Vector2Int.one));
            Vector3 c = new(a.x, b.y), d = new(b.x, a.y);
            Debug.DrawLine(a, c, Color.red, DrawSeconds);
            Debug.DrawLine(c, b, Color.red, DrawSeconds);
            Debug.DrawLine(b, d, Color.red, DrawSeconds);
            Debug.DrawLine(d, a, Color.red, DrawSeconds);
            Debug.DrawLine(a, b, Color.red, DrawSeconds);
        }
    }
}
