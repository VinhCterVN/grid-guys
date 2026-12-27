using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The sliding grid of one level: shapes ride on tiles, holes stay where they are.
[RequireComponent(typeof(BoardView))]
public class Board : SlidingGrid
{
    [Header("Prefabs")]
    [SerializeField] Transform tilePrefab;
    [SerializeField] Shape[] shapePrefabs;
    [SerializeField] Hole[] holePrefabs;
    [SerializeField] Guy guyPrefab;
    [SerializeField] Exit exitPrefab;
    [SerializeField] Key keyPrefab;
    [SerializeField] Lock lockPrefab;
    [SerializeField] Friend friendPrefab;
    [SerializeField] FloorButton buttonPrefab;
    [SerializeField] Perch perchPrefab;
    [SerializeField] Pinwheel pinwheelPrefab;
    [SerializeField] Stone stonePrefab;
    [SerializeField] Ghost ghostPrefab;

    [Header("Hierarchy")]
    [SerializeField] Transform tileRoot;
    [SerializeField] Transform holeRoot;

    [Header("Look of a tile that was not there before")]
    [SerializeField] float tileTime = 0.3f;
    [SerializeField] AnimationCurve tileSize = new AnimationCurve(
        new Keyframe(0, 0.6f, 3, 3), new Keyframe(0.5f, 1.06f, 0, 0), new Keyframe(1, 1, 0, 0));

    public event Action Leaving;   // the guy stands on the ring and walks off alone
    public event Action Won;
    public event Action<int> KeysChanged;   // how many the guy carries

    readonly Dictionary<Vector2Int, Hole> holes = new Dictionary<Vector2Int, Hole>();   // still open
    Guy guy;
    Exit exit;            // null in a level without a door
    Vector2Int guyCell, ringCell, buttonCell;
    bool shapesDone, exitShown, left;

    readonly Dictionary<Vector2Int, Lock> locks = new Dictionary<Vector2Int, Lock>();       // still shut
    readonly Dictionary<Vector2Int, Perch> perches = new Dictionary<Vector2Int, Perch>();   // still hanging
    FloorButton button;   // null in a level where nothing hangs
    int keys, sadFriends;

    readonly Dictionary<Vector2Int, Stone> stones = new Dictionary<Vector2Int, Stone>();         // follow the pinwheel
    readonly Dictionary<Vector2Int, Stone> gates = new Dictionary<Vector2Int, Stone>();          // follow the button
    readonly Dictionary<Vector2Int, Transform> raised = new Dictionary<Vector2Int, Transform>(); // tiles on a stone that is up
    Pinwheel pinwheel;
    Vector2Int pinwheelCell;
    int wound;            // height of the pinwheel before the lane started to slide
    Ghost ghost;

    public BoardView View => GetComponent<BoardView>();
    public int OpenHoles => holes.Count;
    public int Keys => keys;
    public bool Solved => holes.Count == 0 && sadFriends == 0 && (exit == null || left);

