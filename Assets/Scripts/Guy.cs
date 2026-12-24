using System.Collections;
using UnityEngine;

// The guy who rides a tile to the ring and then walks out of the door.
public class Guy : MonoBehaviour
{
    [SerializeField] Transform body;
    [Tooltip("Turn at the hip.")]
    [SerializeField] Transform leftLeg, rightLeg;

    [Header("Appearing")]
    [SerializeField] float appearTime = 0.5f;
    [SerializeField] AnimationCurve appearSize = new AnimationCurve(
        new Keyframe(0, 0, 4, 4), new Keyframe(0.55f, 1.15f, 0, 0), new Keyframe(0.8f, 0.96f, 0, 0), new Keyframe(1, 1, 0, 0));

    [Header("Standing")]
    [SerializeField] float breath = 0.025f;
    [SerializeField] float breathTime = 2.2f;

    [Header("Walking")]
    [SerializeField] float speed = 0.9f;        // cells per second
    [SerializeField] float stepLength = 0.28f;  // cells
    [SerializeField] float legSwing = 32;       // degrees
    [SerializeField] float hop = 0.05f;
    [SerializeField] float turnTime = 0.25f;
    [Tooltip("Size at the end of the walk, so the guy is hidden behind the door frame.")]
    [SerializeField] float farSize = 0.45f;

    void Update()
    {
        float b = breath * Mathf.Sin(Time.time * 2 * Mathf.PI / breathTime);
        body.localScale = new Vector3(1 - b / 2, 1 - b / 2, 1 + b);
    }

    public IEnumerator Appear()
    {
        for (float t = 0; t < 1; t += Time.deltaTime / appearTime)
        {
            transform.localScale = Vector3.one * appearSize.Evaluate(t);
            yield return null;
        }
        transform.localScale = Vector3.one;
    }

    // `to` is on the floor, in the space of the parent.
    public IEnumerator WalkTo(Vector3 to)
    {
        Vector3 from = transform.localPosition;
        float length = Vector3.Distance(from, to);
        float startAngle = transform.localEulerAngles.z;
        float angle = Mathf.Atan2(to.x - from.x, from.y - to.y) * Mathf.Rad2Deg;   // the face looks towards -y

        for (float walked = 0, time = 0; walked < length; walked += speed * Time.deltaTime, time += Time.deltaTime)
        {
            float step = Mathf.Sin(walked / stepLength * Mathf.PI);
            transform.localPosition = Vector3.Lerp(from, to, walked / length) + Vector3.back * hop * Mathf.Abs(step);
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.LerpAngle(startAngle, angle, Mathf.SmoothStep(0, 1, time / turnTime)));
            transform.localScale = Vector3.one * Mathf.Lerp(1, farSize, Mathf.InverseLerp(0.55f, 1, walked / length));
            leftLeg.localRotation = Quaternion.Euler(legSwing * step, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-legSwing * step, 0, 0);
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
