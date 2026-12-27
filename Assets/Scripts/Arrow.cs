using UnityEngine;
using UnityEngine.EventSystems;

// Highlights a wardrobe arrow while it is pressed.
public class Arrow : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    PaletteTint tint;

    void Awake() => tint = GetComponent<PaletteTint>();

    void OnEnable() => SetPressed(false);
    void OnDisable() => SetPressed(false);

    public void OnPointerDown(PointerEventData eventData) => SetPressed(true);
    public void OnPointerUp(PointerEventData eventData) => SetPressed(false);
    public void OnPointerExit(PointerEventData eventData) => SetPressed(false);

    void SetPressed(bool pressed)
    {
        tint.Slot = pressed ? PaletteColor.Main : PaletteColor.Shape;
        transform.localScale = Vector3.one * (pressed ? 1.15f : 1);
    }
}
