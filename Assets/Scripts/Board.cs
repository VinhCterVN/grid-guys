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

    [Header("Hierarchy")]
    [SerializeField] Transform tileRoot;
    [SerializeField] Transform holeRoot;

    public event Action Won;

    readonly Dictionary<Vector2Int, Hole> holes = new Dictionary<Vector2Int, Hole>();   // still open

    public BoardView View => GetComponent<BoardView>();
    public int OpenHoles => holes.Count;
    public bool Solved => holes.Count == 0;

    // Replaces whatever is on the board. In the editor this makes the preview that is saved with the scene.
    public void Build(LevelConfig level)
    {
        View.Show(level);
        foreach (var root in new[] { tileRoot, holeRoot, View.PropRoot }) Clear(root);
        tiles.Clear();
        walls.Clear();
        holes.Clear();

        foreach (var pair in level.Cells())
        {
            Vector2Int cell = pair.Key;
            if (pair.Value == SlidePath.Wall) { walls.Add(cell); continue; }

            var tile = tiles[cell] = Spawn(tilePrefab, tileRoot);
            tile.localPosition = (Vector2)cell;

            var shape = shapePrefabs.FirstOrDefault(s => s.Symbol == pair.Value);
            if (shape != null) Spawn(shape, tile);

            var hole = holePrefabs.FirstOrDefault(h => h.Symbol == pair.Value);
            if (hole == null) continue;
            holes[cell] = Spawn(hole, holeRoot);
            holes[cell].transform.localPosition = (Vector2)cell;
        }

        foreach (var prop in level.props)
        {
            var t = Spawn(prop.prefab, View.PropRoot).transform;
            t.localPosition = prop.cell;
            t.localRotation = Quaternion.Euler(0, 0, prop.angle);
        }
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
        if (Solved) enabled = false;   // no more input
    }

    IEnumerator Sink(Shape shape)
    {
        yield return shape.Sink();
        if (Solved) Won?.Invoke();
    }
}
