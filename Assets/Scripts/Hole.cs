using UnityEngine;

public class Hole : MonoBehaviour
{
    [Tooltip("Lower-case letter for this hole in the level map. It takes the shape with the same upper-case letter.")]
    [SerializeField] char symbol;

    public char Symbol => symbol;
    public bool Takes(Shape shape) => shape != null && shape.Symbol == char.ToUpper(symbol);
}
