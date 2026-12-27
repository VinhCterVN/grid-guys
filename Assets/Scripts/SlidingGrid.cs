using System;
using System.Collections.Generic;
using UnityEngine;

// Dragging and settling lines of tiles. Whoever extends this fills `tiles` and `walls`.
// Uses the old Input Manager (Player Settings > Active Input Handling = Old or Both).
public abstract class SlidingGrid : MonoBehaviour
{
    public float momentum = 0.12f;   // seconds of flick speed added on release
    public float settleTime = 0.08f;

    [Header("Look while sliding")]
    [Tooltip("How round a tile is on its way from one cell (0) to the next (1).")]
    [SerializeField] AnimationCurve roundness = new AnimationCurve(
        new Keyframe(0, 0, 3.4f, 3.4f), new Keyframe(0.5f, 1, 0, 0), new Keyframe(1, 0, -3.4f, -3.4f));
    [Tooltip("Outline on the touched tile.")]
    [SerializeField] Transform mark;
    [Tooltip("Thick part of the outline, on the side the tile moves to.")]
    [SerializeField] Transform markBar;

    const float dragStart = 0.12f;   // cells a finger moves before it counts as a drag

    static readonly int Slide = Shader.PropertyToID("_Slide");
    MaterialPropertyBlock look;

    protected readonly Dictionary<Vector2Int, Transform> tiles = new Dictionary<Vector2Int, Transform>();
    protected readonly HashSet<Vector2Int> walls = new HashSet<Vector2Int>();
    Transform ghost, ghostOf;        // copy of the tile that is leaving at one end, entering at the other

    List<Vector2Int> path;           // cells that move together; null until the drag direction is known
    bool closed, dragging, settling;
    bool still;                      // the finger has not moved since it landed: a tap so far
    int held;                        // index in path of the touched cell
    float offset, velocity, settleVelocity, target;
    Vector2Int startCell;
    Vector2 pressPos, lastPos;

    void Update()
    {
        if (settling) { Settle(); return; }

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Vector2 pointer = ray.GetPoint(-ray.origin.z / ray.direction.z);   // where the finger meets the floor
        if (Input.GetMouseButtonDown(0))
        {
            still = true;
            pressPos = pointer;
            Press(pointer);
        }
        if (dragging) Drag(pointer);
        else if (Vector2.Distance(pointer, pressPos) >= dragStart) still = false;
        if (Input.GetMouseButton(0)) return;
        if (dragging) Release();
        if (still) Tap(pressPos);
        still = false;
    }

    protected bool Sliding => path != null;

    // Pointer positions are on the floor, in cells.
    public void Press(Vector2 pointer)
    {
        if (settling || !tiles.ContainsKey(Vector2Int.RoundToInt(pointer))) return;
        dragging = true;
        startCell = Vector2Int.RoundToInt(pointer);
        pressPos = lastPos = pointer;
        ShowMark(tiles[startCell], 0);
    }

    public void Drag(Vector2 pointer)
    {
        if (path == null) TryStartPath(pointer);
        if (path == null) return;
        float moved = SlidePath.Project(path, closed, held + offset, pointer - lastPos);
        offset += moved;
        velocity = Mathf.Lerp(velocity, moved / Mathf.Max(Time.deltaTime, 0.0001f), 0.3f);
        Draw();
        ShowMark(tiles[startCell], moved);
        lastPos = pointer;
    }

    // Pausing in the middle of a drag must not leave the tiles between cells.
    void OnDisable()
    {
        if (dragging) Release();
        still = false;
    }

    public void Release()
    {
        dragging = false;
        mark.gameObject.SetActive(false);
        if (path == null) return;
        target = Mathf.Round(offset + velocity * momentum);
        settleVelocity = velocity;
        settling = true;
    }

