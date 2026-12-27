using UnityEngine;

public enum Sound { Tap, Slide, Sink, Key, Lock, Cheer, Button, Door, Win, Pinwheel, Stone }

// Plays music across scene reloads and plays effects at the saved volume.
public class Sounds : MonoBehaviour
{
    [SerializeField] AudioSource music, effects;
    [Tooltip("One clip for each Sound, in enum order.")]
    [SerializeField] AudioClip[] clips;

    static Sounds instance;

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat("Music volume", 0.6f);
        set
        {
            PlayerPrefs.SetFloat("Music volume", value);
            if (instance) instance.music.volume = value;
        }
    }

    public static float EffectsVolume
    {
        get => PlayerPrefs.GetFloat("Sound volume", 1f);
        set
        {
            PlayerPrefs.SetFloat("Sound volume", value);
            if (instance) instance.effects.volume = value;
        }
    }

    void Awake()
    {
        if (instance) { Destroy(gameObject); return; }   // the scene was loaded again

        instance = this;
        DontDestroyOnLoad(gameObject);
        music.volume = MusicVolume;
        effects.volume = EffectsVolume;
        music.Play();   // not on awake: that would start before the volume is set, and once more with every reload
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void Play(Sound sound)
    {
        if (!instance || instance.clips == null) return;
        int index = (int)sound;
        if (index < 0 || index >= instance.clips.Length) return;
        var clip = instance.clips[index];
        if (clip) instance.effects.PlayOneShot(clip);
    }
}
