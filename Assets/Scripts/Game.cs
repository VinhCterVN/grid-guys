using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Switches between the screens in the scene. Restarting reloads the scene, so a level always starts clean.
public class Game : MonoBehaviour
{
    [SerializeField] LevelConfig[] levels;
    [SerializeField] Board board;

    [Header("Screens")]
    [SerializeField] GameObject home;
    [SerializeField] GameObject hud;
    [SerializeField] GameObject pause;
    [SerializeField] GameObject win;
    [SerializeField] TMP_Text nextLabel;
    [Tooltip("One for every key the guy can carry.")]
    [SerializeField] GameObject[] keySlots;

    [Header("Fade before level complete")]
    [SerializeField] Graphic fade;
    [SerializeField] float fadeTime = 0.6f;

    static int current;
    static bool playing;   // false: start on the home screen

    bool Last => current + 1 == levels.Length;

    void Start()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Application.targetFrameRate = 60;
        Input.multiTouchEnabled = false;

        nextLabel.text = Last ? "Play again" : "Next level";
        board.Leaving += () => Show(null);   // nothing to press while the guy walks out
        board.Won += () => StartCoroutine(Win());
        board.KeysChanged += ShowKeys;
        ShowKeys(0);
        board.Build(levels[current]);
        Show(playing ? hud : home);
    }

    void Show(GameObject screen)
    {
        foreach (var s in new[] { home, hud, pause, win }) s.SetActive(s == screen);
        board.enabled = screen == hud && !board.Solved;
    }

    void ShowKeys(int count)
    {
        for (int i = 0; i < keySlots.Length; i++) keySlots[i].SetActive(i < count);
    }

    IEnumerator Win()
    {
        Show(null);
        fade.gameObject.SetActive(true);
        yield return Fade(0, 1);
        Show(win);
        yield return Fade(1, 0);
        fade.gameObject.SetActive(false);
    }

    IEnumerator Fade(float from, float to)
    {
        Color c = fade.color;
        for (float t = 0; t < 1; t += Time.deltaTime / fadeTime)
        {
            c.a = Mathf.SmoothStep(from, to, t);
            fade.color = c;
            yield return null;
        }
        c.a = to;
        fade.color = c;
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && hud.activeSelf) Pause();
    }

    void Update()
    {
        // Android back button.
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (hud.activeSelf) Pause();
        else if (pause.activeSelf) Play();
    }

    // Called by the buttons in the scene.
    public void Play() => Show(hud);
    public void Pause() => Show(pause);
    public void Restart() => Load(current, true);
    public void Next() => Load(Last ? current : current + 1, true);
    public void GoHome() => Load(!board.Solved ? current : Last ? 0 : current + 1, false);

    void Load(int level, bool play)
    {
        current = level;
        playing = play;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
