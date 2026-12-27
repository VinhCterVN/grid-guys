using UnityEngine;

// Shows the outfit preview and bounces the guy when a choice changes.
public class Wardrobe : MonoBehaviour
{
    [SerializeField] GameObject stage;
    [SerializeField] Outfit outfit;
    [SerializeField] Camera cam;

    [Header("Bounce")]
    [SerializeField] AnimationCurve bounce = new AnimationCurve(
        new Keyframe(0, 1), new Keyframe(0.25f, 0.94f), new Keyframe(0.6f, 1.05f), new Keyframe(1, 1));
    [SerializeField] float bounceTime = 0.3f;

    float age;

    void OnEnable()
    {
        age = bounceTime;
        outfit.transform.localScale = Vector3.one;
        cam.backgroundColor = Palette.Current[PaletteColor.Accent];
        stage.SetActive(true);
    }

    void OnDisable()
    {
        if (stage) stage.SetActive(false);
    }

    void Update()
    {
        if (age >= bounceTime) return;
        age += Time.unscaledDeltaTime;
        outfit.transform.localScale = Vector3.one * (age < bounceTime ? bounce.Evaluate(age / bounceTime) : 1);
    }

    public void Next(int part) => Change(part, 1);
    public void Previous(int part) => Change(part, -1);

    void Change(int part, int step)
    {
        outfit.Change((OutfitPart)part, step);
        age = 0;
        outfit.transform.localScale = Vector3.one;
    }
}
