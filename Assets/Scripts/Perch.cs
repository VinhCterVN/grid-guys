using System.Collections;
using UnityEngine;

// Hangs over its cell, with or without something on top, and keeps the cell closed until it has come down.
public class Perch : MonoBehaviour
{
    [SerializeField] Transform stone;
    [Tooltip("Where the thing it carries stands.")]
    [SerializeField] Transform top;

    [Header("Hanging")]
    [SerializeField] float bob = 0.04f;
    [SerializeField] float bobTime = 2.6f;

    [Header("Coming down")]
    [SerializeField] float fallTime = 0.55f;
    [SerializeField] AnimationCurve fall = new AnimationCurve(
        new Keyframe(0, 0, 0, 0), new Keyframe(0.18f, -0.12f, 0, 0), new Keyframe(1, 1, 2.6f, 2.6f));

    float hang;
    bool falling;

    public Transform Top => top;

    void Awake() => hang = stone.localPosition.z;

    void Update()
    {
        if (!falling) SetHeight(hang - bob * Mathf.Sin(Time.time * 2 * Mathf.PI / bobTime + transform.localPosition.x));
    }

    // Ends with whatever stands on top exactly at floor height.
    public IEnumerator ComeDown()
    {
        falling = true;
        float from = stone.localPosition.z, to = -top.localPosition.z;
        for (float t = 0; t < 1; t += Time.deltaTime / fallTime)
        {
            SetHeight(Mathf.LerpUnclamped(from, to, fall.Evaluate(t)));
            yield return null;
        }
        SetHeight(to);
    }

    void SetHeight(float z) => stone.localPosition = new Vector3(0, 0, z);
}