    // Replaces whatever is on the board. In the editor this makes the preview that is saved with the scene.
    public void Build(LevelConfig level)
    {
        View.Show(level);
        foreach (var root in new[] { tileRoot, holeRoot, View.PropRoot }) Clear(root);
        tiles.Clear();
        walls.Clear();
        holes.Clear();
        locks.Clear();
        perches.Clear();
        stones.Clear();
        gates.Clear();
        raised.Clear();
        guy = null;
        ghost = null;
        exit = null;
        button = null;
        pinwheel = null;
        keys = sadFriends = 0;
        shapesDone = exitShown = left = false;
        Vector2Int doorCell = default;

        foreach (var pair in level.Cells())
        {
            Vector2Int cell = pair.Key;
            if (pair.Value == LevelConfig.Door) doorCell = cell;
            if (pair.Value == SlidePath.Wall || pair.Value == LevelConfig.Door) { walls.Add(cell); continue; }
            if (pair.Value == LevelConfig.Lock)
            {
                walls.Add(cell);
                locks[cell] = Place(lockPrefab, cell);
                continue;
            }
            if (pair.Value == LevelConfig.PinwheelUp || pair.Value == LevelConfig.PinwheelDown)
            {
                walls.Add(cell);
                pinwheelCell = cell;
                pinwheel = Place(pinwheelPrefab, cell);
                wound = pair.Value == LevelConfig.PinwheelUp ? LevelConfig.PinwheelSteps : 0;
                pinwheel.SetHeight(wound);
                continue;
            }
            if (pair.Value == LevelConfig.HungKey || pair.Value == LevelConfig.HungFriend || pair.Value == LevelConfig.HungTile)
            {
                walls.Add(cell);
                perches[cell] = Place(perchPrefab, cell);
                if (pair.Value == LevelConfig.HungKey) Spawn(keyPrefab, perches[cell].Top);
                if (pair.Value == LevelConfig.HungFriend) Spawn(friendPrefab, perches[cell].Top);
                if (pair.Value == LevelConfig.HungFriend) sadFriends++;
                continue;
            }

            var tile = tiles[cell] = Spawn(tilePrefab, tileRoot);
            tile.localPosition = (Vector2)cell;

            var shape = shapePrefabs.FirstOrDefault(s => s.Symbol == pair.Value);
            if (shape != null) Spawn(shape, tile);

            if (pair.Value == LevelConfig.Guy)
            {
                guyCell = cell;
                guy = Spawn(guyPrefab, tile);
            }
            if (pair.Value == LevelConfig.Ring)
            {
                ringCell = cell;
                exit = Place(exitPrefab, cell);
            }
            if (pair.Value == LevelConfig.Ghost) ghost = Spawn(ghostPrefab, tile);
            if (pair.Value == LevelConfig.Key || pair.Value == LevelConfig.KeyStone) Spawn(keyPrefab, tile);
            if (pair.Value == LevelConfig.Stone || pair.Value == LevelConfig.KeyStone) stones[cell] = Place(stonePrefab, cell);
            if (pair.Value == LevelConfig.Gate) gates[cell] = Place(stonePrefab, cell);
            if (pair.Value == LevelConfig.Friend)
            {
                Spawn(friendPrefab, tile);
                sadFriends++;
            }
            if (pair.Value == LevelConfig.Button)
            {
                buttonCell = cell;
                button = Place(buttonPrefab, cell);
            }

            var hole = holePrefabs.FirstOrDefault(h => h.Symbol == pair.Value);
            if (hole != null) holes[cell] = Place(hole, cell);
        }
        shapesDone = holes.Count == 0;
        foreach (var pair in stones) StartAt(pair.Key, pair.Value, StoneLift);
        foreach (var pair in gates) StartAt(pair.Key, pair.Value, 1);

        if (exit != null)
        {
            exit.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (Vector2)(doorCell - ringCell));
            // The preview in the editor shows them, the player has to earn them.
            if (Application.isPlaying)
            {
                exitShown = shapesDone && sadFriends == 0;
                exit.gameObject.SetActive(exitShown);
                guy.gameObject.SetActive(level.HasErrands);
            }
        }

