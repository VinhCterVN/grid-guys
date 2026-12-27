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

        // Everything that moves: the guy, the ghost if present, then friends, keys and shapes.
        readonly int[] first, holes;             // start of every thing, and the hole of every shape
        readonly int firstFriend, firstKey, firstShape, ghost;
        readonly int guyCell, ring, button;
        readonly bool guyWaits;                  // until the shapes have sunk
        readonly int[] locks, hung, stones, gates;
        readonly Vector2Int hub;
        readonly int startHeight, heights, stonesFlat, gatesDown;

        // The first press and open locks persist. The last two bits only describe the paths now.
        readonly List<Path>[][] pathsAt;

        class Path
        {
            public int[] cells;
            public int[] place;   // where every cell of the board is on this path, or -1
            public int spin;
        }

        public Solver(LevelConfig level)
        {
            map = level.Cells();
            cells = map.Keys.Where(c => !"#nPp".Contains(map[c])).ToList();
            foreach (var c in cells) index[c] = index.Count;
            gone = cells.Count;
            nextTo = cells.Select(c => Ways.Where(w => index.ContainsKey(c + w)).Select(w => index[c + w]).ToArray()).ToArray();

            int[] At(string symbols) => cells.Where(c => symbols.Contains(map[c])).OrderBy(c => symbols.IndexOf(map[c])).Select(c => index[c]).ToArray();
            int One(char symbol) => At(symbol.ToString()).DefaultIfEmpty(-1).First();
            guyCell = One(LevelConfig.Guy);
            ring = One(LevelConfig.Ring);
            button = One(LevelConfig.Button);
            guyWaits = !level.HasErrands;
            int[] friends = At("fF"), keys = At("kKS"), ghosts = At("&");
            locks = At(LevelConfig.Lock.ToString());
            hung = At($"{LevelConfig.HungFriend}{LevelConfig.HungKey}{LevelConfig.HungTile}");
            stones = At("sS");
            gates = At("g");
            first = new[] { guyWaits ? gone : guyCell }.Concat(ghosts).Concat(friends).Concat(keys).Concat(At(Shapes)).ToArray();
            ghost = ghosts.Length == 0 ? -1 : 1;
            firstFriend = 1 + ghosts.Length;
            firstKey = firstFriend + friends.Length;
            firstShape = firstKey + keys.Length;
            holes = first.Skip(firstShape).Select(i => One(char.ToLower(map[cells[i]]))).ToArray();
            var wheel = map.FirstOrDefault(p => "Pp".Contains(p.Value));
            hub = wheel.Key;
            heights = wheel.Value == default ? 1 : LevelConfig.PinwheelSteps + 1;
            startHeight = wheel.Value == LevelConfig.PinwheelUp ? LevelConfig.PinwheelSteps : 0;
            int flags = 2 << locks.Length;
            if (stones.Length > 0) { stonesFlat = flags; flags <<= 1; }
            if (gates.Length > 0) { gatesDown = flags; flags <<= 1; }
            pathsAt = new List<Path>[flags][];
        }

        public int Solve()
        {
            double size = Math.Pow(gone + 1, first.Length) * (2 << locks.Length) * heights;
            if (size > int.MaxValue) throw new Exception("too many moving things to check");
            var seen = new BitArray((int)size);
            var states = new List<int>();
            int count = first.Length;
            int[] at = new int[count], next = new int[count];
            var tried = new HashSet<Path>();

            void Reach(int[] to, int open, int height, List<int> list)
            {
                open = Follow(to, open, height);
                int code = open * heights + height;
                foreach (int place in to) code = code * (gone + 1) + place;
                if (seen[code]) return;
                seen[code] = true;
                list.Add(code);
            }

            int Decode(int code, out int height)
            {
                for (int i = count - 1; i >= 0; i--, code /= gone + 1) at[i] = code % (gone + 1);
                height = code % heights;
                return code / heights;
            }

            Reach((int[])first.Clone(), 0, startHeight, states);
            for (int moves = 0; states.Count > 0; moves++)
            {
                // Opening a lock is a choice, but not a slide: the list grows while it is walked.
                for (int s = 0; s < states.Count; s++)
                {
                    int open = Decode(states[s], out int height);
                    if (Won(at)) return moves;
                    if (at[0] == gone || KeysHeld(at, open) == 0 || Closed(at[0], OpenNow(at, open, height))) continue;
                    for (int l = 0; l < locks.Length; l++)
                    {
                        if ((open >> l + 1 & 1) == 1 || !nextTo[at[0]].Contains(locks[l])) continue;
                        at.CopyTo(next, 0);
                        Reach(next, open | 2 << l, height, states);
                    }
                }

                var reached = new List<int>();
                foreach (int state in states)
                {
                    int open = Decode(state, out int height);
                    int now = OpenNow(at, open, height);
                    var paths = pathsAt[now] ??= Paths(now);
                    tried.Clear();
                    for (int t = -1; t < count; t++)
                    {
                        int cell = t < 0 ? gone : at[t];
                        if (t >= 0 && cell == gone) continue;
                        foreach (Path path in paths[cell])
                        {
                            if (!tried.Add(path)) continue;
                            int length = path.cells.Length;
                            for (int shift = path.spin == 0 ? 1 : 1 - length; shift < length; shift++)
                            {
                                if (shift == 0) continue;
                                for (int i = 0; i < count; i++)
                                {
                                    int p = path.place[at[i]];
                                    next[i] = p < 0 ? at[i] : path.cells[(p + shift + length) % length];
                                }
                                Reach(next, open, Mathf.Clamp(height + shift * path.spin, 0, heights - 1), reached);
                            }
                        }
                    }
                }
                states = reached;
            }
            return -1;
        }

        // Everything that happens by itself after a slide, and the taps that can only help. Returns what is open now.
        int Follow(int[] at, int open, int height)
        {
            for (int i = firstShape; i < at.Length; i++) if (at[i] == holes[i - firstShape]) at[i] = gone;
            if (OnButton(at)) open |= 1;
            if (at[0] == gone)
            {
                if (guyWaits && guyCell >= 0 && ShapesSunk(at)) at[0] = guyCell;
                return open;
            }
            int now = OpenNow(at, open, height);
            if (Closed(at[0], now)) return open;
            for (int i = firstFriend; i < firstShape; i++)
                if (at[i] != gone && !Closed(at[i], now) && Array.IndexOf(nextTo[at[0]], at[i]) >= 0) at[i] = gone;
            return open;
        }

        bool OnButton(int[] at) => at[0] == button || (ghost >= 0 && at[ghost] == button);

        int OpenNow(int[] at, int open, int height) => open
            | (height == LevelConfig.PinwheelSteps ? stonesFlat : 0)
            | (gatesDown != 0 && OnButton(at) ? gatesDown : 0);

        bool ShapesSunk(int[] at)
        {
            for (int i = firstShape; i < at.Length; i++) if (at[i] != gone) return false;
            return true;
        }

        bool Won(int[] at)
        {
            for (int i = firstFriend; i < firstKey; i++) if (at[i] != gone) return false;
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
            if (stonesFlat != 0 && (open & stonesFlat) == 0 && Array.IndexOf(stones, cell) >= 0) return true;
            if (gatesDown != 0 && (open & gatesDown) == 0 && Array.IndexOf(gates, cell) >= 0) return true;
            int l = Array.IndexOf(locks, cell);
            return l >= 0 ? (open >> l + 1 & 1) == 0 : (open & 1) == 0 && Array.IndexOf(hung, cell) >= 0;
        }

        // Every different path, listed under each of its cells.
        List<Path>[] Paths(int open)
        {
            char Kind(Vector2Int c) => !map.ContainsKey(c) ? SlidePath.Edge
                : !index.TryGetValue(c, out int i) || Closed(i, open) ? SlidePath.Wall : SlidePath.Tile;

            var paths = Enumerable.Range(0, gone + 1).Select(_ => new List<Path>()).ToArray();
            var known = new HashSet<string>();
            foreach (var start in cells)
                foreach (var dir in Ways)
                {
                    var route = SlidePath.Build(Kind, start, dir, out bool closed, out _);
                    if (route == null) continue;
                    int[] line = route.Select(c => index[c]).ToArray();
                    int length = line.Length;
                    // Reversing a path or starting elsewhere on a loop gives the same moves.
                    int from = closed ? Array.IndexOf(line, line.Min()) : line[0] < line[length - 1] ? 0 : length - 1;
                    int step = closed ? (line[(from + 1) % length] < line[(from + length - 1) % length] ? 1 : -1)
                        : from == 0 ? 1 : -1;
                    var order = Enumerable.Range(0, length).Select(i => line[(from + i * step + length) % length]);
                    if (!known.Add($"{closed}:{string.Join(",", order)}")) continue;
                    var path = new Path
                    {
                        cells = line,
                        place = Enumerable.Range(0, gone + 1).Select(c => Array.IndexOf(line, c)).ToArray(),
                        spin = heights == 1 ? 0 : SlidePath.Spin(route, closed, hub)
                    };
                    if (path.spin != 0) paths[gone].Add(path);
                    else foreach (int cell in line) paths[cell].Add(path);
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
        Need(all.All(c => ".#BCWbcw@onklf*KF^PpsSg&".Contains(c)), "unknown character in the map");
        Need(level.HasErrands || all.Any(c => Shapes.Contains(c)), "there is nothing to do");
        foreach (char s in Shapes)
        {
            int shapes = all.Count(c => c == s), holes = all.Count(c => c == char.ToLower(s));
            Need(shapes <= 1 && shapes == holes, $"'{s}' needs exactly one shape and one hole");
        }

        int Count(string symbols) => all.Count(c => symbols.Contains(c));
        Need(Count("kKS") >= Count("l"), "there are more locks than keys");
        Need(Count("kKS") <= 2, "the screen has room for two keys");
        Need(Count("Pp") <= 1, "there can be only one pinwheel");
        Need((Count("Pp") > 0) == (Count("sS") > 0), "a pinwheel and its stones need each other");
        Need(Count("&") <= 1, "there can be only one ghost");
        Need(Count("&") == 0 || Count("*") == 1, "a ghost needs one button");
        Need(Count("*") == (Count("KF^g") > 0 ? 1 : 0), "gates and things that hang need one button, and the button needs something to move");
        Need(!level.HasErrands || Count("@") == 1, "errands need a guy");

        int[] wayOut = new[] { LevelConfig.Guy, LevelConfig.Ring, LevelConfig.Door }.Select(s => all.Count(c => c == s)).ToArray();
        if (wayOut.All(n => n == 0)) return;
        Need(wayOut.All(n => n == 1), "a way out needs one '@', one 'o' and one 'n'");
        var map = level.Cells();
        Vector2Int door = map.First(p => p.Value == LevelConfig.Door).Key - map.First(p => p.Value == LevelConfig.Ring).Key;
        Need(door == Vector2Int.up || door == Vector2Int.left, "the door must be up-right or up-left of the ring, or the player sees its back");
    }
}