    // The path is chosen once, when the finger has moved far enough to show a direction.
    void TryStartPath(Vector2 pointer)
    {
        Vector2 delta = pointer - pressPos;
        if (delta.magnitude < dragStart) return;
        still = false;
        Vector2Int dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
            ? new Vector2Int(delta.x > 0 ? 1 : -1, 0)
            : new Vector2Int(0, delta.y > 0 ? 1 : -1);
        path = SlidePath.Build(Kind, startCell, dir, out closed, out held);
        offset = velocity = 0;
        if (path == null) pressPos = lastPos = pointer;   // blocked that way: let the player try another direction
        else Sounds.Play(Sound.Slide);
    }

    char Kind(Vector2Int cell) =>
        tiles.ContainsKey(cell) ? SlidePath.Tile : walls.Contains(cell) ? SlidePath.Wall : SlidePath.Edge;

    void Draw()
    {
        int n = path.Count;
        bool ghostUsed = false;
        for (int i = 0; i < n; i++)
        {
            Transform tile = tiles[path[i]];
            float p = Mathf.Repeat(i + offset, n);
            int a = Mathf.Min((int)p, n - 1);
            float f = p - a;
            tile.localScale = Vector3.one;
            Look(tile, roundness.Evaluate(f), 1);

            if (closed || a < n - 1)
            {
                tile.position = Vector2.Lerp(path[a], path[(a + 1) % n], f);
                continue;
            }

            // Open path: the tile leaves at one end while its ghost enters at the other.
            tile.position = path[n - 1] + (Vector2)(path[n - 1] - path[n - 2]) * f;
            tile.localScale = Vector3.one * (1 - f);
            if (f < 0.001f) continue;
            if (ghost == null || ghostOf != tile)
            {
                if (ghost != null) Destroy(ghost.gameObject);
                ghost = Instantiate(tile, transform);
                ghostOf = tile;
            }
            ghost.position = path[0] - (Vector2)(path[1] - path[0]) * (1 - f);
            ghost.localScale = Vector3.one * f;
            Look(ghost, roundness.Evaluate(f), 1);
            ghostUsed = true;
        }
        if (!ghostUsed && ghost != null) { Destroy(ghost.gameObject); ghost = null; }
    }

    // A tile is a rounded diamond on its cell and nearly a circle between two cells.
    void Look(Transform tile, float round, float held)
    {
        look ??= new MaterialPropertyBlock();
        look.SetVector(Slide, new Vector4(round, held));
        tile.GetComponent<Renderer>().SetPropertyBlock(look);
    }

    void ShowMark(Transform tile, float moved)
    {
        mark.gameObject.SetActive(true);
        mark.position = new Vector3(tile.position.x, tile.position.y, mark.position.z);   // stays just above the tiles
        mark.localScale = tile.localScale;
        if (path == null) markBar.gameObject.SetActive(false);
        if (path == null || Mathf.Abs(moved) < 0.002f) return;
        markBar.gameObject.SetActive(true);
        Vector2 way = SlidePath.Tangent(path, closed, held + offset) * Mathf.Sign(moved);
        markBar.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-way.x, way.y) * Mathf.Rad2Deg);
    }

    void Settle()
    {
        offset = Mathf.SmoothDamp(offset, target, ref settleVelocity, settleTime);
        bool done = Mathf.Abs(offset - target) < 0.005f && Mathf.Abs(settleVelocity) < 0.1f;
        if (done) offset = target;
        Draw();
        if (!done) return;

        // Only now does the grid data change: every tile moves a whole number of cells.
        int n = path.Count, shift = Mathf.RoundToInt(target);
        var old = path.ConvertAll(c => tiles[c]);
        foreach (var tile in old) Look(tile, 0, 0);
        for (int i = 0; i < n; i++) tiles[path[SlidePath.Mod(i + shift, n)]] = old[i];
        path = null;
        settling = false;
        Settled();
    }

    // The finger came and went without dragging. `pointer` is on the floor, in cells, and may be off the board.
    public virtual void Tap(Vector2 pointer) { }

    // A slide has ended and every tile is on a cell.
    protected virtual void Settled() { }

    [ContextMenu("Self check")]
    void SelfCheck() { SlidePath.SelfCheck(); Debug.Log("SlidePath OK"); }
}

public static class SlidePath
{
    public const char Tile = '.', Wall = '#', Edge = '_';

