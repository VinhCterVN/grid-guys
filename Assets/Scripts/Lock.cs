using System.Collections;
using UnityEngine;

// Fills its cell until a key turns it. Then it sinks into the floor and leaves room for a tile.
public class Lock : Interactable
{
    [Tooltip("Turns in the keyhole.")]
    [SerializeField] Transform key;

    [Header("Opening")]
    [SerializeField] float dropTime = 0.25f;    // the key into the keyhole
    [SerializeField] float dropHeight = 0.9f;
    [SerializeField] float turnTime = 0.3f;
    [SerializeField] float turnAngle = 90;
    [SerializeField] float sinkTime = 0.45f;
    [SerializeField] float sinkDepth = 0.9f;

    public IEnumerator Open()
    {
        SetNear(false);
        key.gameObject.SetActive(true);
        Vector3 inside = key.localPosition;
        for (float t = 0; t < 1; t += Time.deltaTime / dropTime)
        {
            key.localPosition = inside + Vector3.back * dropHeight * (1 - t * t);
            yield return null;
        }
        key.localPosition = inside;
        for (float t = 0; t < 1; t += Time.deltaTime / turnTime)
        {
            body.localRotation = Quaternion.Euler(0, 0, Mathf.SmoothStep(0, turnAngle, t));
            yield return null;
        }
        Vector3 top = transform.localPosition;
        for (float t = 0; t < 1; t += Time.deltaTime / sinkTime)
        {
            transform.localPosition = top + Vector3.forward * sinkDepth * t * t;
            yield return null;
        }
        Destroy(gameObject);
    }
}
