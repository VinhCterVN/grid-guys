using System.Collections;
using UnityEngine;

// The way out: a ring on the floor and, one cell along +y, the door the guy leaves through.
public class Exit : MonoBehaviour
{
    [SerializeField] Transform ring, door;
    [Tooltip("Turns around the edge with the hinges.")]
    [SerializeField] Transform leaf;

    [SerializeField] float ringTurn = 70;   // degrees per second

    [Header("Appearing")]
    [SerializeField] float appearTime = 0.6f;
    [SerializeField] AnimationCurve appearSize = new AnimationCurve(
        new Keyframe(0, 0, 4, 4), new Keyframe(0.55f, 1.1f, 0, 0), new Keyframe(0.8f, 0.97f, 0, 0), new Keyframe(1, 1, 0, 0));

    [Header("Door")]
    [SerializeField] float openAngle = -105;
    [SerializeField] float openTime = 0.55f;
    [SerializeField] float closeTime = 0.35f;
    [Tooltip("How far behind the door the guy walks.")]
    [SerializeField] float depth = 0.32f;

    void Update() => ring.Rotate(0, 0, ringTurn * Time.deltaTime);

    // The door grows out of the floor.
    public IEnumerator Appear()
    {
        for (float t = 0; t < 1; t += Time.deltaTime / appearTime)
        {
            float size = appearSize.Evaluate(t);
            door.localScale = new Vector3(1, 1, size);
            ring.localScale = Vector3.one * size;
            yield return null;
        }
        door.localScale = ring.localScale = Vector3.one;
    }

    public IEnumerator Enter(Guy guy)
    {
        yield return Swing(0, openAngle, openTime);
        yield return guy.WalkTo(door.localPosition + Vector3.up * depth);
        StartCoroutine(Swing(openAngle, 0, closeTime));   // closes while the screen fades
    }

    IEnumerator Swing(float from, float to, float time)
    {
        for (float t = 0; t < 1; t += Time.deltaTime / time)
        {
            leaf.localRotation = Quaternion.Euler(0, 0, Mathf.SmoothStep(from, to, t));
            yield return null;
        }
        leaf.localRotation = Quaternion.Euler(0, 0, to);
    }
}