    public static int Mod(int a, int n) => ((a % n) + n) % n;

    // Cells that move together when `start` is dragged towards `dir`, ordered along the drag. Null if it cannot move.
    // The path depends on the touched cell AND the direction: it is walked outwards from the touched cell, both ways.
    public static List<Vector2Int> Build(Func<Vector2Int, char> kind, Vector2Int start, Vector2Int dir, out bool closed, out int held)
    {
        closed = false;
        held = 0;
        if (kind(start) != Tile || (kind(start + dir) == Wall && kind(start - dir) == Wall)) return null;

        var seen = new HashSet<Vector2Int> { start };
        Route ahead = Walk(kind, start, dir, start, dir, seen);
        closed = ahead.closed;
        seen.UnionWith(ahead.cells);
        var path = closed ? new List<Vector2Int>() : Walk(kind, start, -dir, start, -dir, seen).cells;

        path.Reverse();
        held = path.Count;
        path.Add(start);
        path.AddRange(ahead.cells);
        return path.Count > 1 ? path : null;
    }

    class Route
    {
        public List<Vector2Int> cells = new List<Vector2Int>();
        public int turns;
        public bool finished, closed;   // finished = reached the grid edge or closed a loop; otherwise a dead end

        public bool BetterThan(Route other)
        {
            if (other == null) return true;
            if (finished != other.finished) return finished;
            if (turns != other.turns) return turns < other.turns;
            return cells.Count < other.cells.Count;
        }
    }

    // `main` is the drag direction. The walk leaves it only to get around a wall, and returns to it as soon as it can.
    // shortcut: a detour that re-enters `main` into a dead end is not retried; add backtracking if a level needs it.
    static Route Walk(Func<Vector2Int, char> kind, Vector2Int start, Vector2Int main, Vector2Int at, Vector2Int move, HashSet<Vector2Int> seen)
    {
        var route = new Route();
        seen = new HashSet<Vector2Int>(seen);
        bool CanGo(Vector2Int d)
        {
            Vector2Int to = at + d;
            if (to == start) return d == main;   // back where we began, still going the same way: a closed loop
            return kind(to) == Edge || (kind(to) == Tile && !seen.Contains(to));
        }

        while (true)
        {
            Vector2Int next;
            bool sideways = move != main && move != -main;
            if (move != -main && CanGo(main)) next = main;       // 1. the drag direction always wins
            else if (CanGo(move)) next = move;                   // 2. otherwise keep following the wall
            else if (sideways && CanGo(-main)) next = -main;     // 3. pocket: turn back
            else if (sideways) return route;
            else
            {
                // 4. hit a wall head-on: try both sides, keep the one that reaches the edge with fewest turns
                Route best = null;
                var side = new Vector2Int(-main.y, main.x);
                foreach (var d in new[] { side, -side })
                {
                    if (!CanGo(d)) continue;
                    var option = new Route { finished = true };
                    if (kind(at + d) != Edge)
                    {
                        seen.Add(at + d);
                        option = Walk(kind, start, main, at + d, d, seen);
                        seen.Remove(at + d);
                        option.cells.Insert(0, at + d);
                    }
                    option.turns++;
                    if (option.BetterThan(best)) best = option;
                }
                if (best == null) return route;
                route.cells.AddRange(best.cells);
                route.turns += best.turns;
                route.finished = best.finished;
                route.closed = best.closed;
                return route;
            }

            if (at + next == start) { route.finished = route.closed = true; return route; }
            if (kind(at + next) == Edge) { route.finished = true; return route; }
            if (next != move) route.turns++;
            at += next;
            move = next;
            seen.Add(at);
            route.cells.Add(at);
        }
    }

    // Finger movement measured along the path at position p, so the finger can follow the tiles around a corner.
    public static float Project(List<Vector2Int> path, bool closed, float p, Vector2 delta)
    {
        // Also look 0.25 cells past p, so a corner can be turned slightly before it is reached.
        float Along(float at) => Vector2.Dot(delta, Tangent(path, closed, at));
        float forward = Mathf.Max(0, Along(p + 0.001f), Along(p + 0.25f));
        float backward = Mathf.Min(0, Along(p - 0.001f), Along(p - 0.25f));
        return forward + backward;
    }

