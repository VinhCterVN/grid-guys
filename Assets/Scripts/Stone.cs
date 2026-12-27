using System;
using System.Collections;
using UnityEngine;

// Comes up out of its cell with everything that stands there, and closes the cell while it is up. Flat on the floor it looks like any tile.
public class Stone : MonoBehaviour
{
    [SerializeField] Transform slab;
    [Tooltip("The hole below the slab.")]
    [SerializeField] GameObject shaft;
    [SerializeField] float height = 0.72f;
    [SerializeField] float moveTime = 0.4f;
    [Tooltip("Part of the way up in which the slab turns from a diamond into a circle.")]
    [SerializeField] float roundPart = 0.25f;

    const float heard = 0.1f;   // a finger that trembles must not repeat the sound

    static readonly int Slide = Shader.PropertyToID("_Slide");
    float lift;   // 0 = flat, 1 = all the way up

    // `tile` is the one in this cell.
    public void SetLift(Transform tile, float to)
    {
        lift = to;
        slab.gameObject.SetActive(lift > 0);
        shaft.SetActive(lift > 0);
        tile.GetComponent<Renderer>().enabled = lift <= 0;
        slab.localPosition = Vector3.back * height * lift;
        tile.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, slab.localPosition.z);
        var look = new MaterialPropertyBlock();
        look.SetVector(Slide, new Vector4(Mathf.Clamp01(lift / roundPart), 0));
        foreach (var part in slab.GetComponentsInChildren<Renderer>()) part.SetPropertyBlock(look);
    }

    // During a drag, in step with the pinwheel.
    public void Follow(Transform tile, float to)
    {
        StopAllCoroutines();
        if (to > heard != lift > heard) Sounds.Play(Sound.Stone);
        SetLift(tile, to);
    }

    public void MoveTo(Transform tile, float to, Action done)
    {
        StopAllCoroutines();
        StartCoroutine(Moving(tile, to, done));
    }

    IEnumerator Moving(Transform tile, float to, Action done)
    {
        float from = lift, time = moveTime * Mathf.Abs(to - from);
        if (time > 0) Sounds.Play(Sound.Stone);
        for (float t = 0; t < time; t += Time.deltaTime)
        {
            SetLift(tile, Mathf.SmoothStep(from, to, t / time));
            yield return null;
        }
        SetLift(tile, to);
        done?.Invoke();
    }
}
