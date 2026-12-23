using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Home, pause and win screens around one board. Restarting reloads the scene, so a level always starts clean.
public class Game : MonoBehaviour
{
    public LevelConfig[] levels;
    public Shader shader;

    static int current;
    static bool playing;   // false: start on the home screen

    Board board;
    GameObject home, hud, pause, win;
    LevelConfig.Palette palette;
    Sprite disc;

    void Awake()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Application.targetFrameRate = 60;
        Input.multiTouchEnabled = false;

        palette = levels[current].palette;
        board = new GameObject("Board").AddComponent<Board>();
        board.Build(levels[current], shader);
        board.Won += () => Show(win);

        BuildScreens();
        Show(playing ? hud : home);
    }

    void Show(GameObject screen)
    {
        foreach (var s in new[] { home, hud, pause, win }) s.SetActive(s == screen);
        board.enabled = screen == hud && !board.Solved;
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && hud.activeSelf) Show(pause);
    }

    void Update()
    {
        board.FitCamera();   // the screen can change size while turning to portrait or in split view

        // Android back button.
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (hud.activeSelf) Show(pause);
        else if (pause.activeSelf) Show(hud);
    }

    void Load(int level, bool play)
    {
        current = level;
        playing = play;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void BuildScreens()
    {
        disc = Disc();
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        home = Panel(canvas.transform, "Home", 0.8f);
        Label(home.transform, "GRID\nGUYS", 210, 330, palette.main);
        Label(home.transform, "Slide the floor.\nFill the holes.", 56, -30, palette.main);
        Button(home.transform, "Play", -330, () => Show(hud));

        hud = Panel(canvas.transform, "Hud", 0);
        PauseButton(hud.transform);

        pause = Panel(canvas.transform, "Pause", 0.82f);
        Label(pause.transform, "Paused", 130, 380, palette.main);
        Button(pause.transform, "Resume", 100, () => Show(hud));
        Button(pause.transform, "Restart", -100, () => Load(current, true));
        Button(pause.transform, "Home", -300, () => Load(current, false));

        win = Panel(canvas.transform, "Win", 0.75f);
        Label(win.transform, "Level\ncomplete", 150, 380, palette.main);
        bool last = current + 1 == levels.Length;
        Button(win.transform, last ? "Play again" : "Next level", 0, () => Load(last ? current : current + 1, true));
        Button(win.transform, "Home", -200, () => Load(last ? 0 : current + 1, false));
    }

    // Full screen sheet in the background colour. It also keeps touches away from the board, unless it is see-through.
    GameObject Panel(Transform canvas, string name, float opacity)
    {
        var image = Add<Image>(canvas, name, Vector2.zero, Vector2.zero);
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        Color c = palette.background;
        image.color = new Color(c.r, c.g, c.b, opacity);
        image.raycastTarget = opacity > 0;
        return image.gameObject;
    }

    Text Label(Transform parent, string words, int size, float y, Color color)
    {
        var text = Add<Text>(parent, words, new Vector2(0, y), new Vector2(1000, 600));
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontStyle = FontStyle.Bold;
        text.fontSize = size;
        text.lineSpacing = 0.85f;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.text = words;
        text.raycastTarget = false;
        return text;
    }

    void Button(Transform parent, string words, float y, UnityAction action)
    {
        var button = Round(parent, words, new Vector2(0, y), new Vector2(560, 150), palette.main, action);
        Label(button, words, 64, 0, palette.shape);
    }

    void PauseButton(Transform parent)
    {
        var button = Round(parent, "Pause", new Vector2(110, -130), Vector2.one * 130, palette.main, () => Show(pause));
        button.anchorMin = button.anchorMax = new Vector2(0, Screen.safeArea.yMax / Screen.height);   // below a notch
        foreach (int side in new[] { -1, 1 })
            Add<Image>(button, "Bar", new Vector2(side * 18, 0), new Vector2(20, 56)).color = palette.shape;
    }

    RectTransform Round(Transform parent, string name, Vector2 position, Vector2 size, Color color, UnityAction action)
    {
        var image = Add<Image>(parent, name, position, size);
        image.sprite = disc;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = disc.rect.height / size.y;   // fully round ends
        image.color = color;
        image.gameObject.AddComponent<Button>().onClick.AddListener(action);
        return image.rectTransform;
    }

    static T Add<T>(Transform parent, string name, Vector2 position, Vector2 size) where T : Graphic
    {
        var graphic = new GameObject(name).AddComponent<T>();
        graphic.transform.SetParent(parent, false);
        graphic.rectTransform.anchoredPosition = position;
        graphic.rectTransform.sizeDelta = size;
        return graphic;
    }

    // White circle that stretches into a pill.
    static Sprite Disc()
    {
        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
            {
                float outside = new Vector2(x + 0.5f - size / 2, y + 0.5f - size / 2).magnitude - size / 2 + 1;
                texture.SetPixel(x, y, new Color(1, 1, 1, 1 - outside));
            }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect, Vector4.one * (size / 2 - 1));
    }
}
