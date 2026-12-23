using UnityEngine;

// Keeps its children clear of notches and rounded corners.
public class SafeArea : MonoBehaviour
{
    void Update()
    {
        var rect = (RectTransform)transform;
        var screen = new Vector2(Screen.width, Screen.height);
        rect.anchorMin = Screen.safeArea.min / screen;
        rect.anchorMax = Screen.safeArea.max / screen;
    }
}
