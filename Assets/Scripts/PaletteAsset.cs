using UnityEngine;

// Colours for a screen that should look the same whatever the level.
[CreateAssetMenu(menuName = "Grid Guys/Palette")]
public class PaletteAsset : ScriptableObject
{
    public Palette palette = new Palette();

    void OnValidate() => Palette.Current.Use();   // repaints every PaletteTint
}
