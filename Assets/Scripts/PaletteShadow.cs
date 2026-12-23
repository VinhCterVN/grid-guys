using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Gives the shadow of a TextMesh Pro text a palette colour.
// Its offset, softness and opacity are the Underlay settings of the font material.
[ExecuteAlways, RequireComponent(typeof(TMP_Text))]
public class PaletteShadow : MonoBehaviour, IMaterialModifier
{
    [SerializeField] PaletteColor color = PaletteColor.Ink;
    [Tooltip("Leave empty to follow the level's colours.")]
    [SerializeField] PaletteAsset palette;

    Material copy;   // so texts with the same font can have different shadows

    void OnEnable()
    {
        Palette.Changed += Repaint;
        Repaint();
    }

    void OnDisable()
    {
        Palette.Changed -= Repaint;
        Repaint();
    }

    void OnDestroy() => DestroyImmediate(copy);

    void OnValidate() => Repaint();

    void Repaint() => GetComponent<Graphic>().SetMaterialDirty();

    // Called by the text whenever it picks its material.
    public Material GetModifiedMaterial(Material font)
    {
        if (!isActiveAndEnabled) return font;
        if (copy && copy.shader == font.shader) copy.CopyPropertiesFromMaterial(font);
        else
        {
            DestroyImmediate(copy);
            copy = new Material(font) { hideFlags = HideFlags.HideAndDontSave };
        }
        // Unity does not convert this colour to linear, because the shader marks it as HDR.
        Color c = (palette ? palette.palette : Palette.Current)[color].linear;
        c.a = font.GetColor(ShaderUtilities.ID_UnderlayColor).a;
        copy.SetColor(ShaderUtilities.ID_UnderlayColor, c);
        return copy;
    }
}
