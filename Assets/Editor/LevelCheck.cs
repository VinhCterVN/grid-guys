using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Proves that a level can be won, by trying every position the shapes can reach.
public static class LevelCheck
{
    const string Shapes = "BCW";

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

    // Fewest slides to finish the level, or -1. Tapping something the guy stands next to is free.
    public static int MinMoves(LevelConfig level)
    {
        Validate(level);
        return new Solver(level).Solve();
    }

    // Plays by the rules of Board, on numbers instead of objects.
    class Solver
    {
        static readonly Vector2Int[] Ways = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        readonly Dictionary<Vector2Int, char> map;
        readonly List<Vector2Int> cells;
        readonly Dictionary<Vector2Int, int> index = new Dictionary<Vector2Int, int>();
        readonly int[][] nextTo;                 // neighbours of every cell
        readonly int gone;                       // place of a sunk shape, cheered friend, taken key, or a guy who is not there yet

        // Everything that moves: the guy, then friends, keys and shapes.
        readonly char[] things;
        readonly int[] first, holes;             // start of every thing, and the hole of every shape
        readonly int firstKey, firstShape;
        readonly int guyCell, ring, button;
        readonly bool guyWaits;                  // until the shapes have sunk
        readonly int[] locks, hung;

        // What is open: bit 0 the button is pressed, then one bit for every open lock. Each way has its own paths.
        readonly List<Path>[][] pathsAt;

        class Path
        {
            public int[] cells;
            public int[] place;   // where every cell of the board is on this path, or -1
        }

        public Solver(LevelConfig level)
        {
            map = level.Cells();
            cells = map.Keys.Where(c => map[c] != SlidePath.Wall && map[c] != LevelConfig.Door).ToList();
            foreach (var c in cells) index[c] = index.Count;
            gone = cells.Count;
            nextTo = cells.Select(c => Ways.Where(w => index.ContainsKey(c + w)).Select(w => index[c + w]).ToArray()).ToArray();

            int[] At(string symbols) => cells.Where(c => symbols.Contains(map[c])).OrderBy(c => symbols.IndexOf(map[c])).Select(c => index[c]).ToArray();
            int One(char symbol) => At(symbol.ToString()).DefaultIfEmpty(-1).First();
            guyCell = One(LevelConfig.Guy);
            ring = One(LevelConfig.Ring);
            button = One(LevelConfig.Button);
            guyWaits = !level.HasErrands;
            int[] friends = At($"{LevelConfig.Friend}{LevelConfig.HungFriend}"), keys = At($"{LevelConfig.Key}{LevelConfig.HungKey}");
            locks = At(LevelConfig.Lock.ToString());
            hung = At($"{LevelConfig.HungFriend}{LevelConfig.HungKey}{LevelConfig.HungTile}");
            first = new[] { guyWaits ? gone : guyCell }.Concat(friends).Concat(keys).Concat(At(Shapes)).ToArray();
            things = first.Select(i => i == gone ? LevelConfig.Guy : map[cells[i]]).ToArray();
            firstKey = 1 + friends.Length;
            firstShape = firstKey + keys.Length;
            holes = things.Select(t => Shapes.Contains(t) ? One(char.ToLower(t)) : -1).ToArray();
            pathsAt = new List<Path>[2 << locks.Length][];
        }

        public int Solve()
        {
            double size = Math.Pow(gone + 1, first.Length) * pathsAt.Length;
            if (size > int.MaxValue) throw new Exception("too many moving things to check");
            var seen = new BitArray((int)size);
            var states = new List<int>();
            int count = first.Length;
            int[] at = new int[count], next = new int[count];

            void Reach(int[] to, int open, List<int> list)
            {
                open = Follow(to, open);
                int code = open;
                foreach (int place in to) code = code * (gone + 1) + place;
                if (seen[code]) return;
                seen[code] = true;
                list.Add(code);
            }

            int Decode(int code)
            {
                for (int i = count - 1; i >= 0; i--, code /= gone + 1) at[i] = code % (gone + 1);
                return code;
            }

            Reach((int[])first.Clone(), 0, states);
            for (int moves = 0; states.Count > 0; moves++)
            {
                // Opening a lock is a choice, but not a slide: the list grows while it is walked.
                for (int s = 0; s < states.Count; s++)
                {
                    int open = Decode(states[s]);
                    if (Won(at)) return moves;
                    if (at[0] == gone || KeysHeld(at, open) == 0) continue;
                    for (int l = 0; l < locks.Length; l++)
                    {
                        if ((open >> l + 1 & 1) == 1 || !nextTo[at[0]].Contains(locks[l])) continue;
                        at.CopyTo(next, 0);
                        Reach(next, open | 2 << l, states);
                    }
                }

                var reached = new List<int>();
                foreach (int state in states)
                {
                    int open = Decode(state);
                    var paths = pathsAt[open] ??= Paths(open);
                    for (int t = 0; t < count; t++)
                    {
                        if (at[t] == gone) continue;
                        foreach (Path path in paths[at[t]])
                            for (int shift = 1; shift < path.cells.Length; shift++)
                            {
                                for (int i = 0; i < count; i++)
                                {
                                    int p = path.place[at[i]];
                                    next[i] = p < 0 ? at[i] : path.cells[(p + shift) % path.cells.Length];
                                }
                                Reach(next, open, reached);
                            }
                    }
                }
                states = reached;
            }
            return -1;
        }

