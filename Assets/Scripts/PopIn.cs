using UnityEngine;

// Grows a piece of UI from nothing every time it is switched on.
public class PopIn : MonoBehaviour
{
    [SerializeField] float time = 0.35f;
    [Tooltip("Wait for something that has to happen on the board first.")]
    [SerializeField] float delay;
    [SerializeField] AnimationCurve size = new AnimationCurve(
        new Keyframe(0, 0, 4, 4), new Keyframe(0.55f, 1.15f, 0, 0), new Keyframe(0.8f, 0.96f, 0, 0), new Keyframe(1, 1, 0, 0));

    float age;

    void OnEnable()
    {
        age = -delay;
        Update();
    }

    void Update()
    {
        if (age > time) return;
        age += Time.unscaledDeltaTime;
        transform.localScale = Vector3.one * size.Evaluate(Mathf.Clamp01(age / time));
    }
}
