using System.Collections;
using UnityEngine;

// Sad until the guy comes and says something nice.
public class Friend : Interactable
{
    [SerializeField] GameObject sadLook, happyLook;
    [Tooltip("Three dots: there is something to talk about.")]
    [SerializeField] Transform bubble;
    [SerializeField] Transform heart;

    [Header("Sad")]
    [SerializeField] float sigh = 0.03f;
    [SerializeField] float sighTime = 3;

    [Header("Cheered up")]
    [SerializeField] float hopTime = 0.38f;
    [SerializeField] float hopHeight = 0.28f;
    [SerializeField] int hops = 2;
    [SerializeField] float heartTime = 1.1f;
    [SerializeField] float heartRise = 0.35f;
    [SerializeField] AnimationCurve heartSize = new AnimationCurve(
        new Keyframe(0, 0, 8, 8), new Keyframe(0.2f, 1.2f, 0, 0), new Keyframe(0.35f, 1, 0, 0), new Keyframe(0.8f, 1, 0, 0), new Keyframe(1, 0, -6, -6));

    // Read from the look, so the copy of a tile that wraps around the edge has the same mood.
    public bool Sad => sadLook.activeSelf;

    protected override void Awake()
    {
        base.Awake();
        heart.localScale = Vector3.zero;
    }

    protected override void Update()
    {
        base.Update();
        float b = sigh * Mathf.Sin(Time.time * 2 * Mathf.PI / sighTime);
        body.localScale = new Vector3(1 - b / 2, 1 - b / 2, 1 + b);
        bubble.gameObject.SetActive(Sad && !Near);   // the pin takes its place
    }

    public IEnumerator CheerUp()
    {
        SetNear(false);
        body.localRotation = Quaternion.identity;
        sadLook.SetActive(false);
        happyLook.SetActive(true);
        Vector3 low = heart.localPosition;
        float hopping = hopTime * hops, total = Mathf.Max(hopping, heartTime);
        for (float time = 0; time < total; time += Time.deltaTime)
        {
            float hop = time < hopping ? Mathf.Abs(Mathf.Sin(time / hopTime * Mathf.PI)) : 0;
            body.localPosition = Vector3.back * hopHeight * hop;
            float t = Mathf.Clamp01(time / heartTime);
            heart.localScale = Vector3.one * heartSize.Evaluate(t);
            heart.localPosition = low + Vector3.back * heartRise * t;
            yield return null;
        }
        body.localPosition = Vector3.zero;
        heart.localScale = Vector3.zero;
    }
}
