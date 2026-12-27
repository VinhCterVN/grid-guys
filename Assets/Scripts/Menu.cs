using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A list of text buttons. The diamond marks the chosen one and jumps to whichever is touched.
public class Menu : MonoBehaviour
{
    [SerializeField] Selectable[] items;
    [SerializeField] RectTransform marker;
    [Tooltip("Optional. Fades in together with the items.")]
    [SerializeField] CanvasGroup screen;

    [Header("Feel")]
    [SerializeField] float appearTime = 0.35f;
    [SerializeField] float itemDelay = 0.06f;
    [SerializeField] float slide = 90;
    [SerializeField] AnimationCurve ease = new AnimationCurve(new Keyframe(0, 0, 0, 3), new Keyframe(1, 1, 0, 0));
    [SerializeField] float markerTime = 0.05f;
    [Tooltip("Size of the chosen item, next to 1 for the others.")]
    [SerializeField] float chosenScale = 1.1f;

    TMP_Text[] labels;
    Vector2[] rest;
    Vector2 markerOffset, markerSpeed;
    float age;
    int chosen;

    void Awake()
    {
        labels = Array.ConvertAll(items, i => i.GetComponentInChildren<TMP_Text>());
        rest = Array.ConvertAll(labels, l => l.rectTransform.anchoredPosition);
        markerOffset = marker.anchoredPosition - Position(0);
    }

    void OnEnable()
    {
        age = 0;
        Choose(0);
        marker.anchoredPosition = Position(0) + markerOffset;
        Animate();
    }

    void Update()
    {
        age += Time.unscaledDeltaTime;
        // A button becomes selected as soon as the finger lands on it, before the click.
        GameObject touched = EventSystem.current.currentSelectedGameObject;
        for (int i = 0; i < items.Length; i++)
            if (i != chosen && items[i].gameObject == touched) Choose(i);
        Animate();
    }

    void Choose(int item)
    {
        chosen = item;
        for (int i = 0; i < items.Length; i++)
            labels[i].GetComponent<PaletteTint>().Slot = i == item ? PaletteColor.Main : PaletteColor.Shape;
    }

    void Animate()
    {
        float grow = 1 - Mathf.Exp(-Time.unscaledDeltaTime / markerTime);
        for (int i = 0; i < items.Length; i++)
        {
            labels[i].rectTransform.localScale = Vector3.Lerp(labels[i].rectTransform.localScale,
                Vector3.one * (i == chosen ? chosenScale : 1), grow);
            float shown = Shown(i * itemDelay);
            labels[i].canvasRenderer.SetAlpha(shown);
            labels[i].rectTransform.anchoredPosition = rest[i] + Vector2.left * slide * (1 - shown);
        }
        if (screen) screen.alpha = Shown(0);
        marker.anchoredPosition = Vector2.SmoothDamp(marker.anchoredPosition, Position(chosen) + markerOffset,
            ref markerSpeed, markerTime, Mathf.Infinity, Time.unscaledDeltaTime);
    }

    float Shown(float delay) => ease.Evaluate(Mathf.Clamp01((age - delay) / appearTime));

    Vector2 Position(int item) => ((RectTransform)items[item].transform).anchoredPosition;
}
