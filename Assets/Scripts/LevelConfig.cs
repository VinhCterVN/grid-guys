using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Grid Guys/Level")]
public class LevelConfig : ScriptableObject
{
    [Serializable]
    public struct Prop
    {
        public GameObject prefab;
        public Vector2 cell;    // may sit between cells
        public float angle;     // degrees, turned on the floor
    }

    // The map is drawn as the player sees it: a staggered grid of diamonds, first and last row are the wide ones.
    // '.' tile, '#' wall, 'B' 'C' 'W' tile carrying the block, cylinder, wedge, 'b' 'c' 'w' tile over the matching hole.
    [TextArea(5, 30)] public string map;
    public Prop[] props;
    public Palette palette = new Palette();

    string[] Rows => map.Replace("\r", "").Replace(" ", "").Trim('\n').Split('\n');

    // Board size in half diamonds.
    public Vector2Int Size => new Vector2Int((Rows[0].Length - 1) * 2, Rows.Length - 1);

    // One step in x goes right and down on screen, one step in y goes right and up.
    public Dictionary<Vector2Int, char> Cells()
    {
        var cells = new Dictionary<Vector2Int, char>();
        string[] rows = Rows;
        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < rows[r].Length; c++)
            {
                int right = 2 * c + r % 2, up = rows.Length - 1 - r;
                cells[new Vector2Int((right - up) / 2, (right + up) / 2)] = rows[r][c];
            }
        return cells;
    }
}