        foreach (var prop in level.props)
        {
            var t = Spawn(prop.prefab, View.PropRoot).transform;
            t.localPosition = prop.cell;
            t.localRotation = Quaternion.Euler(0, 0, prop.angle);
        }
    }

    // On the floor, where it stays while the tiles slide.
    T Place<T>(T prefab, Vector2Int cell) where T : Component
    {
        T thing = Spawn(prefab, holeRoot);
        thing.transform.localPosition = (Vector2)cell;
        return thing;
    }

    static T Spawn<T>(T prefab, Transform parent) where T : UnityEngine.Object
    {
#if UNITY_EDITOR
        // Keeps the link to the prefab in the saved scene.
        if (!Application.isPlaying) return (T)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
#endif
        return Instantiate(prefab, parent);
    }

    static void Clear(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
            if (Application.isPlaying) Destroy(root.GetChild(i).gameObject);
            else DestroyImmediate(root.GetChild(i).gameObject);
    }

    protected override void Settled()
    {
        foreach (var cell in holes.Keys.ToArray())
        {
            var shape = tiles[cell].GetComponentInChildren<Shape>();
            if (!holes[cell].Takes(shape)) continue;
            shape.transform.SetParent(holes[cell].transform, true);   // the tile may slide on, the shape stays
            holes.Remove(cell);
            StartCoroutine(Sink(shape));
        }
        if (ButtonHeld && !button.Pressed) StartCoroutine(PressButton());
        if (!ButtonHeld && gates.Count > 0 && button.Pressed) StartCoroutine(button.Release());
        if (pinwheel != null) wound = Mathf.RoundToInt(pinwheel.Height);
        foreach (var pair in stones) SetStone(pair.Key, pair.Value, StoneLift);
        foreach (var pair in gates) SetStone(pair.Key, pair.Value, ButtonHeld ? 0 : 1);
        LookAround();
        TryLeave();
        if (Solved) enabled = false;   // no more input
    }

    protected override void Moved(List<Vector2Int> path, bool closed, float offset)
    {
        if (pinwheel == null) return;
        float height = Mathf.Clamp(wound + offset * SlidePath.Spin(path, closed, pinwheelCell), 0, LevelConfig.PinwheelSteps);
        if (height == pinwheel.Height) return;   // stones that are still on their way go on
        if (Mathf.RoundToInt(height) != Mathf.RoundToInt(pinwheel.Height)) Sounds.Play(Sound.Pinwheel);
        pinwheel.SetHeight(height);
        foreach (var pair in stones)
            if (!path.Contains(pair.Key)) pair.Value.Follow(raised.TryGetValue(pair.Key, out var tile) ? tile : tiles[pair.Key], StoneLift);
    }

    float StoneLift => 1 - pinwheel.Height / LevelConfig.PinwheelSteps;

    void StartAt(Vector2Int cell, Stone stone, float lift)
    {
        stone.SetLift(tiles[cell], lift);
        if (lift > 0) Raise(cell);
    }

    // The cell closes as soon as its stone goes up, and opens once it is all the way down.
    void SetStone(Vector2Int cell, Stone stone, float lift)
    {
        if (lift > 0 && tiles.ContainsKey(cell)) Raise(cell);
        if (!raised.TryGetValue(cell, out var tile)) return;
        stone.MoveTo(tile, lift, () =>
        {
            if (lift > 0) return;
            raised.Remove(cell);
            walls.Remove(cell);
            tiles[cell] = tile;
            LookAround();
        });
    }

    void Raise(Vector2Int cell)
    {
        var thing = tiles[cell].GetComponentInChildren<Interactable>();
        if (thing != null) thing.SetNear(false);
        raised[cell] = tiles[cell];
        tiles.Remove(cell);
        walls.Add(cell);
    }

    bool ButtonHeld => button != null && (GuyIsOn(buttonCell) || IsOn(ghost, buttonCell));

    bool GuyIsOn(Vector2Int cell) => IsOn(guy, cell);

    bool IsOn(Component rider, Vector2Int cell) =>
        rider != null && rider.gameObject.activeSelf && tiles.TryGetValue(cell, out var tile) && rider.transform.parent == tile;

    void TryLeave()
    {
        if (exitShown && !left && GuyIsOn(ringCell)) StartCoroutine(Leave());
    }

    // Pins above everything the guy can use from where he stands.
    void LookAround()
    {
        foreach (var pair in tiles)
        {
            var thing = pair.Value.GetComponentInChildren<Interactable>();
            if (thing != null) thing.SetNear(!(thing is Friend friend && !friend.Sad) && GuyIsNextTo(pair.Key));
        }
        foreach (var pair in locks) pair.Value.SetNear(keys > 0 && GuyIsNextTo(pair.Key));
    }

    bool GuyIsNextTo(Vector2Int cell) =>
        GuyIsOn(cell + Vector2Int.up) || GuyIsOn(cell + Vector2Int.down) || GuyIsOn(cell + Vector2Int.left) || GuyIsOn(cell + Vector2Int.right);

    // On a pin or on the thing itself.
    public override void Tap(Vector2 pointer)
    {
        Vector2Int touched = Vector2Int.RoundToInt(pointer);
        foreach (var pair in tiles.Concat(locks.Select(l => new KeyValuePair<Vector2Int, Transform>(l.Key, l.Value.transform))))
        {
            var thing = pair.Value.GetComponentInChildren<Interactable>();
            if (thing == null || !thing.PinTouched(pointer)) continue;
            touched = pair.Key;
            break;
        }

        Interactable target = locks.TryGetValue(touched, out var shut) ? shut
            : tiles.TryGetValue(touched, out var tile) ? tile.GetComponentInChildren<Interactable>() : null;
        if (target == null || (target is Friend happy && !happy.Sad)) return;
        if (!target.Near) { target.Shake(); return; }

        if (target is Key key)
        {
            key.transform.SetParent(transform, true);   // off the tile, so it cannot be taken twice
            Sounds.Play(Sound.Key);
            StartCoroutine(key.Take());
            SetKeys(keys + 1);
        }
        else if (target is Friend friend) StartCoroutine(CheerUp(friend));
        else StartCoroutine(Open(touched, shut));
        LookAround();
    }

    void SetKeys(int count)
    {
        keys = count;
        KeysChanged?.Invoke(keys);
    }

    IEnumerator CheerUp(Friend friend)
    {
        Sounds.Play(Sound.Cheer);
        sadFriends--;
        yield return friend.CheerUp();
        yield return ShowExit();
    }

    IEnumerator Open(Vector2Int cell, Lock shut)
    {
        Sounds.Play(Sound.Lock);
        locks.Remove(cell);
        SetKeys(keys - 1);
        yield return shut.Open();
        yield return AddTile(cell, null);
    }

    IEnumerator PressButton()
    {
        Sounds.Play(Sound.Button);
        var falling = perches.ToArray();
        perches.Clear();
        yield return button.Press();
        // All together, so the last one is down when the first one is.
        foreach (var pair in falling) StartCoroutine(BringDown(pair.Key, pair.Value));
    }

    IEnumerator BringDown(Vector2Int cell, Perch perch)
    {
        yield return perch.ComeDown();
        Transform load = perch.Top.childCount > 0 ? perch.Top.GetChild(0) : null;
        StartCoroutine(AddTile(cell, load));
        Destroy(perch.gameObject);
    }

    // Turns a closed cell into one that slides.
    IEnumerator AddTile(Vector2Int cell, Transform load)
    {
        var tile = Spawn(tilePrefab, tileRoot);
        tile.localPosition = (Vector2)cell;
        if (load != null) load.SetParent(tileRoot, true);   // it does not grow with the tile
        for (float t = 0; t < 1; t += Time.deltaTime / tileTime)
        {
            tile.localScale = new Vector3(tileSize.Evaluate(t), tileSize.Evaluate(t), 1);
            yield return null;
        }
        tile.localScale = Vector3.one;
        if (load != null) load.SetParent(tile, true);
        // Only now can it be dragged. A slide that is going on keeps its own path.
        walls.Remove(cell);
        tiles[cell] = tile;
        LookAround();
    }

    // Once every shape has sunk and every friend is cheered up.
    IEnumerator ShowExit()
    {
        if (exit == null || exit.gameObject.activeSelf || !shapesDone || sadFriends > 0) yield break;
        exit.gameObject.SetActive(true);
        yield return exit.Appear();
        exitShown = true;
        if (!Sliding) TryLeave();   // the guy may be waiting there already
    }

    IEnumerator Sink(Shape shape)
    {
        Sounds.Play(Sound.Sink);
        yield return shape.Sink();
        if (holes.Count > 0 || shapesDone) yield break;   // two shapes can sink together
        shapesDone = true;
        if (exit == null) { Won?.Invoke(); yield break; }

        yield return ShowExit();
        if (guy.gameObject.activeSelf) yield break;
        // Only now, because the tiles may have moved on since the level began.
        guy.transform.SetParent(tiles[guyCell], false);
        guy.gameObject.SetActive(true);
        yield return guy.Appear();
    }

    IEnumerator Leave()
    {
        Sounds.Play(Sound.Door);
        left = true;
        Leaving?.Invoke();
        guy.transform.SetParent(exit.transform, true);
        yield return exit.Enter(guy);
        Won?.Invoke();
    }
}
