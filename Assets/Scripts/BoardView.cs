using System.Linq;
using UnityEngine;

// Everything about a level that does not move: colours, camera, floor and islands. Also runs while editing the scene.
[ExecuteAlways]
public class BoardView : MonoBehaviour
{
    [SerializeField] LevelConfig level;
    [SerializeField] Camera cam;
    [SerializeField] Transform floor;
    [SerializeField] MeshFilter islandTop, islandSides;
    [SerializeField] Transform propRoot;
    [SerializeField] float islandHeight = 0.28f;
    [Tooltip("Part of the screen the board may fill. The rest is margin and room for the pause button.")]
    [SerializeField] Vector2 screenShare = new Vector2(0.9f, 0.78f);

    Vector2 half = Vector2.one;   // half the board's size on screen

    public LevelConfig Level => level;
    public Transform PropRoot => propRoot;

    void OnEnable()
    {
        if (level != null) Show(level);
    }

    public void Show(LevelConfig newLevel)
    {
        level = newLevel;
        level.palette.Use();
        cam.backgroundColor = level.palette.background;

        // Seen from 45 degrees, a tile is sqrt(2) wide and 1 high.
        Vector2Int size = level.Size;
        half = new Vector2(size.x * Mathf.Sqrt(2), size.y) / 4;
        Shader.SetGlobalVector("_BoardFrame", half);

        Vector3 centre = new Vector2(size.x - size.y, size.x + size.y) / 4f;
        cam.transform.rotation = Quaternion.LookRotation(new Vector3(-1, 1, Mathf.Sqrt(2)), Vector3.back);
        cam.transform.position = centre - cam.transform.forward * 30;
        floor.localPosition = centre + Vector3.forward * 0.04f;
        floor.localScale = Vector3.one * half.magnitude * 2;

        var walls = level.Cells().Where(c => c.Value == SlidePath.Wall).Select(c => c.Key).ToList();
        islandTop.sharedMesh = IslandMesh.Build(walls, islandHeight, top: true);
        islandSides.sharedMesh = IslandMesh.Build(walls, islandHeight, top: false);
        propRoot.localPosition = Vector3.back * islandHeight;
    }

    // Every frame, because the screen can change size while turning to portrait or in split view.
    void Update() => cam.orthographicSize = Mathf.Max(half.y / screenShare.y, half.x / screenShare.x / cam.aspect);
}
