using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows the saved volumes and asks for confirmation before resetting progress.
public class Settings : MonoBehaviour
{
    [SerializeField] Game game;
    [SerializeField] Slider music, effects;
    [SerializeField] TMP_Text resetLabel;

    bool confirmingReset;
    float nextPreview;

    void OnEnable()
    {
        music.SetValueWithoutNotify(Sounds.MusicVolume);
        effects.SetValueWithoutNotify(Sounds.EffectsVolume);
        confirmingReset = false;
        resetLabel.text = "Reset progress";
    }

    public void SetMusic(float volume) => Sounds.MusicVolume = volume;

    public void SetEffects(float volume)
    {
        Sounds.EffectsVolume = volume;
        float now = Time.unscaledTime;
        if (now < nextPreview) return;
        nextPreview = now + 0.15f;
        Sounds.Play(Sound.Tap);
    }

    public void ResetProgress()
    {
        if (confirmingReset) { game.ResetProgress(); return; }
        confirmingReset = true;
        resetLabel.text = "Tap again to reset";
    }

    void OnDisable() => PlayerPrefs.Save();

    // Android may close a paused app without telling it.
    void OnApplicationPause(bool paused)
    {
        if (paused) PlayerPrefs.Save();
    }
}
