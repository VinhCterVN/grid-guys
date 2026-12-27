using UnityEngine;

public enum OutfitPart { Face, Shirt, Legs }

// Dresses the guy in the saved face, shirt and legs.
public class Outfit : MonoBehaviour
{
    [SerializeField] Transform faces, shirts, leftLegs, rightLegs;

    void Awake() => WearSaved();

    public void WearSaved()
    {
        Show(OutfitPart.Face, Saved(OutfitPart.Face));
        Show(OutfitPart.Shirt, Saved(OutfitPart.Shirt));
        Show(OutfitPart.Legs, Saved(OutfitPart.Legs));
    }

    public void Change(OutfitPart part, int step)
    {
        int count = Group(part).childCount;
        int choice = SlidePath.Mod(Saved(part) + step, count);
        PlayerPrefs.SetInt(Key(part), choice);
        PlayerPrefs.Save();
        Show(part, choice);
    }

    int Saved(OutfitPart part)
    {
        int choice = PlayerPrefs.GetInt(Key(part), 0);
        return choice >= 0 && choice < Group(part).childCount ? choice : 0;
    }

    static string Key(OutfitPart part) => part switch
    {
        OutfitPart.Face => "Outfit face",
        OutfitPart.Shirt => "Outfit shirt",
        _ => "Outfit legs"
    };

    Transform Group(OutfitPart part) => part switch
    {
        OutfitPart.Face => faces,
        OutfitPart.Shirt => shirts,
        _ => leftLegs
    };

    void Show(OutfitPart part, int choice)
    {
        Show(Group(part), choice);
        if (part == OutfitPart.Legs) Show(rightLegs, choice);
    }

    static void Show(Transform group, int choice)
    {
        for (int i = 0; i < group.childCount; i++) group.GetChild(i).gameObject.SetActive(i == choice);
    }
}
