using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The sliding grid of one level in 3D: shapes ride on tiles, holes stay where they are.
public class Board : SlidingGrid
{
    const float PitDepth = 0.75f, ShapeHeight = 0.45f, IslandHeight = 0.28f, SinkTime = 0.7f;

    public event Action Won;
    public bool Solved { get; private set; }

    readonly Dictionary<Vector2Int, string> holes = new Dictionary<Vector2Int, string>();   // open holes and the shape each wants
    LevelConfig level;
    Shader shader;
    Vector2 half;   // half the board's size on screen

    static readonly Dictionary<char, Vector2[]> Outlines = new Dictionary<char, Vector2[]>
    {
        ['B'] = Kit.Rect(0.68f, 0.36f),
        ['C'] = Kit.Circle(0.28f, 32),
        ['W'] = new[] { new Vector2(-0.34f, -0.3f), new Vector2(0.34f, -0.3f), new Vector2(0.34f, 0.38f) },
    };

    protected override void Start() { }   // Game calls Build, so the board is there behind the home screen too

    public void Build(LevelConfig level, Shader shader)
    {
        this.level = level;
        this.shader = shader;
        var p = level.palette;
        var grout = Paint(p.grout, p.grout, 0, clip: true);
        var floor = Paint(p.tile, p.tileGrain, 0.2f, clip: true);
        var island = Paint(p.tile, p.tileGrain, 0.4f);
        var islandSide = Paint(p.ink, p.ink, 0);
        var shape = Paint(p.shape, p.ink, 0.02f, depth: 0.9f);
        var pit = Paint(p.tileGrain, p.ink, 0.1f, depth: 1.8f, clip: true);
        var mouth = Paint(p.ink, p.ink, 0, clip: true);
        foreach (var m in new[] { grout, floor }) m.SetFloat("_StencilComp", (float)CompareFunction.NotEqual);
        pit.SetFloat("_StencilComp", (float)CompareFunction.Equal);
        pit.renderQueue = (int)RenderQueue.Geometry + 1;
        mouth.SetFloat("_StencilPass", (float)StencilOp.Replace);
        mouth.SetFloat("_ColorMask", 0);
        mouth.SetFloat("_ZWrite", 0);
        mouth.renderQueue = (int)RenderQueue.Geometry - 1;

        var tileMesh = Kit.Prism(Kit.RoundedSquare(0.97f, 0.27f), -0.01f, 0);
        foreach (var pair in level.Cells())
        {
            Vector2Int cell = pair.Key;
            char kind = pair.Value;
            if (kind == SlidePath.Wall) { walls.Add(cell); continue; }

            tiles[cell] = Kit.Add(transform, tileMesh, floor, (Vector2)cell);
            tiles[cell].name = "Tile " + cell;
            char shapeKind = char.ToUpper(kind);
            if (!Outlines.TryGetValue(shapeKind, out var outline)) continue;
            if (kind == shapeKind)
                Kit.Add(tiles[cell], Kit.Prism(outline, 0, ShapeHeight), shape).name = shapeKind.ToString();
            else
            {
                holes[cell] = shapeKind.ToString();
                var rim = Array.ConvertAll(outline, v => v * 1.08f);
                Kit.Add(transform, Kit.Prism(rim, -PitDepth, 0, pit: true), pit, (Vector2)cell);
                Kit.Add(transform, Kit.Prism(rim, -0.01f, 0), mouth, (Vector2)cell);
            }
        }

        if (walls.Count > 0)
        {
            Kit.Add(transform, Kit.Blob(walls, IslandHeight, top: false), islandSide);
            Kit.Add(transform, Kit.Blob(walls, IslandHeight, top: true), island);
        }

        Material main = Paint(p.main, p.ink, 0.01f, side: 0.12f), accent = Paint(p.accent, p.grout, 0.02f, side: 0.25f);
        Material light = Paint(p.shape, p.main, 0.02f, side: 0.15f), ink = Paint(p.ink, p.grout, 0.1f);
        foreach (var prop in level.props)
        {
            var t = Props.Build(prop.kind, transform, main, accent, light, ink);
            t.localPosition = new Vector3(prop.cell.x, prop.cell.y, -IslandHeight);
            t.localRotation = Quaternion.Euler(0, 0, prop.angle);
        }

        PlaceCamera();
        Vector2 centre = Centre;
        Kit.Add(transform, Kit.Prism(Kit.Circle(half.magnitude * 2, 32), -0.05f, -0.04f), grout, centre);
    }

    // Middle of the board on the floor.
    Vector2 Centre => new Vector2(level.Size.x - level.Size.y, level.Size.x + level.Size.y) / 4f;

    void PlaceCamera()
    {
        // 45 degrees down: a tile is sqrt(2) wide and 1 high on screen.
        var cam = Camera.main;
        half = new Vector2(level.Size.x * Mathf.Sqrt(2), level.Size.y) / 4f;
        Shader.SetGlobalVector("_BoardFrame", half);
        cam.orthographic = true;
        cam.backgroundColor = level.palette.background;
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(-1, 1, Mathf.Sqrt(2)), Vector3.back);
        cam.transform.position = (Vector3)Centre - cam.transform.forward * 30;
        FitCamera();
    }

    // Leaves room for the pause button above and a margin at the sides.
    public void FitCamera()
    {
        var cam = Camera.main;
        cam.orthographicSize = Mathf.Max(half.y / 0.78f, half.x / 0.9f / cam.aspect);
    }

    Material Paint(Color light, Color dark, float speck, float depth = 0, float side = 0, bool clip = false)
    {
        var m = new Material(shader) { enableInstancing = true };
        m.SetColor("_Light", light);
        m.SetColor("_Dark", dark);
        m.SetFloat("_Speck", speck);
        m.SetFloat("_Depth", depth);
        m.SetFloat("_Side", side);
        m.SetFloat("_Clip", clip ? 1 : 0);
        return m;
    }

    protected override void Settled()
    {
        foreach (var hole in new List<KeyValuePair<Vector2Int, string>>(holes))
        {
            var shape = tiles[hole.Key].Find(hole.Value);
            if (shape == null) continue;
            holes.Remove(hole.Key);
            shape.SetParent(transform, true);   // the tile may slide on, the shape stays
            StartCoroutine(Sink(shape));
        }
        if (holes.Count > 0) return;
        Solved = true;
        enabled = false;   // no more input
    }

    IEnumerator Sink(Transform shape)
    {
        Vector3 from = shape.localPosition;
        for (float t = 0; t < 1; t += Time.deltaTime / SinkTime)
        {
            // A small hop, then down until the top is just below the floor.
            float height = Mathf.Sin(Mathf.Min(t / 0.35f, 1) * Mathf.PI) * 0.12f - Mathf.SmoothStep(0, ShapeHeight + 0.12f, (t - 0.3f) / 0.7f);
            shape.localPosition = from + Vector3.back * height;
            yield return null;
        }
        shape.localPosition = from + Vector3.forward * (ShapeHeight + 0.12f);
        if (holes.Count == 0) Won?.Invoke();
    }
}
