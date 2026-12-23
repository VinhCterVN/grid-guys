using TMPro;
using UnityEngine;

// Letters pop in one after another, then drift gently.
// shortcut: moves letters of the text's own font only, extend it when a text needs a fallback font.
[RequireComponent(typeof(TMP_Text))]
public class LetterMotion : MonoBehaviour
{
    [Header("Pop in")]
    [SerializeField] float letterDelay = 0.07f;
    [SerializeField] float popTime = 0.45f;
    [Tooltip("How far below its place a letter starts.")]
    [SerializeField] float rise = 80;
    [Tooltip("Size of a letter while it pops in. Above 1 overshoots.")]
    [SerializeField] AnimationCurve pop = new AnimationCurve(new Keyframe(0, 0, 0, 4), new Keyframe(0.55f, 1.15f), new Keyframe(1, 1));

    [Header("Drift")]
    [SerializeField] float driftHeight = 5;
    [SerializeField] float driftDegrees = 1.5f;
    [SerializeField] float driftSeconds = 4;

    TMP_Text text;
    Vector3[] rest = new Vector3[0];   // where the letters' corners belong
    float age;

    void Awake() => text = GetComponent<TMP_Text>();

    void OnEnable()
    {
        age = 0;
        text.OnPreRenderText += LaidOut;
    }

    void OnDisable() => text.OnPreRenderText -= LaidOut;

    // The text has just placed its letters again. Move them before they are drawn.
    void LaidOut(TMP_TextInfo info)
    {
        Vector3[] corners = info.meshInfo[0].vertices;
        if (rest.Length != corners.Length) rest = new Vector3[corners.Length];
        corners.CopyTo(rest, 0);
        Move(info);
    }

    void LateUpdate()
    {
        age += Time.unscaledDeltaTime;
        if (rest.Length == 0) return;
        Move(text.textInfo);
        text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    void Move(TMP_TextInfo info)
    {
        Vector3[] corners = info.meshInfo[0].vertices;
        for (int i = 0; i < info.characterCount; i++)
        {
            if (!info.characterInfo[i].isVisible) continue;
            int first = info.characterInfo[i].vertexIndex;
            float size = pop.Evaluate(Mathf.Clamp01((age - i * letterDelay) / popTime));
            float drift = Mathf.Sin((age / driftSeconds - i * 0.15f) * 2 * Mathf.PI);

            Vector3 centre = (rest[first] + rest[first + 2]) / 2;
            Vector3 place = centre + Vector3.up * (driftHeight * drift - rise * (1 - size));
            Quaternion turn = Quaternion.Euler(0, 0, driftDegrees * drift);
            for (int c = first; c < first + 4; c++) corners[c] = place + turn * (rest[c] - centre) * size;
        }
    }
}
