using UnityEngine;

// Rocks gently around the pivot, like a flower in a draught.
public class Sway : MonoBehaviour
{
    [SerializeField] float degrees = 1.5f;
    [SerializeField] float seconds = 5;
    [Tooltip("Where in the movement it starts, so neighbours do not move together.")]
    [SerializeField, Range(0, 1)] float start;

    float angle;

    void Awake() => angle = transform.localEulerAngles.z;

    void Update() => transform.localRotation =
        Quaternion.Euler(0, 0, angle + degrees * Mathf.Sin((Time.unscaledTime / seconds + start) * 2 * Mathf.PI));
}
