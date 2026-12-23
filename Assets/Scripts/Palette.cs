using System;
using UnityEngine;

public enum PaletteColor { Background, Grout, Tile, TileGrain, Ink, Shape, Main, Accent }

// The colours of one level. Materials with the Grain shader and UI with a PaletteTint pick a slot, never a fixed colour.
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

    public static Palette Current { get; private set; } = new Palette();
    public static event Action Changed;

    // In the order of PaletteColor.
    Color[] Slots => new[] { background, grout, tile, tileGrain, ink, shape, main, accent };

    public Color this[PaletteColor slot] => Slots[(int)slot];

    public void Use()
    {
        Current = this;
        Shader.SetGlobalVectorArray("_Palette", Array.ConvertAll(Slots, c => (Vector4)c.linear));
        Changed?.Invoke();
    }
}