        // Everything that happens by itself after a slide, and the taps that can only help. Returns what is open now.
        int Follow(int[] at, int open)
        {
            for (int i = firstShape; i < at.Length; i++) if (at[i] == holes[i]) at[i] = gone;
            if (at[0] == gone)
            {
                if (guyWaits && guyCell >= 0 && ShapesSunk(at)) at[0] = guyCell;
                return open;
            }
            if (at[0] == button) open |= 1;
            for (int i = 1; i < firstShape; i++)
                if (at[i] != gone && !Closed(at[i], open) && Array.IndexOf(nextTo[at[0]], at[i]) >= 0) at[i] = gone;
            return open;
        }

        bool ShapesSunk(int[] at)
        {
            for (int i = firstShape; i < at.Length; i++) if (at[i] != gone) return false;
            return true;
        }

        bool Won(int[] at)
        {
            for (int i = 1; i < firstKey; i++) if (at[i] != gone) return false;
            return ShapesSunk(at) && (ring < 0 || at[0] == ring);
        }

        int KeysHeld(int[] at, int open)
        {
            int held = 0;
            for (int i = firstKey; i < firstShape; i++) if (at[i] == gone) held++;
            for (int l = 0; l < locks.Length; l++) held -= open >> l + 1 & 1;
            return held;
        }

        bool Closed(int cell, int open)
        {
            int l = Array.IndexOf(locks, cell);
            return l >= 0 ? (open >> l + 1 & 1) == 0 : (open & 1) == 0 && Array.IndexOf(hung, cell) >= 0;
        }

        // Every different path, listed under each of its cells.
        List<Path>[] Paths(int open)
        {
            char Kind(Vector2Int c) => !map.ContainsKey(c) ? SlidePath.Edge
                : !index.TryGetValue(c, out int i) || Closed(i, open) ? SlidePath.Wall : SlidePath.Tile;

            var paths = cells.Select(_ => new List<Path>()).ToArray();
            var known = new HashSet<string>();
            foreach (var start in cells)
                foreach (var dir in Ways)
                {
                    int[] line = SlidePath.Build(Kind, start, dir, out _, out _)?.Select(c => index[c]).ToArray();
                    if (line == null || !known.Add(string.Join(",", line))) continue;
                    var path = new Path { cells = line, place = Enumerable.Range(0, gone + 1).Select(c => Array.IndexOf(line, c)).ToArray() };
                    foreach (int cell in line) paths[cell].Add(path);
                }
            return paths;
        }
    }

    static void Validate(LevelConfig level)
    {
        void Need(bool ok, string problem) { if (!ok) throw new Exception($"{level.name}: {problem}"); }

        string[] rows = level.map.Replace("\r", "").Replace(" ", "").Trim('\n').Split('\n');
        Need(rows.Length % 2 == 1, "the map needs an odd number of rows");
        for (int r = 0; r < rows.Length; r++)
            Need(rows[r].Length == rows[0].Length - r % 2, $"row {r + 1} has the wrong length");

        string all = string.Concat(rows);
        Need(all.All(c => ".#BCWbcw@onklf*KF^".Contains(c)), "unknown character in the map");
        Need(level.HasErrands || all.Any(c => Shapes.Contains(c)), "there is nothing to do");
        foreach (char s in Shapes)
        {
            int shapes = all.Count(c => c == s), holes = all.Count(c => c == char.ToLower(s));
            Need(shapes <= 1 && shapes == holes, $"'{s}' needs exactly one shape and one hole");
        }

        int Count(string symbols) => all.Count(c => symbols.Contains(c));
        Need(Count("kK") >= Count("l"), "there are more locks than keys");
        Need(Count("kK") <= 2, "the screen has room for two keys");
        Need(Count("*") == (Count("KF^") > 0 ? 1 : 0), "things that hang need one button, and a button needs something that hangs");
        Need(!level.HasErrands || Count("@") == 1, "errands need a guy");

        int[] wayOut = new[] { LevelConfig.Guy, LevelConfig.Ring, LevelConfig.Door }.Select(s => all.Count(c => c == s)).ToArray();
        if (wayOut.All(n => n == 0)) return;
        Need(wayOut.All(n => n == 1), "a way out needs one '@', one 'o' and one 'n'");
        var map = level.Cells();
        Vector2Int door = map.First(p => p.Value == LevelConfig.Door).Key - map.First(p => p.Value == LevelConfig.Ring).Key;
        Need(door == Vector2Int.up || door == Vector2Int.left, "the door must be up-right or up-left of the ring, or the player sees its back");
    }
}
