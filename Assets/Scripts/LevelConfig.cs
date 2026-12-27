using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Grid Guys/Level")]
public class LevelConfig : ScriptableObject
{
    public const char Guy = '@', Ring = 'o', Door = 'n';
    public const char Key = 'k', Lock = 'l', Friend = 'f', Button = '*';
    public const char HungKey = 'K', HungFriend = 'F', HungTile = '^';
    public const char PinwheelUp = 'P', PinwheelDown = 'p', Stone = 's', KeyStone = 'S', Gate = 'g', Ghost = '&';

    public const int PinwheelSteps = 3;   // cells a lane slides to wind the pinwheel from one end to the other

    [Serializable]
    public struct Prop
    {
        public GameObject prefab;
        public Vector2 cell;    // may sit between cells
        public float angle;     // degrees, turned on the floor
    }

    // The map is drawn as the player sees it: a staggered grid of diamonds, first and last row are the wide ones.
    // '.' tile, '#' wall, 'B' 'C' 'W' tile carrying the block, cylinder, wedge, 'b' 'c' 'w' tile over the matching hole.
    // Optional way out, shown once every shape has sunk and every friend is cheered up: '@' tile where the guy appears,
    // 'o' tile with the ring to bring them to, 'n' the door, in the cell up-right or up-left of the ring. No tile can enter the door's cell.
    // Errands, for a guy who is there from the start: 'k' tile carrying a key, 'f' tile carrying a sad friend,
    // 'l' lock that fills its cell until a key turns it into a tile, '*' tile over a button.
    // 'K' 'F' '^' key, friend or nothing on a perch that hangs over its cell. The button brings all of them down, as tiles.
    // 'P' 'p' pinwheel, all the way up or down. It fills its cell, and a lane that slides past turns it like a gear.
    // 's' 'S' stone, plain or carrying a key: a tile while the pinwheel is all the way up, otherwise raised and in the way.
    // 'g' gate: raised, except while the guy or the ghost stands on the button. '&' tile carrying the ghost, who only presses buttons.
    [TextArea(5, 30)] public string map;
    public Prop[] props;
    public Palette palette = new Palette();

    string[] Rows => map.Replace("\r", "").Replace(" ", "").Trim('\n').Split('\n');

    // With something to do for the guy, they do not wait for the shapes.
    public bool HasErrands => map.IndexOfAny(new[] { Key, Lock, Friend, Button, HungKey, HungFriend, HungTile, PinwheelUp, PinwheelDown, Gate, Ghost }) >= 0;

    public bool HasGhost => map.IndexOf(Ghost) >= 0;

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