    public static Vector2 Tangent(List<Vector2Int> path, bool closed, float p)
    {
        int n = path.Count, a = Mod(Mathf.FloorToInt(p), n);
        if (!closed && a == n - 1) a = n - 2;
        return path[(a + 1) % n] - path[a];
    }

    // The level recorded in gameplay.mp4, as far as it is visible. x = 0..9, y = 0 (bottom) .. 10.
    public const string VideoLevel =
        "#######.##\n" +
        "#######.##\n" +
        "####....##\n" +
        "#######.##\n" +   // x7: gate A, later raised
        "#######..#\n" +
        "....###...\n" +
        "........._\n" +   // x6: gate B, later raised
        "......#.__\n" +
        "_.....#___\n" +
        "__....____\n" +
        "___.._____";

    public static void SelfCheck()
    {
        Vector2Int up = Vector2Int.up, down = Vector2Int.down, left = Vector2Int.left, right = Vector2Int.right;
        string open = VideoLevel;
        string gateA = Raise(open, 7, 7), gatesAB = Raise(gateA, 6, 4);

        // Drags seen in gameplay.mp4: first cell, last cell, number of cells.
        Expect("5.5s row, around the rock", open, 2, 5, right, "0,5 8,4 10");
        Expect("7.9s column, then left", open, 2, 2, up, "2,1 0,5 7");
        Expect("10.1s", open, 3, 3, up, "3,0 0,5 9");
        Expect("11.7s", open, 1, 3, up, "1,2 0,5 5");
        Expect("14.4s goes right, gate A open", open, 4, 2, up, "4,0 7,10 14");
        Expect("16.8s goes left, gate A raised", gateA, 5, 1, up, "5,1 0,5 10");
        Expect("24.6s U-turn", gateA, 8, 5, up, "8,4 7,3 7");
        Expect("26.8s row, then down", gatesAB, 4, 4, right, "0,4 5,1 9");
        Expect("31.5s", gatesAB, 5, 3, right, "0,3 5,1 8");
        Expect("38.0s", gatesAB, 5, 1, up, "5,1 0,5 10");
        Expect("44.5s same cells as 38.0s", gatesAB, 2, 5, right, "0,5 5,1 10");
        Expect("42.5s cell of that path, other path", gatesAB, 4, 4, left, "5,1 0,4 9");
        Expect("47.5s", gatesAB, 0, 4, up, "0,3 0,5 3");

        Expect("plain row", "...\n...\n...", 1, 2, right, "0,2 2,2 3");
        Expect("closed ring", "######\n#....#\n#.##.#\n#....#\n######", 2, 3, right, "2,3 1,3 10", true);
        Expect("single tile", "###\n#.#\n###", 1, 1, right, "");
    }

    static string Raise(string map, int x, int y)
    {
        string[] rows = map.Split('\n');
        int r = rows.Length - 1 - y;
        rows[r] = rows[r].Remove(x, 1).Insert(x, "#");
        return string.Join("\n", rows);
    }

    static void Expect(string name, string map, int x, int y, Vector2Int dir, string want, bool loop = false)
    {
        string[] rows = map.Split('\n');
        char Kind(Vector2Int c) => c.y < 0 || c.y >= rows.Length || c.x < 0 || c.x >= rows[0].Length ? Edge : rows[rows.Length - 1 - c.y][c.x];
        var start = new Vector2Int(x, y);
        var path = Build(Kind, start, dir, out bool closed, out int held);
        string got = path == null ? "" : $"{path[0].x},{path[0].y} {path[path.Count - 1].x},{path[path.Count - 1].y} {path.Count}";
        bool ok = got == want && closed == loop && (path == null || path[held] == start);
        for (int i = 1; ok && path != null && i < path.Count; i++) ok = (path[i] - path[i - 1]).sqrMagnitude == 1;
        if (!ok) throw new Exception($"{name}: wanted '{want}', got '{got}', closed={closed}");
    }
}
