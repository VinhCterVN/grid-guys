using UnityEngine;

// The guy's reflection. Wears the same outfit, is only half there, and is just heavy enough for a button.
[ExecuteAlways]
public class Ghost : MonoBehaviour
{
    [SerializeField] Transform body;
    [Tooltip("Part of the ghost that is missing.")]
    [SerializeField, Range(0, 1)] float fade = 0.5f;

    [Header("Floating")]
    [SerializeField] float bob = 0.05f;
    [SerializeField] float bobTime = 3.1f;

    static readonly int Fade = Shader.PropertyToID("_Fade");

    void OnEnable()
    {
        var look = new MaterialPropertyBlock();
        look.SetFloat(Fade, fade);
        foreach (var part in GetComponentsInChildren<Renderer>(true)) part.SetPropertyBlock(look);
    }

    void Update()
    {
        if (Application.isPlaying)
            body.localPosition = Vector3.back * bob * (0.5f + 0.5f * Mathf.Sin(Time.time * 2 * Mathf.PI / bobTime));
    }
}
