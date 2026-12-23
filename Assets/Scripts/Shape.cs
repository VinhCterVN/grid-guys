using System.Collections;
using UnityEngine;

public class Shape : MonoBehaviour
{
    [Tooltip("Upper-case letter for this shape in the level map.")]
    [SerializeField] char symbol;

    [Header("Sinking")]
    [SerializeField] float sinkTime = 0.7f;
    [Tooltip("Height above the floor while sinking: a small hop, then down until the top is just below the floor.")]
    [SerializeField] AnimationCurve sinkHeight = new AnimationCurve(
        new Keyframe(0, 0, 0.9f, 0.9f), new Keyframe(0.16f, 0.12f, 0, 0), new Keyframe(0.34f, 0, -1, -1), new Keyframe(1, -0.57f, 0, 0));

    public char Symbol => symbol;

    public IEnumerator Sink()
    {
        Vector3 floor = transform.localPosition;
        for (float t = 0; t < 1; t += Time.deltaTime / sinkTime)
        {
            transform.localPosition = floor + Vector3.back * sinkHeight.Evaluate(t);
            yield return null;
        }
        transform.localPosition = floor + Vector3.back * sinkHeight.Evaluate(1);
    }
}
