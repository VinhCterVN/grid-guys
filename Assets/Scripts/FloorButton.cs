using System.Collections;
using UnityEngine;

// Lies on the floor while the tiles slide under it. The guy or the ghost presses it by stopping on it.
public class FloorButton : MonoBehaviour
{
    [SerializeField] Transform cap;
    [SerializeField] float pressTime = 0.18f;
    [Tooltip("How far down the cap goes: past the end, then a little back.")]
    [SerializeField] AnimationCurve pressDepth = new AnimationCurve(
        new Keyframe(0, 0, 0, 3), new Keyframe(0.7f, 0.16f, 0, 0), new Keyframe(1, 0.13f, 0, 0));

    public bool Pressed { get; private set; }

    public IEnumerator Press()
    {
        Pressed = true;
        for (float t = 0; t < 1 && Pressed; t += Time.deltaTime / pressTime)
        {
            cap.localPosition = Vector3.forward * pressDepth.Evaluate(t);
            yield return null;
        }
        if (Pressed) cap.localPosition = Vector3.forward * pressDepth.Evaluate(1);
    }

    // Only where a gate needs it to be held down.
    public IEnumerator Release()
    {
        Pressed = false;
        Vector3 down = cap.localPosition;
        for (float t = 0; t < 1 && !Pressed; t += Time.deltaTime / pressTime)
        {
            cap.localPosition = Vector3.Lerp(down, Vector3.zero, t);
            yield return null;
        }
        if (!Pressed) cap.localPosition = Vector3.zero;
    }
}
