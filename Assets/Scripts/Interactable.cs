using System.Collections;
using UnityEngine;

// Something the guy can use while he stands next to it. A pin above it shows when that is possible.
public abstract class Interactable : MonoBehaviour
{
    [Tooltip("Faces the camera, and stands closer to it than anything else so nothing hides it.")]
    [SerializeField] Transform pin;
    [Tooltip("What shakes when the guy is too far away.")]
    [SerializeField] protected Transform body;

    [Header("Pin")]
    [SerializeField] float pinTime = 0.3f;
    [SerializeField] AnimationCurve pinSize = new AnimationCurve(
        new Keyframe(0, 0, 4, 4), new Keyframe(0.55f, 1.15f, 0, 0), new Keyframe(0.8f, 0.96f, 0, 0), new Keyframe(1, 1, 0, 0));
    [SerializeField] float pinBob = 0.04f;
    [SerializeField] float pinBobTime = 1.4f;
    [Tooltip("How far from the pin a finger still counts, in cells.")]
    [SerializeField] float touchRadius = 0.6f;

    [Header("Too far away")]
    [SerializeField] float shakeAngle = 9;
    [SerializeField] float shakeTime = 0.35f;

    float shown;        // 0 = no pin, 1 = pin at full size
    float height;       // of the pin, above the floor

    public bool Near { get; private set; }

    protected virtual void Awake()
    {
        height = pin.localPosition.z;
        pin.localScale = Vector3.zero;
    }

    public void SetNear(bool near) => Near = near;

    // `pointer` is where the finger meets the floor, which is not where the pin stands but what it covers.
    public bool PinTouched(Vector2 pointer)
    {
        if (!Near) return false;
        Vector3 view = Camera.main.transform.forward;
        Vector2 covers = pin.position - view * (pin.position.z / view.z);
        return Vector2.Distance(covers, pointer) < touchRadius;
    }

    protected virtual void Update()
    {
        shown = Mathf.MoveTowards(shown, Near ? 1 : 0, Time.deltaTime / pinTime);
        pin.localScale = Vector3.one * pinSize.Evaluate(shown);
        Vector3 p = pin.localPosition;
        p.z = height - pinBob * Mathf.Sin(Time.time * 2 * Mathf.PI / pinBobTime);
        pin.localPosition = p;
    }

    public void Shake()
    {
        StopAllCoroutines();
        StartCoroutine(Shaking());
    }

    IEnumerator Shaking()
    {
        for (float t = 0; t < 1; t += Time.deltaTime / shakeTime)
        {
            body.localRotation = Quaternion.Euler(0, 0, shakeAngle * (1 - t) * Mathf.Sin(t * 6 * Mathf.PI));
            yield return null;
        }
        body.localRotation = Quaternion.identity;
    }
}
