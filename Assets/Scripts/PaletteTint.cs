using UnityEngine;
using UnityEngine.UI;

// Gives a UI graphic a palette colour. Its opacity stays as set on the graphic.
[ExecuteAlways, RequireComponent(typeof(Graphic))]
public class PaletteTint : MonoBehaviour
{
    [SerializeField] PaletteColor color;
    [Tooltip("Leave empty to follow the level's colours.")]
    [SerializeField] PaletteAsset palette;

    public PaletteColor Slot
    {
        set { color = value; Apply(); }
    }

    void OnEnable()
    {
        Palette.Changed += Apply;
        Apply();
    }

    void OnDisable() => Palette.Changed -= Apply;

    void OnValidate() => Apply();

    void Apply()
    {
        var graphic = GetComponent<Graphic>();
        Color c = (palette ? palette.palette : Palette.Current)[color];
        c.a = graphic.color.a;
        graphic.color = c;
    }
}
