using UnityEngine;

// Stands in its cell and screws itself out of the floor or into it when the lane beside it slides.
public class Pinwheel : MonoBehaviour
{
    [SerializeField] Transform screw;
    [Tooltip("How far the screw goes down, in cells.")]
    [SerializeField] float travel = 1.05f;
    [Tooltip("Degrees for one step.")]
    [SerializeField] float turn = 120;

    public float Height { get; private set; }   // in steps

    public void SetHeight(float height)
    {
        Height = height;
        screw.localPosition = Vector3.forward * travel * (1 - height / LevelConfig.PinwheelSteps);
        screw.localRotation = Quaternion.Euler(0, 0, turn * height);
    }
}
