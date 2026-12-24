using System.Collections;
using UnityEngine;

public class Key : Interactable
{
    [Tooltip("Turns and bobs inside the body.")]
    [SerializeField] Transform spinner;

    [Header("Floating")]
    [SerializeField] float turn = 80;       // degrees per second
    [SerializeField] float bob = 0.05f;
    [SerializeField] float bobTime = 2;

    [Header("Taken")]
    [SerializeField] float takeTime = 0.45f;
    [SerializeField] float takeHeight = 1.1f;
    [SerializeField] float takeTurn = 720;  // degrees
    [SerializeField] AnimationCurve takeSize = new AnimationCurve(
        new Keyframe(0, 1, 1.5f, 1.5f), new Keyframe(0.35f, 1.25f, 0, 0), new Keyframe(1, 0, -3, -3));

    protected override void Update()
    {
        base.Update();
        spinner.Rotate(0, 0, turn * Time.deltaTime, Space.World);
        spinner.localPosition = Vector3.back * bob * (1 + Mathf.Sin(Time.time * 2 * Mathf.PI / bobTime));
    }

    // Leaps up and is gone.
    public IEnumerator Take()
    {
        SetNear(false);
        for (float t = 0; t < 1; t += Time.deltaTime / takeTime)
        {
            float rise = 1 - (1 - t) * (1 - t);
            body.localPosition = Vector3.back * takeHeight * rise;
            body.localRotation = Quaternion.Euler(0, 0, takeTurn * rise);
            body.localScale = Vector3.one * takeSize.Evaluate(t);
            yield return null;
        }
        Destroy(gameObject);
    }
}
