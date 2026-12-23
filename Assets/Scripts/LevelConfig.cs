using System;
using System.Collections.Generic;
using UnityEngine;

public enum PropKind { Bed, Screen, Cabinet, DripStand }

[CreateAssetMenu(menuName = "Grid Guys/Level")]
public class LevelConfig : ScriptableObject
{
    [Serializable]
    public struct Prop
    {
        public PropKind kind;
        public Vector2 cell;    // may sit between cells
        public float angle;     // degrees, turned on the floor
    }

    [Serializable]
    public class Palette
    {
        public Color background = new Color32(255, 232, 214, 255);
        public Color grout = new Color32(107, 123, 201, 255);
        public Color tile = new Color32(232, 217, 213, 255);
        public Color tileGrain = new Color32(178, 170, 204, 255);
        public Color ink = new Color32(75, 42, 115, 255);        // shadows, holes, island sides
        public Color shape = new Color32(255, 238, 222, 255);
        public Color main = new Color32(255, 111, 125, 255);     // prop frames, buttons
        public Color accent = new Color32(143, 191, 188, 255);   // cloth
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
