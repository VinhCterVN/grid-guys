using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Proves that a level can be won, by trying every position the shapes can reach.
public static class LevelCheck
{
    [MenuItem("Grid Guys/Check levels")]
    public static void CheckAll()
    {
        string[] guids = AssetDatabase.FindAssets("t:LevelConfig");
        if (guids.Length == 0) throw new Exception("No levels found");
        foreach (string guid in guids)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelConfig>(AssetDatabase.GUIDToAssetPath(guid));
            int moves = MinMoves(level);
            if (moves < 0) throw new Exception($"{level.name}: cannot be solved");
            Debug.Log($"{level.name}: solvable in {moves} moves");
        }
    }

    // Fewest moves to sink every shape, or -1.
    public static int MinMoves(LevelConfig level)
    {
        Validate(level);
        var map = level.Cells();
        var cells = map.Keys.Where(c => map[c] != SlidePath.Wall).ToList();
        var index = new Dictionary<Vector2Int, int>();
        foreach (var c in cells) index[c] = index.Count;
        char Kind(Vector2Int c) => !map.TryGetValue(c, out char k) ? SlidePath.Edge : k == SlidePath.Wall ? SlidePath.Wall : SlidePath.Tile;

        // Every different path, listed under each of its cells.
        var pathsAt = cells.Select(_ => new List<int[]>()).ToArray();
        var known = new HashSet<string>();
        foreach (var start in cells)
            foreach (var dir in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                int[] path = SlidePath.Build(Kind, start, dir, out _, out _)?.Select(c => index[c]).ToArray();
                if (path == null || !known.Add(string.Join(",", path))) continue;
                foreach (int cell in path) pathsAt[cell].Add(path);
            }

        // A state is one number: the cell of each shape in base `gone + 1`, where `gone` means sunk.
        int gone = cells.Count;
        char[] shapes = map.Values.Where(char.IsUpper).ToArray();
        int[] holes = shapes.Select(s => index[map.First(p => p.Value == char.ToLower(s)).Key]).ToArray();
        int Encode(int[] at) => at.Aggregate(0, (sum, cell) => sum * (gone + 1) + cell);
        int solved = Encode(shapes.Select(_ => gone).ToArray());

        int[] first = shapes.Select(s => index[map.First(p => p.Value == s).Key]).ToArray();
        var seen = new bool[solved + 1];
        var states = new List<int> { Encode(first) };
        seen[states[0]] = true;
        int[] at = new int[shapes.Length], next = new int[shapes.Length];
        for (int moves = 0; states.Count > 0; moves++)
        {
            var reached = new List<int>();
            foreach (int state in states)
            {
                if (state == solved) return moves;
                for (int i = shapes.Length - 1, rest = state; i >= 0; i--, rest /= gone + 1) at[i] = rest % (gone + 1);
                foreach (int cell in at)
                {
                    if (cell == gone) continue;
                    foreach (int[] path in pathsAt[cell])
                        for (int shift = 1; shift < path.Length; shift++)
                        {
                            for (int i = 0; i < at.Length; i++)
                            {
                                int p = Array.IndexOf(path, at[i]);
                                next[i] = p < 0 ? at[i] : path[(p + shift) % path.Length];
                                if (next[i] == holes[i]) next[i] = gone;
                            }
                            int code = 0;
                            foreach (int n in next) code = code * (gone + 1) + n;
                            if (seen[code]) continue;
                            seen[code] = true;
                            reached.Add(code);
                        }
                }
            }
            states = reached;
        }
        return -1;
    }

    static void Validate(LevelConfig level)
    {
        void Need(bool ok, string problem) { if (!ok) throw new Exception($"{level.name}: {problem}"); }

        string[] rows = level.map.Replace("\r", "").Replace(" ", "").Trim('\n').Split('\n');
        Need(rows.Length % 2 == 1, "the map needs an odd number of rows");
        for (int r = 0; r < rows.Length; r++)
            Need(rows[r].Length == rows[0].Length - r % 2, $"row {r + 1} has the wrong length");

        string all = string.Concat(rows);
        Need(all.All(c => ".#BCWbcw".Contains(c)), "unknown character in the map");
        Need(all.Any(char.IsUpper), "there is no shape");
        foreach (char s in "BCW")
        {
            int shapes = all.Count(c => c == s), holes = all.Count(c => c == char.ToLower(s));
            Need(shapes <= 1 && shapes == holes, $"'{s}' needs exactly one shape and one hole");
        }
    }
}
