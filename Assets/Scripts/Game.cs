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
    [SerializeField] GameObject settings;
    [SerializeField] GameObject outfit;
    [SerializeField] TMP_Text nextLabel;
    [Tooltip("One for every key the guy can carry.")]
    [SerializeField] GameObject[] keySlots;
    [Tooltip("Shows that there is a ghost in the level.")]
    [SerializeField] GameObject glass;
    [Tooltip("How far the keys move to make room for the glass.")]
    [SerializeField] float glassRoom = 150;

    [Header("Fade before level complete")]
    [SerializeField] Graphic fade;
    [SerializeField] float fadeTime = 0.6f;

    static bool playing;   // false: start on the home screen
    int current;
    GameObject settingsFrom;   // home or pause

    bool Last => current + 1 == levels.Length;
    int HomeLevel => !board.Solved ? current : Last ? 0 : current + 1;

    void Start()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Application.targetFrameRate = 60;
        Input.multiTouchEnabled = false;

        current = Mathf.Clamp(PlayerPrefs.GetInt("Level", 0), 0, levels.Length - 1);
        nextLabel.text = Last ? "Play again" : "Next level";
        board.Leaving += () => Show(null);   // nothing to press while the guy walks out
        board.Won += () => StartCoroutine(Win());
        board.KeysChanged += ShowKeys;
        ShowKeys(0);
        glass.SetActive(levels[current].HasGhost);
        if (glass.activeSelf) foreach (var slot in keySlots) slot.transform.localPosition += Vector3.left * glassRoom;
        board.Build(levels[current]);
        Show(playing ? hud : home);
    }

    void Show(GameObject screen)
    {
        foreach (var s in new[] { home, hud, pause, win, settings, outfit }) s.SetActive(s == screen);
        board.enabled = screen == hud && !board.Solved;
    }

    void ShowKeys(int count)
    {
        for (int i = 0; i < keySlots.Length; i++) keySlots[i].SetActive(i < count);
    }

    IEnumerator Win()
    {
        SaveLevel(HomeLevel);
        Sounds.Play(Sound.Win);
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
        else if (settings.activeSelf) CloseSettings();
        else if (outfit.activeSelf) CloseOutfit();
    }

    // Called by the buttons in the scene.
    public void Play() => Show(hud);
    public void Pause() => Show(pause);
    public void Restart() => Load(current, true);
    public void Next() => Load(Last ? current : current + 1, true);
    public void GoHome() => Load(HomeLevel, false);

    public void OpenSettings()
    {
        settingsFrom = pause.activeSelf ? pause : home;
        Show(settings);
    }

    public void CloseSettings() => Show(settingsFrom);

    public void OpenOutfit() => Show(outfit);

    public void CloseOutfit()
    {
        // The board was built before the outfit was picked.
        foreach (var worn in board.GetComponentsInChildren<Outfit>(true)) worn.WearSaved();
        Show(home);
    }

    public void ResetProgress()
    {
        PlayerPrefs.DeleteKey("Level");
        PlayerPrefs.Save();
        Reload(false);
    }

    void Load(int level, bool play)
    {
        SaveLevel(level);
        Reload(play);
    }

    static void SaveLevel(int level)
    {
        PlayerPrefs.SetInt("Level", level);
        PlayerPrefs.Save();
    }

    void Reload(bool play)
    {
        playing = play;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
